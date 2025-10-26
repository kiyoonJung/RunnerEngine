using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 오버 씬에서 최종 점수와 최고 점수를 표시하고, 버튼 클릭을 처리하는 스크립트입니다.
/// </summary>
public class GameOverDisplay : MonoBehaviour
{
    [Header("UI Components (Inspector에서 연결 필수)")]
    // 이 게임에서 획득한 최종 점수를 표시할 Text (예: "점수: 123")
    public TextMeshProUGUI finalScoreText;

    // 계정의 역대 최고 점수를 표시할 Text (예: "최고 기록: 456")
    public TextMeshProUGUI bestScoreText;

    // 최고 점수 갱신 시 보여줄 "NEW BEST!" 메시지 UI (선택 사항)
    public GameObject newBestScoreIndicator;

    void Start()
    {
        if (ScoreManager.Instance == null)
        {
            Debug.LogError("ScoreManager 인스턴스를 찾을 수 없습니다.");
            if (finalScoreText != null) finalScoreText.text = "ERROR";
            if (bestScoreText != null) bestScoreText.text = "ERROR";
            return;
        }

        // 1. 점수 데이터 가져오기
        int finalScore = ScoreManager.Instance.GetCurrentScore();
        int bestScore = GetSafeBestScore(); // PlayerPrefs에서 현재 최고 점수 로드

        // 2. 현재 점수 표시
        if (finalScoreText != null)
        {
            finalScoreText.text = $"현재 점수: {finalScore}";
        }

        // 2. 최고 점수 표시
        if (bestScoreText != null)
        {
            bestScoreText.text = $"최고 기록: {bestScore}";
        }

        // 3. 최고 점수 갱신 여부 표시 (New Best!)
        if (newBestScoreIndicator != null)
        {
            // 최종 점수가 최고 점수와 같을 때 (ScoreManager에서 이미 갱신 처리를 했음)
            bool isNewBest = finalScore == bestScore && finalScore > 0;
            newBestScoreIndicator.SetActive(isNewBest);
        }
    }

    /// <summary>
    /// PlayerPrefs에서 현재 학생의 최고 점수를 불러오는 간단한 함수입니다.
    /// (ScoreManager에서 이미 갱신되어 저장되었다고 가정)
    /// </summary>
    private int GetSafeBestScore()
    {
        string studentId = PlayerPrefs.GetString("CurrentStudentId", "99990001");
        string key = $"BestScore_{studentId}";
        return PlayerPrefs.GetInt(key, 0);
    }

    // --- 버튼 함수 ---

    public void GoToLobby()
    {
        SceneManager.LoadScene("LobbyScene");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("MainGameScene");
    }
}
