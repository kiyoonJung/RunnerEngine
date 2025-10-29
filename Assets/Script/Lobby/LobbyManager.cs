using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Text;

public class LobbyManager : MonoBehaviour
{
    [Header("UI Components")]
    // 우측 상단 프로필 영역에 연결할 TextMeshProUGUI
    public TextMeshProUGUI profileNicknameText;
    // 이벤트 관리 컴포넌트
    public EventManager eventManager;
    // 우편함 관리 스크립트를
    public MailManager mailManager;

    private FirebaseFirestore db;

    // --- 캐릭터 움직임 관련 변수 ---
    [Header("Character Movement")]
    public Transform mainCharacter;          // 로비 중앙에 배치할 캐릭터 오브젝트 (Inspector 연결 필요)
    public float moveSpeed = 250.0f;           // 캐릭터 이동 속도
    // 캐릭터가 이동할 X축 절대 최소/최대 좌표를 설정합니다.
    public float minMoveX = -1500f;          // X축 최소 좌표
    public float maxMoveX = 800f;            // X축 최대 좌표

    public float targetReachThreshold = 50f; // 목표 위치 도달 임계값
    public float minWaitTime = 2.0f;         // 이동 후 최소 대기 시간
    public float maxWaitTime = 5.0f;         // 이동 후 최대 대기 시간

    private Vector3 initialPosition;         // 로비 중앙 초기 위치
    private Vector3 currentTargetPosition;   // 현재 목표 위치
    private float moveTimer = 0f;            // 이동/대기 타이머
    private bool isMoving = false;           // 현재 이동 중인지 여부

    private bool isEventPanelOpen = false;   // 이벤트 패널 열림 상태 추적 변수 
    private bool isMailPanelOpen = false;    // 우편함 패널 열림 상태 추적 변수  



    void Start()
    {
        // 1. 로그인 닉네임 불러오기
        string CurrentStudentId = PlayerPrefs.GetString("CurrentStudentId", "Guest");
        DisplayProfile(CurrentStudentId);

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
        }
    }

    // 캐릭터의 새 목표 위치를 설정하고 이동을 시작합니다.
    private void SetNewTarget()
    {
        // X축 범위 (300f ~ 700f) 내에서 랜덤 목표 위치 설정
        float randomX = Random.Range(minMoveX, maxMoveX);

        // Y는 현재 위치를 유지
        currentTargetPosition = new Vector3(randomX, mainCharacter.position.y, mainCharacter.position.z);

        // 캐릭터의 방향을 목표를 향하도록 뒤집기 (X축만 고려)
        FlipCharacter(currentTargetPosition.x > mainCharacter.position.x);

        isMoving = true;
        Debug.Log($"[캐릭터 움직임] 새 목표 설정: X = {randomX:F2}로 이동 시작");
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

    private void DisplayProfile(string nickname)
    {
        // ... (기존 DisplayProfile 로직 유지) ...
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
    public void OpenSettings() { Debug.Log("설정 버튼 클릭 (기능 미구현)"); }
    public void OpenWardrobe() { Debug.Log("옷장 버튼 클릭 (기능 미구현)"); }
}
