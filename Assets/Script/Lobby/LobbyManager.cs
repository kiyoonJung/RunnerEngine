using Firebase.Extensions;
using Firebase.Firestore;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Threading.Tasks;
public class LobbyManager : MonoBehaviour
{
    [Header("UI Components")]
    public TextMeshProUGUI profileNicknameText;
    public TextMeshProUGUI profileLevelText;
    public TextMeshProUGUI profileGoldText;
    public TextMeshProUGUI profileDiamondText;

    public EventManager eventManager;
    public MailManager mailManager;
    public DailyAttendanceManager attendanceManager;

    private FirebaseFirestore db;
    private string currentPlayerNickname;
    private string currentUserID;
    public Image lobbyProfileImage;
    public List<ProfileData> allProfilesData;

    // 캐릭터 움직임 관련 변수
    [Header("Character Movement")]
    public Transform mainCharacter;          // 로비 중앙에 배치할 캐릭터 오브젝트 (Inspector 연결 필요)
    public float moveSpeed = 250.0f;           // 캐릭터 이동 속도

    public float minMoveX = -1500f;          // X축 최소 좌표
    public float maxMoveX = 800f;            // X축 최대 좌표

    public float targetReachThreshold = 50f; // 목표 위치 도달 임계값
    public float minWaitTime = 2.0f;         // 이동 후 최소 대기 시간
    public float maxWaitTime = 5.0f;         // 이동 후 최대 대기 시간

    // 캐릭터가 이동 가능한 사다리꼴 영역
    public float yNear = 0f;        // 바닥에서 가장 가까운 Y 좌표 (예: 캐릭터가 서 있는 Y)
    public float yFar = 500f;       // 바닥에서 가장 먼 Y 좌표 (예: 창문 쪽 Y)

    public float xMinNear = -1000f; // 가까운 쪽 Y(yNear)에서의 최소 X
    public float xMaxNear = 1000f;  // 가까운 쪽 Y(yNear)에서의 최대 X

    public float xMinFar = -500f;   // 먼 쪽 Y(yFar)에서의 최소 X
    public float xMaxFar = 500f;    // 먼 쪽 Y(yFar)에서의 최대 X

    private Vector3 initialPosition;         // 로비 중앙 초기 위치
    private Vector3 currentTargetPosition;   // 현재 목표 위치
    private float moveTimer = 0f;            // 이동/대기 타이머
    private bool isMoving = false;           // 현재 이동 중인지 여부

    //캐릭터 애니메이션 변수
    public Animator characterAnimator; // Inspector 연결 필요 (sellru 오브젝트의 Animator)
    private readonly string IsWalkingParam = "IsWalking"; // Animator 파라미터 "IsWalking" (Bool)
    private readonly string BlinkTrigger = "Blink"; // Animator 파라미터 "Blink" (Trigger)
    private Coroutine blinkCoroutine; // 눈 깜빡임 타이머를 관리할 코루틴

    private bool isEventPanelOpen = false;   // 이벤트 패널 열림 상태 추적 변수 
    private bool isMailPanelOpen = false;    // 우편함 패널 열림 상태 추적 변수  



    async void Start()
    {
        string loadedNickname = PlayerPrefs.GetString("CurrentNickname", string.Empty);
        string loadedUserID = PlayerPrefs.GetString("CurrentID", string.Empty);

        // 유저 ID가 없거나 닉네임이 없으면 게스트로 처리
        if (string.IsNullOrEmpty(loadedNickname) || string.IsNullOrEmpty(loadedUserID))
        {
            currentPlayerNickname = "Guest";
            currentUserID = "Guest_ID"; // 유효하지 않은 ID
            Debug.LogWarning("[LobbyManager] 저장된 닉네임 또는 유저 ID 정보가 없어 'Guest'로 설정합니다. Firebase 로드를 건너뜁니다.");
        }
        else
        {
            currentPlayerNickname = loadedNickname;
            currentUserID = loadedUserID;
        }
        DisplayProfile(currentPlayerNickname);
        await InitializeFirebaseAndLoadProfile();

        // 2. 캐릭터 움직임 초기화
        if (mainCharacter != null)
        {
            if (moveSpeed < 0.1f)
            {
                Debug.LogWarning("moveSpeed가 0.1f 미만입니다. 캐릭터가 매우 느리게 움직일 수 있습니다.");
            }
            initialPosition = mainCharacter.position;
            // 캐릭터의 시작 위치가 지정된 범위 내에 있도록 조정합니다.
            float clampedX = Mathf.Clamp(initialPosition.x, minMoveX, maxMoveX);
            mainCharacter.position = new Vector3(clampedX, initialPosition.y, initialPosition.z);
            SetNewTarget();
        }
        else
        {
            Debug.LogError("mainCharacter 변수가 LobbyManager에 연결되지 않았습니다. Inspector를 확인하세요.");
        }
        if (characterAnimator != null)
        {
            // 1. 걷기 애니메이션 상태를 즉시 true로 설정 (Update()보다 먼저 실행)
            characterAnimator.SetBool(IsWalkingParam, isMoving);

            // 2. 눈 깜빡임 코루틴 시작
            blinkCoroutine = StartCoroutine(HandleBlinkRoutine());
        }
        else
        {
            Debug.LogError("characterAnimator 변수가 LobbyManager에 연결되지 않았습니다. Inspector를 확인하세요.");
        }
    }
    private async Task InitializeFirebaseAndLoadProfile()
    {
        // 1. FirebaseManager에서 DB 인스턴스 가져오기
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.db != null)
        {
            db = FirebaseManager.Instance.db;

            // 2. 닉네임이 Guest가 아닐 때만 프로필 이미지를 Firestore에서 로드합니다.
            if (currentUserID != "Guest_ID" && !string.IsNullOrEmpty(currentUserID))
            {
                LoadProfileImageFromFirestore(currentUserID);
                await LoadPlayerStatsFromFirestore(currentUserID);
            }
            else
            {
                Debug.LogWarning("게스트 모드이므로 Firestore 프로필 로드를 건너뜁니다.");
                DisplayLevelAndGold(1, 0, 0);
            }
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스 또는 Firestore DB를 찾을 수 없습니다. 프로필 이미지 로드 불가.");
        }
    }
    private void LoadProfileImageFromFirestore(string userId)
    {
        if (db == null || string.IsNullOrEmpty(userId) || lobbyProfileImage == null)
        {
            Debug.LogWarning("DB 연결, 닉네임, 또는 로비 이미지 연결 상태 불량으로 프로필 로드 스킵.");
            return;
        }

        DocumentReference userDocRef = db.Collection("alphatestusers").Document(userId);

        userDocRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[Firestore] 사용자 문서 읽기 실패: {task.Exception}");
                return;
            }

            DocumentSnapshot snapshot = task.Result;
            if (snapshot.Exists)
            {
                // 'currentProfileName' 필드 값 가져오기 (ProfileSelectManager에서 저장한 필드 이름)
                if (snapshot.TryGetValue("currentProfileName", out object profileNameObj))
                {
                    string profileName = profileNameObj.ToString();

                    // 3. allProfilesData 리스트에서 해당 이름의 Sprite 찾기
                    ProfileData selectedData = allProfilesData.Find(data => data.profileName == profileName);

                    if (selectedData != null)
                    {
                        // 4. 로비 프로필 이미지 업데이트
                        lobbyProfileImage.sprite = selectedData.profileSprite;
                        Debug.Log($"[Profile Load] 로비 프로필 이미지 로드 완료: {profileName}");
                    }
                    else
                    {
                        Debug.LogWarning($"Firestore에 기록된 프로필 이름 '{profileName}'과 일치하는 데이터셋이 없습니다. (Inspector의 allProfilesData 확인 필요)");
                    }
                }
                else
                {
                    Debug.LogWarning("Firestore 문서에 'currentProfileName' 필드가 없습니다. 기본 프로필을 표시합니다.");
                }
            }
            else
            {
                Debug.LogWarning($"사용자 문서 (users/{userId})가 Firestore에 존재하지 않습니다. 프로필을 로드할 수 없습니다.");
            }
        });
    }


    public async Task LoadPlayerStatsFromFirestore(string userId)
    {
        if (db == null || string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[Stats] DB 연결 상태 불량 또는 userId 없음. 스탯 로드 스킵.");
            return;
        }

        DocumentReference userDocRef = db.Collection("alphatestusers").Document(userId);

        try
        {
            DocumentSnapshot snapshot = await userDocRef.GetSnapshotAsync();

            int level = 1;
            int gold = 0;
            int diamond = 0;

            if (snapshot.Exists)
            {
                if (snapshot.TryGetValue("level", out object levelObj))
                {
                    level = System.Convert.ToInt32(levelObj);
                }
                if (snapshot.TryGetValue("gold", out object goldObj))
                {
                    gold = System.Convert.ToInt32(goldObj);
                }
                if (snapshot.TryGetValue("diamond", out object diamondObj))
                {
                    diamond = System.Convert.ToInt32(diamondObj);
                }
            }
            else
            {
                Debug.LogWarning($"[Stats] 사용자 문서 ({userId})가 Firestore에 존재하지 않습니다. 기본값 (Lv.1, 0 Gold)으로 설정합니다.");
            }
            DisplayLevelAndGold(level, gold, diamond);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Stats] Firestore 스탯 로드 실패: {e.Message}");
            DisplayLevelAndGold(1, 0, 0);
        }
    }

    // 레벨과 골드를 실제로 UI에 출력하는 함수
    public void DisplayLevelAndGold(int level, int gold, int diamond)
    {
        if (profileLevelText != null)
        {
            profileLevelText.text = $"Lv.{level}";
        }
        else
        {
            Debug.LogError("profileLevelText가 LobbyManager에 연결되지 않았습니다.");
        }

        if (profileGoldText != null)
        {
            profileGoldText.text = gold.ToString("N0");
        }
        else
        {
            Debug.LogError("profileGoldText가 LobbyManager에 연결되지 않았습니다.");
        }
        if (profileDiamondText != null)
        {
            // 다이아몬드 출력
            profileDiamondText.text = diamond.ToString("N0");
        }
        else
        {
            Debug.LogError("profileDiamondText가 LobbyManager에 연결되지 않았습니다.");
        }

        Debug.Log($"[Profile Stats] Level: {level}, Gold: {gold}, Diamond: {diamond} 표시 완료.");
    }

    void Update()
    {
        if (mainCharacter == null) return;

        // 1. 이동 중일 때만 위치 업데이트
        if (isMoving)
        {
            // 목표 위치로 이동
            mainCharacter.position = Vector3.MoveTowards(
                mainCharacter.position,
                currentTargetPosition,
                moveSpeed * Time.deltaTime
            );

            // 목표 위치에 도달했는지 확인
            if (Vector3.Distance(mainCharacter.position, currentTargetPosition) < targetReachThreshold)
            {
                isMoving = false;
                // 목표 도달 후, 다음 이동까지 대기 시간을 설정
                moveTimer = Random.Range(minWaitTime, maxWaitTime);
                Debug.Log($"[캐릭터 움직임] 목표 도달! {moveTimer:F2}초 동안 대기합니다.");
            }
        }
        else // 2. 대기 중일 때
        {
            if (moveTimer > 0)
            {
                moveTimer -= Time.deltaTime;
            }

            if (moveTimer <= 0)
            {
                SetNewTarget(); // 대기 시간이 끝나면 새 목표 설정
            }
            // 애니메이션
            if (characterAnimator != null)
            {
                characterAnimator.SetBool(IsWalkingParam, isMoving);
            }
        }
    }

    private void SetNewTarget()
    {
        //Y 위치
        float randomY = Random.Range(yNear, yFar); // yNear ~ yFar 사이에서 Y 좌표 무작위 선택

        //Y 위치에 따른 X축 계산
        (float minX, float maxX) = CalculateMoveBounds(randomY);

        //범위 내에서 X 
        float randomX = Random.Range(minX, maxX);

        //새로운 목표 위치 설정
        currentTargetPosition = new Vector3(randomX, randomY, mainCharacter.position.z);

        // 5. 캐릭터의 방향을 목표를 향하도록 뒤집기
        FlipCharacter(currentTargetPosition.x > mainCharacter.position.x);

        isMoving = true;
        Debug.Log($"[캐릭터 움직임] 새 목표 설정: X = {randomX:F2} (Y = {randomY:F2})로 이동 시작");
    }

    // 캐릭터의 좌우 방향을 변경합니다.
    private void FlipCharacter(bool faceRight)
    {
        // Transform의 로컬 스케일을 사용하여 캐릭터를 뒤집습니다.
        Vector3 localScale = mainCharacter.localScale;

        if (faceRight)
        {
            // 오른쪽을 볼 때 (스케일 x > 0)
            localScale.x = Mathf.Abs(localScale.x);
        }
        else
        {
            // 왼쪽을 볼 때 (스케일 x < 0)
            localScale.x = -Mathf.Abs(localScale.x);
        }
        mainCharacter.localScale = localScale;
    }
   
    private (float minX, float maxX) CalculateMoveBounds(float currentY)
    {
        float t = Mathf.InverseLerp(yNear, yFar, currentY);

        t = Mathf.Clamp01(t);

        float minX = Mathf.Lerp(xMinNear, xMinFar, t);
        float maxX = Mathf.Lerp(xMaxNear, xMaxFar, t);

        return (minX, maxX);
    }

    private IEnumerator HandleBlinkRoutine()
    {
        while (true)
        {
            // 1. 다음 깜빡임까지의 무작위 대기 시간
            float waitTime = Random.Range(3.0f, 7.0f); // 3초 ~ 7초 사이
            yield return new WaitForSeconds(waitTime);

            // 2. [핵심 제한] 걷는 중이 아닐 때 (isMoving == false)만 깜빡임 실행
            if (!isMoving && characterAnimator != null)
            {
                // Blink Trigger를 실행하여 눈 깜빡임 애니메이션을 재생
                characterAnimator.SetTrigger(BlinkTrigger);
                Debug.Log("[Animation] Blink Trigger 실행.");
            }
            else if (isMoving)
            {
                // 걷는 중이라면 waitTime이 끝났더라도 다음 프레임에 다시 확인
                yield return null;
            }
        }
    }


    private void DisplayProfile(string nickname)
    {
        if (profileNicknameText != null)
        {
            profileNicknameText.text = nickname;
            Debug.Log($"로비 진입: 사용자 '{nickname}' 프로필 표시 완료.");
        }
        else
        {
            Debug.LogError("프로필 닉네임 텍스트 컴포넌트(profileNicknameText)가 연결되지 않았습니다.");
        }
    }
 
    // 이벤트 버튼 클릭 로직 (토글)
    public void OpenEventPanel()
    {
        // 닫혀있으면 엽니다.
        if (!isEventPanelOpen)
        {
            SetEventPanelState(true);
        }
        else
        {
            // 이미 열려있으면 닫습니다. (로비의 메인 이벤트 버튼용)
            SetEventPanelState(false);
        }
    }

    // 배경 클릭 시 전체 이벤트 패널을 닫는 함수 (새로 추가)
    public void CloseAllEventUI()
    {
        // 디테일 패널을 먼저 닫고, 전체 이벤트 패널을 닫도록 상태를 설정
        if (eventManager != null)
        {
            eventManager.CloseEventDetail(); // 상세 패널 닫기 (열려있다면)
        }
        SetEventPanelState(false); // 전체 이벤트 패널 닫기
    }
    // 전체 우편함 패널을 닫는 함수 (새로 추가)
    public void CloseAllMailUI()
    {
        SetMailPanelState(false);
    }

    // 이벤트 패널 상태를 설정하는 공통 함수
    private void SetEventPanelState(bool open)
    {
        if (eventManager != null)
        {
            isEventPanelOpen = open;
            eventManager.ToggleEventPanel(open);

            Debug.Log($"[UI] 이벤트 패널 상태: {(open ? "열림" : "닫힘")}");
        }
        else
        {
            Debug.LogError("이벤트 기능 사용 불가: EventManager가 LobbyManager에 연결되지 않았습니다!");
        }
    }
    
    // 우편함 버튼 클릭 로직 (토글) (수정)
    public void OpenMailbox()
    {
        // 이벤트 패널이 열려있으면 닫고 우편함을 엽니다.
        if (isEventPanelOpen) SetEventPanelState(false);

        // 닫혀있으면 엽니다.
        if (!isMailPanelOpen)
        {
            SetMailPanelState(true);
        }
        else
        {
            // 이미 열려있으면 닫습니다.
            SetMailPanelState(false);
        }
    }
    // 우편함 패널 상태를 설정하는 공통 함수 (새로 추가)
    private void SetMailPanelState(bool open)
    {
        if (mailManager != null)
        {
            isMailPanelOpen = open;
            mailManager.ToggleMailPanel(open);

            Debug.Log($"[UI] 우편함 패널 상태: {(open ? "열림" : "닫힘")}");
        }
        else
        {
            Debug.LogError("우편함 기능 사용 불가: MailManager가 LobbyManager에 연결되지 않았습니다!");
        }
    }
    // 출석 보상 패널
    public void OnAttendanceButtonClicked()
    {
        if (attendanceManager != null)
        {
            attendanceManager.OpenAttendanceUI();
        }
        else
        {
            Debug.LogError("DailyAttendanceManager가 연결되지 않았습니다.");
        }
    }
    public void OnCloseAttendancePanelClicked()
    {
        if (attendanceManager != null)
        {
            attendanceManager.CloseAttendanceUI();
        }
    }
    public void OpenSettings() { Debug.Log("설정 버튼 클릭 (기능 미구현)"); }
    public void OpenWardrobe() { Debug.Log("옷장 버튼 클릭 (기능 미구현)"); }
}
