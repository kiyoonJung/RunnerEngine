using UnityEngine;
using System; // TimeSpan을 사용하기 위해 필요
using System.Collections.Generic;
// using UnityEngine.UI; // Button, Image 컴포넌트를 위해 필요
[System.Serializable]
public class MailData
{
    // 우편함 항목의 고유 ID (관리용)
    public int Id;

    // 우편함의 제목
    public string Title;

    // 우편함 내용 (예: "골드 x100,000")
    public string Content;

    // 우편함 보상 아이템의 ID (예: "warm_carpet")
    public string RewardItemId;

    // 우편함에 첨부된 아이템의 이미지 (Sprite)
    public Sprite ItemImage;

    // 우편함 만료 기간
    // 실제 게임에서는 DateTime을 사용하지만, 여기서는 간단하게 D-day를 기준으로
    public int DaysRemaining;

    // 보상 수령 완료 여부
    [HideInInspector] // Inspector에서는 숨김 처리
    public bool IsReceived = false;
}
