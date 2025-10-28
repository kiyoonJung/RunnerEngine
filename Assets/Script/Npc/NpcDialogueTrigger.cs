using UnityEngine;

public class NpcDialogueTrigger : MonoBehaviour
{
    // Inspector에서 연결할 NpcTextData 에셋
    public NpcTextData npcTextToDisplay; // 변수 이름 변경: dialogueToDisplay -> npcTextToDisplay

    private void OnMouseDown()
    {
        // Manager의 StartNpcText 함수 호출
        if (npcTextToDisplay != null)
        {
            NpcTextManager.Instance.StartNpcText(npcTextToDisplay); // 함수 이름 변경 반영
        }
    }
}