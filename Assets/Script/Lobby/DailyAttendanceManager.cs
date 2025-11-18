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
    private bool isClaiming = false;
    // 보상 데이터 정의
    private static readonly Dictionary<int, (string type, int amount)> Rewards =
        new Dictionary<int, (string type, int amount)>
    {
        { 1, ("gold", 100) },
        { 2, ("gold", 200) },
        { 3, ("diamond", 5) },
        { 4, ("gold", 300) },
        { 5, ("gold", 500) },
        { 6, ("diamond", 10) },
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
                if (currentDayToClaim < 1 || currentDayToClaim > 7) currentDayToClaim = 1;
            }
            else
            {
                // 출석 일차 필드가 없는 기존 유저: 1일차로 초기화 및 병합
                currentDayToClaim = 1;
                Dictionary<string, object> attendanceOnlyMerge = new Dictionary<string, object>
                {
                    { AttendanceDayToClaimKey, 1 }
                };
                await userDocRef.SetAsync(attendanceOnlyMerge, SetOptions.MergeAll);
            }

            Dictionary<string, object> resourcesToMerge = new Dictionary<string, object>();
            object temp;

            if (!snapshot.TryGetValue(GoldKey, out temp))
            {
                resourcesToMerge.Add(GoldKey, 0);
            }
            if (!snapshot.TryGetValue(DiamondKey, out temp))
            {
                resourcesToMerge.Add(DiamondKey, 0);
            }

            // 필드가 하나라도 빠져있다면 0으로 초기화 병합
            if (resourcesToMerge.Count > 0)
            {
                await userDocRef.SetAsync(resourcesToMerge, SetOptions.MergeAll);
                Debug.Log("[로드] 기존 유저에게 누락된 Gold/Diamond 필드를 0으로 초기화했습니다.");
            }
        }
        else
        {
            currentDayToClaim = 1;
            await SaveInitialAttendanceDataAsync();
            Debug.Log("신규 유저입니다. 출석 데이터 1일차로 초기 저장.");
        }
    }

    // 초기 출석 데이터 저장을 위한 새로운 보조 함수
    private async Task SaveInitialAttendanceDataAsync()
    {
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);
        Dictionary<string, object> initialData = new Dictionary<string, object>
        {
            { AttendanceDayToClaimKey, 1 },
            { GoldKey, 0 },
            { DiamondKey, 0 }
        };

        await userDocRef.SetAsync(initialData, SetOptions.MergeAll);
    }

    private async Task CheckDailyResetAsync()
    {
        // 1. 서버 시간 가져오기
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
        //else // 날짜가 2일 이상 차이 날 경우 (연속 출석 초기화)
        //{
        //    // 마지막 출석일이 어제보다 이전이므로 연속 출석 초기화
        //    currentDayToClaim = 1;

        //    // DB에 초기화된 일차 저장
        //    await SaveAttendanceDataAsync(lastClaimDate, 1);

        //    Debug.Log($"[출석] 연속 출석이 끊어져 1일차로 초기화되었습니다.");
        //}
        Debug.Log($"[출석] {currentDayToClaim}일차 보상을 청구할 준비가 되었습니다.");
    }

    public async void OnClaimRewardClicked(int day)
    {
        // 중복 호출 방지 플래그 확인
        if (isClaiming)
        {
            Debug.LogWarning("[청구차단] 이미 보상 청구 로직이 실행 중입니다. 중복 호출 차단.");
            return;
        }
        isClaiming = true; // 플래그 설정
        try
        {
            Debug.Log($"[청구] OnClaimRewardClicked({day}) 함수 실행 시작. 현재 청구 일차: {currentDayToClaim}");

            // 기존 리스너 제거 및 버튼 비활성화 로직 유지
            DailyRewardItem clickedItem = rewardItems[day - 1];
            clickedItem.claimButton.onClick.RemoveAllListeners();
            clickedItem.claimButton.interactable = false;

            if (day != currentDayToClaim)
            {
                Debug.LogWarning($"[출석] {day}일차는 청구할 수 없습니다...");
                return;
            }
            if (lastClaimDate == DateTime.Today.Date)
            {
                Debug.LogWarning("[출석] 오늘 보상은 이미 청구했습니다...");
                return;
            }
            await GiveRewardToUser(day);
            // 2. DB에 출석 정보 업데이트
            int nextDay = (currentDayToClaim % 7) + 1;
            await SaveAttendanceDataAsync(DateTime.Today.Date, nextDay);

            currentDayToClaim = nextDay;
            lastClaimDate = DateTime.Today.Date;
            UpdateAttendanceUI();

            Debug.Log($"[출석] {day}일차 보상을 성공적으로 청구하고 다음 일차({nextDay}일차)를 준비합니다.");
        }
        finally
        {
            isClaiming = false;
        }
    }
    private async Task GiveRewardToUser(int day)
    {
        if (!Rewards.ContainsKey(day)) return;

        (string type, int amount) reward = Rewards[day];
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentUserId);
        Debug.Log($"[보상결정] Rewards[{day}]에서 조회된 실제 금액: {reward.amount}");

        if (reward.type == "gold" || reward.type == "diamond")
        {
            string fieldKey = reward.type == "gold" ? GoldKey : DiamondKey;

            // Increment를 사용하여 현재 값을 읽지 않고도 안전하게 증가시킬 수 있습니다.
            Dictionary<string, object> rewardUpdate = new Dictionary<string, object>
            {
                { fieldKey, FieldValue.Increment(reward.amount) }
            };

            await userDocRef.SetAsync(rewardUpdate, SetOptions.MergeAll);

            // 우편함스크립트 나중에 연결할게융
            // MailboxManager.Instance.SendMail;
            Debug.Log($"[보상] 우편함(임시)으로 {reward.type} {reward.amount} 지급 완료.");
            await RefreshLobbyStats();
        }
        else if (reward.type == "Character")
        {
            // 7일차 보상 캐릭터 or 싸이버거 응모권중에 고민중입니다.
            Debug.Log($"[보상] 7일차 특별 보상: 캐릭터 지급 로직을 구현해야 합니다.");
        }
    }
    private async Task RefreshLobbyStats()
    {
        LobbyManager lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager != null)
        {
            await lobbyManager.LoadPlayerStatsFromFirestore(currentUserId);
            Debug.Log("[Lobby Refresh] 보상 지급 후 로비 스탯 갱신 완료.");
        }
        else
        {
            Debug.LogError("LobbyManager를 찾을 수 없습니다. 로비 갱신 실패.");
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
        //// 1. 연속 출석 텍스트 업데이트
        //int currentStreak = (currentDayToClaim - 1) % 7;
        //if (currentStreak == 0 && currentDayToClaim == 1 && lastClaimDate == DateTime.MinValue)
        //{
        //    // 아직 출석을 한 번도 안 했을 경우
        //    streakText.text = $"1일차 출석입니다!";
        //}
        //else
        //{
        //    streakText.text = $"{currentStreak}일 연속 출석 중!";
        //}
        int claimedDays = currentDayToClaim - 1;
        if (lastClaimDate.Date == DateTime.Today.Date)
        {
            // 오늘 청구한 경우
            streakText.text = $"출석 완료!";
        }
        else
        {
            // 오늘 청구 전인 경우
            if (currentDayToClaim == 1)
            {
                // 7일 주기가 끝났거나 시작하는 시점
                streakText.text = $"7일 보상 받기 시작";
            }
            else
            {
                // 다음 보상을 기다리는 중
                streakText.text = $"{currentDayToClaim}일차 보상 받기.";
            }
        }
        // 2. 개별 보상 아이템 UI 업데이트
        for (int i = 0; i < rewardItems.Length; i++)
        {
            int day = i + 1;
            DailyRewardItem item = rewardItems[i];

            if (item.claimButton != null) // null 체크 추가
            {
                item.claimButton.onClick.RemoveAllListeners();
            }

            if (day < currentDayToClaim)
            {
                // 이미 받은 보상 (완료 표시)
                item.SetState(DailyRewardItem.RewardState.Claimed);
            }
            else if (day == currentDayToClaim)
            {
                // 현재 청구 가능 일차
                if (lastClaimDate.Date == DateTime.Today.Date)
                {
                    // 오늘 청구를 완료했으므로, 다음 일차(currentDayToClaim)는 Locked로 처리합니다.
                    item.SetState(DailyRewardItem.RewardState.Locked);

                }
                else
                {
                    if (item.claimButton != null)
                    {
                        item.claimButton.onClick.AddListener(() => OnClaimRewardClicked(day));
                    }
                    item.SetState(DailyRewardItem.RewardState.Available);
                }
            }
            else 
            {
                // 아직 받을 수 없는 미래의 보상 (비활성화)
                item.SetState(DailyRewardItem.RewardState.Locked);
            }
        }
    }
    public void OpenAttendanceUI()
    {
        // 이미 열려있다면 중복 호출을 막을 수 있습니다.
        if (dailyRewardPanel != null && !dailyRewardPanel.activeSelf)
        {
            dailyRewardPanel.SetActive(true);
            // 패널을 열 때 최신 상태로 UI를 갱신합니다.
            UpdateAttendanceUI();
            Debug.Log("[UI] 출석 보상 패널을 열었습니다.");
        }
    }
    public void CloseAttendanceUI()
    {
        // 이미 닫혀있다면 중복 호출을 막을 수 있습니다.
        if (dailyRewardPanel != null && dailyRewardPanel.activeSelf)
        {
            dailyRewardPanel.SetActive(false);
            Debug.Log("[UI] 출석 보상 패널을 닫았습니다.");
        }
    }
}