using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NpcTextManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("전체 대화창 UI의 최상위 GameObject")]
    public GameObject npcTextPanel; // 이름 변경: dialoguePanel -> npcTextPanel
    public static NpcTextManager Instance { get; private set; }
    public TextMeshProUGUI characterNameText;
    public TextMeshProUGUI dialogueContentText; // 내부 변수 이름은 유지해도 무방 (대화 내용 자체를 의미)

    // --- 내부 변수 ---
    private bool isDialogueActive = false; // 내부 사용 변수이므로 유지해도 무방
    private NpcTextData currentNpcText; // 이름 변경: currentDialogue -> currentNpcText
    private int currentSentenceIndex = 0;

    private void Awake()
    {
        // 2. Instance 할당 (Awake 시점에 현재 이 스크립트 인스턴스를 Instance 변수에 저장)
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // 필요하다면 주석 해제
        }
        else
        {
            // 이미 다른 인스턴스가 존재하면 현재 게임 오브젝트를 파괴하여 단일 인스턴스 보장
            Destroy(gameObject);
        }

        // 초기에는 NpcTextPanel을 비활성화 상태로 시작
        npcTextPanel.SetActive(false);
    }
    void Update()
    {
        if (isDialogueActive)
        {
            if (Input.GetMouseButtonDown(0))
            {
                DisplayNextSentence();
            }
        }
    }
    /// 외부(NPC 클릭 등)에서 호출하여 텍스트 출력을 시작합니다.
    /// <param name="data">표시할 NpcTextData ScriptableObject</param>
    public void StartNpcText(NpcTextData data) // 함수 이름 변경: StartDialogue -> StartNpcText
    {
        if (isDialogueActive) return;

        currentNpcText = data; // 이름 변경 반영
        currentSentenceIndex = 0;
        isDialogueActive = true;

        // NpcTextPanel UI 활성화
        npcTextPanel.SetActive(true); // 이름 변경 반영

        // 첫 번째 문장 표시
        DisplayNextSentence();
    }

    /// 다음 문장으로 넘어가거나 텍스트 출력을 종료합니다.
    public void DisplayNextSentence()
    {
        if (!isDialogueActive) return;

        // currentNpcText 사용
        if (currentSentenceIndex >= currentNpcText.sentences.Length)
        {
            // 모든 문장을 다 보여줬다면 종료
            HideNpcText(); // 함수 이름 변경 반영
            return;
        }

        // currentNpcText 사용
        string name = currentNpcText.names[currentSentenceIndex];
        string content = currentNpcText.sentences[currentSentenceIndex];

        // UI에 내용 반영 (변수 이름은 유지)
        characterNameText.text = name;
        dialogueContentText.text = content;

        currentSentenceIndex++;
    }

    /// NpcTextPanel을 닫고 상태를 초기화합니다.
    public void HideNpcText() // 함수 이름 변경: HideDialogue -> HideNpcText
    {
        isDialogueActive = false;
        npcTextPanel.SetActive(false); // 이름 변경 반영
        currentNpcText = null; // 이름 변경 반영
    }
}