using UnityEngine;
using UnityEngine.UI;

public class DialogueController : MonoBehaviour
{
    // === 인스펙터 설정 변수 ===
    [Header("대화창 오브젝트")]
    // 씬에서 숨겨진 상태인 대화창 오브젝트를 여기에 연결합니다.
    public GameObject dialoguePanel;

    // === 상태 변수 ===
    private bool isDialogueActive = false;

    void Start()
    {
        // 1. 게임 시작 시 대화창이 확실히 숨겨지도록 설정
        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            dialoguePanel.SetActive(false);
        }
    }

    // 이 함수를 버튼의 On Click() 이벤트에 연결할 것입니다.
    public void ToggleDialogue()
    {
        if (dialoguePanel == null)
        {
            Debug.LogError("Dialogue Panel 오브젝트가 연결되지 않았습니다.");
            return;
        }

        // 켜져 있다면 끄고, 꺼져 있다면 켜는 토글(Toggle) 기능 구현
        isDialogueActive = !isDialogueActive; // 상태 반전

        dialoguePanel.SetActive(isDialogueActive);

        if (isDialogueActive)
        {
            Debug.Log("대화창 활성화.");
        }
        else
        {
            Debug.Log("대화창 비활성화.");
        }
    }
}