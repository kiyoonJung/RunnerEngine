using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Firestore;
using Firebase.Extensions;
using TMPro;
using UnityEngine.UI;

public class DailyAttendanceManager : MonoBehaviour
{
    // Firebase 및 유저 정보
    private FirebaseFirestore db;
    private string currentUserId;

    // UI 연결 필드 (Inspector에서 연결 필요)
    public GameObject dailyRewardPanel; // 전체 출석 UI 패널
    public TextMeshProUGUI streakText; // n일 연속 출석 중! 텍스트
    public DailyRewardItem[] rewardItems; // Day 1부터 Day 7까지의 보상 아이템 UI 배열

    // Firestore 필드명
    private const string LastAttendanceDateKey = "last_attendance_date";
    private const string AttendanceDayToClaimKey = "attendance_day_to_claim"; // 1부터 7까지의 출석 일차
    private const string GoldKey = "gold";
    private const string DiamondKey = "diamond";

    // 현재 상태 (클래스 내부에서 관리)
    private int currentDayToClaim = 1; // 현재 받아야 할 일차
    private DateTime lastClaimDate = DateTime.MinValue; // 마지막으로 보상을 받은 날짜 (서버 시간 기준)

    // 보상 데이터 정의
    private static readonly Dictionary<int, (string type, int amount)> Rewards =
        new Dictionary<int, (string type, int amount)>
    {
        { 1, ("Gold", 100) },
        { 2, ("Gold", 200) },
        { 3, ("Diamond", 5) },
        { 4, ("Gold", 300) },
        { 5, ("Gold", 500) },
        { 6, ("Diamond", 10) },
        { 7, ("Character", 1) } // 7일차는 캐릭터 (보상 지급 로직 별도 처리 필요)
    };


    void Start()
    {
        // Firebase 초기화
        if (FirebaseManager.Instance != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다.");
            return;
        }

        currentUserId = PlayerPrefs.GetString("CurrentID");
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogError("CurrentID를 PlayerPrefs에서 찾을 수 없습니다.");
            return;
        }

        // 출석 데이터 로드 및 UI 업데이트 시작
        InitializeAttendanceSystemAsync();
    }

    // 초기화 및 일일 초기화 체크
    private async void InitializeAttendanceSystemAsync()
    {
        // 1. 데이터 로드
        await LoadAttendanceDataAsync();

        // 2. 일일 초기화 체크
        await CheckDailyResetAsync();

        // 3. UI 업데이트
        UpdateAttendanceUI();

        // 출석 체크할 보상이 있다면 패널을 자동으로 띄우기
        if (lastClaimDate.Date != DateTime.Today.Date) dailyRewardPanel.SetActive(true);
    }

    // Firestore에서 현재 출석 상태를 로드합니다.
    private async Task LoadAttendanceDataAsync()
    {
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);
        DocumentSnapshot snapshot = await userDocRef.GetSnapshotAsync().ConfigureAwait(false);

        if (snapshot.Exists)
        {
            // 마지막 출석일 로드
            if (snapshot.TryGetValue(LastAttendanceDateKey, out object timestampObj))
            {
                Timestamp timestamp = (Timestamp)timestampObj;
                // UTC 기준으로 저장된 타임스탬프를 로컬 시간으로 변환 후, 날짜 부분만 저장
                lastClaimDate = timestamp.ToDateTime().ToLocalTime().Date;
            }

            // 받아야 할 출석 일차 로드 (1~7)
            if (snapshot.TryGetValue(AttendanceDayToClaimKey, out object dayObj))
            {
                currentDayToClaim = System.Convert.ToInt32(dayObj);
                // 1~7 범위 보장 (혹시 모를 오류 대비)
                if (currentDayToClaim < 1 || currentDayToClaim > 7) currentDayToClaim = 1;
            }
        }
        else
        {
            Debug.LogError("사용자 문서가 존재하지 않습니다.");
        }
    }

    // 서버 시간을 기준으로 날짜가 바뀌었는지 확인하고, 출석 일차를 업데이트합니다.
    private async Task CheckDailyResetAsync()
    {
        // 1. 서버 시간 가져오기 (가장 정확한 방법)
        DateTime serverTime = await GetServerTimeAsync();
        if (serverTime == DateTime.MinValue) return;

        DateTime today = serverTime.Date;

        if (lastClaimDate == today)
        {
            Debug.Log($"[출석] 오늘 이미 {currentDayToClaim - 1}일차 보상을 청구했습니다.");
            return;
        }

        DateTime yesterday = today.AddDays(-1);

        if (lastClaimDate == DateTime.MinValue || lastClaimDate == yesterday)
        {
            Debug.Log($"[출석] {currentDayToClaim}일차 보상을 청구할 준비가 되었습니다.");
        }
        else // 날짜가 2일 이상 차이 날 경우 (연속 출석 초기화)
        {
            // 마지막 출석일이 어제보다 이전이므로 연속 출석 초기화
            currentDayToClaim = 1;

            // DB에 초기화된 일차 저장
            await SaveAttendanceDataAsync(lastClaimDate, 1);

            Debug.Log($"[출석] 연속 출석이 끊어져 1일차로 초기화되었습니다.");
        }
    }

    // UI 버튼 클릭 시 호출됩니다.
    // <param name="day">UI 버튼에 연결된 출석 일차 (1~7)</param>
    public async void OnClaimRewardClicked(int day)
    {
        if (day != currentDayToClaim)
        {
            Debug.LogWarning($"[출석] {day}일차는 청구할 수 없습니다. 현재 청구 가능한 일차: {currentDayToClaim}일차");
            return;
        }

        if (lastClaimDate == DateTime.Today.Date) // 로컬 시간으로 간단히 오늘 청구 여부 재확인
        {
            Debug.LogWarning("[출석] 오늘 보상은 이미 청구했습니다.");
            return;
        }

        // 1. 보상 지급 처리
        GiveRewardToUser(day);

        // 2. DB에 출석 정보 업데이트
        int nextDay = (currentDayToClaim % 7) + 1; // 7일차 -> 1일차로 순환

        await SaveAttendanceDataAsync(DateTime.Today.Date, nextDay); // 다음 일차 저장

        // 3. 내부 상태 업데이트 및 UI 갱신
        currentDayToClaim = nextDay;
        lastClaimDate = DateTime.Today.Date; // 로컬 시간으로 일단 업데이트 (서버 시간을 기준으로 비교하므로 안전함)
        UpdateAttendanceUI();

        Debug.Log($"[출석] {day}일차 보상을 성공적으로 청구하고 다음 일차({nextDay}일차)를 준비합니다.");
    }

    // 보상 지급 및 DB 저장 로직

    // 일차에 따라 보상을 지급하고, Firestore의 골드/다이아몬드를 업데이트합니다.
    private async void GiveRewardToUser(int day)
    {
        if (!Rewards.ContainsKey(day)) return;

        (string type, int amount) reward = Rewards[day];
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);

        if (reward.type == "Gold" || reward.type == "Diamond")
        {
            string fieldKey = reward.type == "Gold" ? GoldKey : DiamondKey;

            // Increment를 사용하여 현재 값을 읽지 않고도 안전하게 증가시킬 수 있습니다.
            Dictionary<string, object> rewardUpdate = new Dictionary<string, object>
            {
                { fieldKey, FieldValue.Increment(reward.amount) }
            };

            await userDocRef.SetAsync(rewardUpdate, SetOptions.MergeAll);

            // 우편함스크립트 나중에 연결할게융
            // MailboxManager.Instance.SendMail("출석 보상", $"{day}일차 보상: {reward.type} x {reward.amount}", reward.amount, reward.type);
            Debug.Log($"[보상] 우편함(임시)으로 {reward.type} {reward.amount} 지급 완료.");
        }
        else if (reward.type == "Character")
        {
            // 7일차 보상 캐릭터 or 싸이버거 응모권중에 고민중입니다.
            Debug.Log($"[보상] 7일차 특별 보상: 캐릭터 지급 로직을 구현해야 합니다.");
        }
    }

    // 출석 관련 데이터를 Firestore에 저장
    private async Task SaveAttendanceDataAsync(DateTime lastClaimDate, int nextDayToClaim)
    {
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);

        Dictionary<string, object> attendanceData = new Dictionary<string, object>
        {
            // 서버 시간을 사용하여 마지막 청구 시점을 기록합니다. (날짜만 필요)
            { LastAttendanceDateKey, Timestamp.FromDateTime(lastClaimDate.ToUniversalTime()) },
            { AttendanceDayToClaimKey, nextDayToClaim }
        };

        await userDocRef.SetAsync(attendanceData, SetOptions.MergeAll);
    }

    // 서버 시간 및 UI 갱신
    private async Task<DateTime> GetServerTimeAsync()
    {
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);

        // FieldValue.ServerTimestamp를 받아올 임시 필드 업데이트
        Dictionary<string, object> tempUpdate = new Dictionary<string, object>
        {
            { "server_time_check", FieldValue.ServerTimestamp }
        };

        await userDocRef.SetAsync(tempUpdate, SetOptions.MergeAll).ConfigureAwait(false);

        DocumentSnapshot snapshot = await userDocRef.GetSnapshotAsync().ConfigureAwait(false);

        if (snapshot.Exists && snapshot.TryGetValue("server_time_check", out object timestampObj))
        {
            Timestamp timestamp = (Timestamp)timestampObj;
            // Firestore는 UTC이므로 LocalTime으로 변환하여 사용
            return timestamp.ToDateTime().ToLocalTime();
        }
        return DateTime.MinValue;
    }

    public void UpdateAttendanceUI()
    {
        // 1. 연속 출석 텍스트 업데이트
        int currentStreak = (currentDayToClaim - 1) % 7;
        if (currentStreak == 0 && currentDayToClaim == 1 && lastClaimDate == DateTime.MinValue)
        {
            // 아직 출석을 한 번도 안 했을 경우
            streakText.text = $"첫 출석을 기다립니다!";
        }
        else if (currentStreak == 0 && currentDayToClaim == 1)
        {
            // 7일차 보상을 받고 새로 1일차를 준비할 경우
            streakText.text = $"7일 출석 완료! 새로운 1일차!";
        }
        else
        {
            streakText.text = $"{currentStreak}일 연속 출석 중!";
        }

        // 2. 개별 보상 아이템 UI 업데이트
        for (int i = 0; i < rewardItems.Length; i++)
        {
            int day = i + 1;
            DailyRewardItem item = rewardItems[i];

            // 보상 정보 설정 (여기서는 생략하고 클릭 이벤트만)

            // 버튼 클릭 이벤트 설정 (UnityEvent를 통해 Inspector에서 연결하는 것이 일반적)
            item.claimButton.onClick.RemoveAllListeners();
            item.claimButton.onClick.AddListener(() => OnClaimRewardClicked(day));

            if (day < currentDayToClaim)
            {
                // 이미 받은 보상 (완료 표시)
                item.SetState(RewardState.Claimed);
            }
            else if (day == currentDayToClaim)
            {
                // 오늘 받을 보상 (활성화)
                if (lastClaimDate == DateTime.Today.Date)
                {
                    // 오늘 이미 청구했으면 Claimed로 표시
                    item.SetState(RewardState.Claimed);
                }
                else
                {
                    // 오늘 청구 가능
                    item.SetState(RewardState.Available);
                }
            }
            else
            {
                // 아직 받을 수 없는 미래의 보상 (비활성화)
                item.SetState(RewardState.Locked);
            }
        }
    }
}

// 보상 UI 아이템 관리를 위한 별도 스크립트 (DailyRewardItem.cs)

public enum RewardState { Locked, Available, Claimed }

[System.Serializable]
public class DailyRewardItem : MonoBehaviour
{
    // Inspector에서 각 보상 슬롯에 연결
    public Button claimButton;
    public Image claimedImage; // 이미 보상을 받았음을 표시하는 이미지
    public GameObject lockedOverlay; // 잠금 상태를 표시하는 오브젝트

    public void SetState(RewardState state)
    {
        switch (state)
        {
            case RewardState.Locked:
                claimButton.interactable = false;
                claimedImage.gameObject.SetActive(false);
                if (lockedOverlay != null) lockedOverlay.SetActive(true);
                break;
            case RewardState.Available:
                claimButton.interactable = true; // 클릭 가능
                claimedImage.gameObject.SetActive(false);
                if (lockedOverlay != null) lockedOverlay.SetActive(false);
                break;
            case RewardState.Claimed:
                claimButton.interactable = false; // 클릭 불가능
                claimedImage.gameObject.SetActive(true); // 완료 표시
                if (lockedOverlay != null) lockedOverlay.SetActive(false);
                break;
        }
    }
}