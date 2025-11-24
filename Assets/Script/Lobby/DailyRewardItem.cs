//using UnityEngine;
//using UnityEngine.UI;

//public class DailyRewardItem : MonoBehaviour
//{
//    public enum RewardState { Locked, Available, Claimed }

//    // Inspector에서 각 보상 슬롯에 연결
//    public Button claimButton;
//    public Image claimedImage; // 이미 보상을 받았음을 표시하는 이미지
//    public GameObject lockedOverlay; // 잠금 상태를 표시하는 오브젝트

//    void OnDestroy()
//    {
//        Debug.Log($"[DailyRewardItem] OnDestroy called for {name}. claimButton null? {claimButton == null}\nStack:\n{System.Environment.StackTrace}");
//    }

//    public void SetState(RewardState state)
//    {
//        if (claimButton == null && claimedImage == null && lockedOverlay == null) return;

//        switch (state)
//        {
//            case RewardState.Locked:
//                if (claimButton != null) claimButton.interactable = false;
//                claimedImage.gameObject.SetActive(false);
//                if (lockedOverlay != null) lockedOverlay.SetActive(true);
//                break;
//            case RewardState.Available:
//                claimButton.interactable = true; // 클릭 가능
//                claimedImage.gameObject.SetActive(false);
//                if (lockedOverlay != null) lockedOverlay.SetActive(false);
//                break;
//            case RewardState.Claimed:
//                claimButton.interactable = false; // 클릭 불가능
//                claimedImage.gameObject.SetActive(true); // 완료 표시
//                if (lockedOverlay != null) lockedOverlay.SetActive(false);
//                break;
//        }
//    }
//}

using UnityEngine;
using UnityEngine.UI;

public class DailyRewardItem : MonoBehaviour
{
    public enum RewardState { Locked, Available, Claimed }

    public Button claimButton;
    public Image claimedImage;
    public GameObject lockedOverlay;

    void OnDestroy()
    {
        Debug.Log($"[DailyRewardItem] OnDestroy called for {name}. claimButton null? {claimButton == null}\nStack:\n{System.Environment.StackTrace}");
    }

    public void SetState(RewardState state)
    {
        // 방어: 모든 UI가 없으면 반환
        if (claimButton == null && claimedImage == null && lockedOverlay == null) return;

        switch (state)
        {
            case RewardState.Locked:
                if (claimButton != null) claimButton.interactable = false;
                if (claimedImage != null && claimedImage.gameObject != null) claimedImage.gameObject.SetActive(false);
                if (lockedOverlay != null) lockedOverlay.SetActive(true);
                break;
            case RewardState.Available:
                if (claimButton != null) claimButton.interactable = true;
                if (claimedImage != null && claimedImage.gameObject != null) claimedImage.gameObject.SetActive(false);
                if (lockedOverlay != null) lockedOverlay.SetActive(false);
                break;
            case RewardState.Claimed:
                if (claimButton != null) claimButton.interactable = false;
                if (claimedImage != null && claimedImage.gameObject != null) claimedImage.gameObject.SetActive(true);
                if (lockedOverlay != null) lockedOverlay.SetActive(false);
                break;
        }
    }
}
