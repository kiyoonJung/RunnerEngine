using UnityEngine;
using UnityEngine.EventSystems;


public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject explanationPanel;

    void Start()
    {
        if (explanationPanel == null)
        {
            Debug.LogError($"[TooltipTrigger] 설명 패널(explanationPanel)이 {gameObject.name} 오브젝트에 연결되지 않았습니다. Inspector를 확인하세요.");
            return;
        }

        explanationPanel.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (explanationPanel != null)
        {
            // 연결된 설명 패널을 활성화합니다.
            explanationPanel.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (explanationPanel != null)
        {
            // 연결된 설명 패널을 비활성화합니다.
            explanationPanel.SetActive(false);
        }
    }
}