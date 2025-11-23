using UnityEngine;
using Firebase.Firestore;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;
using System.Collections.Generic;

public class TopMessageManager : MonoBehaviour
{
    // --- UI 연결 ---
    [Header("UI Components")]
    public GameObject topMessagePanel;         // 1등 메시지 전체 패널 (옵션)
    public Image messageAreaImage;              // 메시지 입력 배경 Image (색상 변경용)
    public TMP_InputField messageInputField;    // 1등 메시지를 표시/입력할 InputField
    public Button editButton;                  // 편집 버튼 (연필 아이콘)
    public Button saveButton;                  // 저장 버튼 (체크 아이콘)

    // --- 색상 설정 ---
    [Header("Color Settings")]
    public Color readModeColor = new Color(0.3f, 0.3f, 0.3f, 1.0f); // 어두운 회색 (기본)
    public Color editModeColor = new Color(0.5f, 0.7f, 0.9f, 1.0f); // 밝은 파란색 계열 (편집 모드)

    // --- Firebase 설정 ---
    private FirebaseFirestore db;
    private const string COLLECTION_NAME = "stage_top_messages"; // 스테이지별 메시지 저장 컬렉션
    private string currentStageId = "stage1"; // 현재 스테이지 ID (stage1, stage2 등으로 변경됨)
    private string currentUserId = "PLAYER_USER_ID_PLACEHOLDER";
    private bool isTopRanker = false; // 현재 유저가 1위인지 여부

    void Awake()
    {
        // 1. Firebase 초기화
        db = FirebaseFirestore.DefaultInstance;

        // 2. 유저 ID 로드
        currentUserId = PlayerPrefs.GetString("CurrentID", "GUEST_USER");

        // 3. 버튼 리스너 연결
        if (editButton != null) editButton.onClick.AddListener(EnterEditMode);
        if (saveButton != null) saveButton.onClick.AddListener(SaveMessage);

        // 4. 초기 상태 설정
        SetUIMode(false); // 초기에는 읽기 모드로 시작

        // 5. InputField 설정
        if (messageInputField != null)
        {
            // InputField의 색상도 Image 컴포넌트를 사용해야 변경 가능
            if (messageAreaImage == null)
            {
                messageAreaImage = messageInputField.GetComponent<Image>();
            }
            messageInputField.interactable = false; // 기본적으로 입력 불가능
        }
    }

    /// <summary>
    /// 랭킹 매니저에서 스테이지가 변경되거나, 랭킹 로드 후 1위 여부가 확인되면 호출됩니다.
    /// </summary>
    /// <param name="stageId">현재 스테이지 번호 (1 또는 2)</param>
    /// <param name="isUserTopRanker">현재 접속 유저가 해당 스테이지의 1위인지 여부</param>
    public void UpdateTopRankInfo(int stageId, bool isUserTopRanker)
    {
        currentStageId = "stage" + stageId;
        isTopRanker = isUserTopRanker;

        // UI 상태 (버튼 활성화/비활성화) 결정
        editButton?.gameObject.SetActive(isTopRanker);
        saveButton?.gameObject.SetActive(false); // 저장 버튼은 편집 모드에서만

        // 메시지 로드
        LoadTopMessage();
    }

    /// <summary>
    /// Firestore에서 현재 스테이지의 1위 메시지를 불러와 UI에 표시합니다.
    /// </summary>
    public async void LoadTopMessage()
    {
        if (messageInputField == null) return;
        messageInputField.text = "메시지를 불러오는 중...";
        SetUIMode(false); // 메시지 로드 시 읽기 모드 강제 적용

        DocumentReference docRef = db.Collection(COLLECTION_NAME).Document(currentStageId);

        try
        {
            DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

            if (snapshot.Exists)
            {
                // 데이터 파싱
                string topMessage = snapshot.GetValue<string>("message") ?? "아직 등록된 메시지가 없습니다.";
                messageInputField.text = topMessage;
                Debug.Log($"[{currentStageId}] 메시지 로드 성공: {topMessage}");
            }
            else
            {
                // 문서가 없는 경우
                messageInputField.text = "아직 등록된 메시지가 없습니다.";
            }
        }
        catch (System.Exception e)
        {
            messageInputField.text = "메시지 로드 실패";
            Debug.LogError($"1등 메시지 로드 실패: {e}");
        }
    }

    /// <summary>
    /// UI를 읽기 모드 또는 편집 모드로 설정합니다.
    /// </summary>
    private void SetUIMode(bool isEditMode)
    {
        if (messageInputField == null) return;

        Color targetColor = isEditMode ? editModeColor : readModeColor;

        if (messageAreaImage != null)
        {
            messageAreaImage.color = targetColor;
        }

        // 1등인 경우에만 편집 모드에서 입력 가능하게 설정
        messageInputField.interactable = isEditMode && isTopRanker;

        // 버튼 표시 상태 변경
        if (isTopRanker)
        {
            editButton?.gameObject.SetActive(!isEditMode); // 편집 모드 해제 시 편집 버튼 표시
            saveButton?.gameObject.SetActive(isEditMode);  // 편집 모드 진입 시 저장 버튼 표시
        }
        else
        {
            editButton?.gameObject.SetActive(false); // 1등이 아니면 두 버튼 모두 숨김
            saveButton?.gameObject.SetActive(false);
        }
    }

    // --- 버튼 액션 ---

    /// <summary>
    /// 편집 버튼 클릭 시: 편집 모드로 전환합니다.
    /// </summary>
    public void EnterEditMode()
    {
        if (!isTopRanker) return; // 1위가 아니면 기능 무시

        SetUIMode(true);
        messageInputField.Select(); // InputField에 포커스
        Debug.Log("편집 모드 진입");
    }

    /// <summary>
    /// 저장 버튼 클릭 시: 메시지를 Firestore에 저장하고 읽기 모드로 전환합니다.
    /// </summary>
    public async void SaveMessage()
    {
        if (!isTopRanker) return; // 1위가 아니면 기능 무시

        string messageToSave = messageInputField.text;

        // 텍스트 길이 제한 (옵션)
        if (messageToSave.Length > 30)
        {
            messageToSave = messageToSave.Substring(0, 30);
            messageInputField.text = messageToSave;
        }

        DocumentReference docRef = db.Collection(COLLECTION_NAME).Document(currentStageId);

        // 저장할 데이터 딕셔너리
        Dictionary<string, object> messageData = new Dictionary<string, object>
        {
            { "message", messageToSave },
            { "author_id", currentUserId },
            { "timestamp", FieldValue.ServerTimestamp } // 저장 시간 기록
        };

        try
        {
            await docRef.SetAsync(messageData, SetOptions.MergeAll); // 기존 필드를 덮어쓰지 않고 병합
            Debug.Log($"1등 메시지 저장 성공! [{currentStageId}]");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"1등 메시지 저장 실패: {e}");
        }

        // 저장 후 읽기 모드로 복귀
        SetUIMode(false);
    }
}