using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 랭킹 목록에서 개별 항목(한 줄)의 UI 요소를 관리합니다.
/// 이 스크립트는 랭킹 항목 프리팹의 루트 오브젝트에 부착됩니다.
/// </summary>
public class RankingEntryUI : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI rankText;        // 순위 (예: 1st, 2nd)
    public Image profileImage;              // 프로필 사진
    public TextMeshProUGUI nicknameText;    // 닉네임
    public TextMeshProUGUI levelText;       // 레벨
    public TextMeshProUGUI titleText;       // 칭호
    public TextMeshProUGUI scoreText;       // 점수
    public Image gradeImage;                // 등급 이미지 (예: Master, Diamond)
    public GameObject highlightPanel;       // 내 순위일 경우 활성화할 하이라이트 패널

    // 등급 이미지를 동적으로 설정하기 위한 스케일러블한 함수 (RankingManager에서 호출)
    public void SetGradeImage(Sprite gradeSprite)
    {
        if (gradeImage != null)
        {
            gradeImage.sprite = gradeSprite;
            // 스프라이트가 null이 아니면 활성화합니다.
            gradeImage.gameObject.SetActive(gradeSprite != null);
        }
    }

    public void Initialize(int rank, string nickname, long score, int level, string title, Sprite gradeSprite, bool isPlayer)
    {
        // 1. 순위 설정
        rankText.text = (rank > 0) ? rank.ToString() : "-";

        // 2. 닉네임, 점수 설정
        nicknameText.text = nickname;
        scoreText.text = score.ToString("N0"); // 콤마 포맷 적용

        // [핵심 수정] 레벨과 칭호를 분리된 UI 요소에 각각 설정
        if (levelText != null)
        {
            levelText.text = $"Lv.{level}";
        }
        if (titleText != null)
        {
            titleText.text = title;
        }

        // 3. 등급 이미지 설정
        SetGradeImage(gradeSprite);

        // 4. 내 순위 하이라이트 설정
        if (highlightPanel != null)
        {
            highlightPanel.SetActive(isPlayer);
        }
    }
}