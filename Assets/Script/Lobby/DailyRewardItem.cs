using UnityEngine;
using UnityEngine.UI;

public class DailyRewardItem : MonoBehaviour
{
    public enum RewardState { Locked, Available, Claimed }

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