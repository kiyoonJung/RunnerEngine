using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using Firebase.Firestore;
using System.Collections.Generic;
/// <summary>
/// 게임 오버 씬에서 최종 점수와 최고 점수를 표시하고, 버튼 클릭을 처리하는 스크립트입니다.
/// </summary>
public class ScoreDisplay : MonoBehaviour
{
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI bestScoreText;
    public GameObject newBestScoreIndicator;

    public TextMeshProUGUI levelText;
    public TextMeshProUGUI expGainedText;
    public GameObject levelUpIndicator;

    public TextMeshProUGUI currentGoldText;
    public TextMeshProUGUI goldGainedText;
    private int initialGold; // 현재 골드
    private int finalGold;   // 최종 골드
    private float goldAnimationDuration = 1.0f; // 애니메이션 지속 시간 (초)
    private float goldAnimationStartTime;
    private bool isAnimatingGold = false;

    private FirebaseFirestore db;
    private string currentUserId;

    void Start()
    {
        currentUserId = PlayerPrefs.GetString("CurrentID", "99990001");
        db = FirebaseFirestore.DefaultInstance;

        if (ScoreManager.Instance == null)
        {
            Debug.LogError("ScoreManager 인스턴스를 찾을 수 없습니다.");
            if (finalScoreText != null) finalScoreText.text = "ERROR";
            if (bestScoreText != null) bestScoreText.text = "ERROR";
            return;
        }

        // 비동기 레벨 처리 시작
        InitializeAndProcessGameResultAsync();
    }

    void Update()
    {
        if (isAnimatingGold && currentGoldText != null)
        {
            float elapsed = Time.time - goldAnimationStartTime;
            float progress = Mathf.Clamp01(elapsed / goldAnimationDuration);

            // 현재 표시해야 할 골드 값
            int currentDisplayedGold = Mathf.RoundToInt(Mathf.Lerp(initialGold, finalGold, progress));

            currentGoldText.text = currentDisplayedGold.ToString("N0"); // 콤마(,) 표시

            if (progress >= 1.0f)
            {
                isAnimatingGold = false;
            }
        }
    }

    private async void InitializeAndProcessGameResultAsync()
    {
        // 1. 점수 데이터 가져오기
        int finalScore = ScoreManager.Instance.GetCurrentScore();
        int bestScore = GetSafeBestScore(); // PlayerPrefs에서 현재 최고 점수 로드

        // 레벨 가져오기
        (int currentLevel, int currentExp) = await LoadPlayerLevelDataAsync();
        // 경험치 계산
        int gainedExp = CalculateGainedExp(finalScore);

        // 1. 골드 데이터
        initialGold = await LoadPlayerGoldAsync(); // 새로 만들 함수
        // 2. 획득 골드 계산
        int gainedGold = CalculateGainedGold(finalScore); // 새로 만들 함수
        finalGold = initialGold + gainedGold;

        // 저장
        (int newLevel, int newExp, bool leveledUp, int requiredExp) =
            UpdatePlayerLevel(currentLevel, currentExp, gainedExp);

        await SavePlayerLevelAndGoldDataAsync(newLevel, newExp, finalGold);
        await SaveScoreByDifficultyAsync(finalScore);

        // 6. UI 표시 (저장이 완료된 후)
        DisplayScores(finalScore, bestScore);
        DisplayLevelInfo(newLevel, newExp, gainedExp, leveledUp, requiredExp);

        DisplayGoldInfo(gainedGold); // 획득 골드 표시
        StartGoldAnimation();
    }

    private (int, int, bool, int) UpdatePlayerLevel(int level, int exp, int gainedExp)
    {
        exp += gainedExp;
        bool leveledUp = false;

        int expToNextLevel = GetExpRequiredForLevel(level);

        while (exp >= expToNextLevel)
        {
            exp -= expToNextLevel;
            level++;
            leveledUp = true;
            expToNextLevel = GetExpRequiredForLevel(level);
        }

        return (level, exp, leveledUp, expToNextLevel);
    }

    // 최종 점수를 기반으로 획득 경험치를 계산
    private int CalculateGainedExp(int finalScore)
    {
        // 난이도 가산점
        float multiplier = PlayerPrefs.GetFloat("CurrentDifficultyMultiplier", 1.0f);

        // 경험치 계산 (예: 점수의 10%를 경험치로)
        int baseExp = finalScore / 10;
        int gainedExp = Mathf.RoundToInt(baseExp * multiplier);
        Debug.Log($"기본 EXP: {baseExp}, 난이도 가산점: x{multiplier}, 최종 획득 EXP: {gainedExp}");

        return Mathf.Max(1, gainedExp);
    }

    // 현재 레벨에서 다음 레벨로 가기 위해 필요한 총 경험치량을 반환.
    private int GetExpRequiredForLevel(int level)
    {
        // 레벨별 필요 경험치 정의 (예: 레벨이 올라갈수록 필요 경험치 증가)
        return 10 + (level * 20);
    }

    //Firebase
    private async Task<(int, int)> LoadPlayerLevelDataAsync()
    {
        int level = 1;
        int exp = 0;

        DocumentReference docRef = db.Collection("alphatestusers").Document(currentUserId);
        DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

        if (snapshot.Exists)
        {
            // 데이터가 존재하면 필드 값을 가져옵니다.
            if (snapshot.TryGetValue("level", out object levelObj))
            {
                level = System.Convert.ToInt32(levelObj);
            }
            if (snapshot.TryGetValue("exp", out object expObj))
            {
                exp = System.Convert.ToInt32(expObj);
            }
        }
        else
        {
            Debug.Log($"사용자 문서({currentUserId})가 Firestore에 없습니다. 기본 레벨로 시작합니다.");
        }

        return (level, exp);
    }

    // 업데이트된 레벨 데이터를 Firestore에 비동기로 저장합니다.
    private async Task SavePlayerLevelAndGoldDataAsync(int level, int exp, int gold)
    {
        DocumentReference docRef = db.Collection("alphatestusers").Document(currentUserId);

        Dictionary<string, object> userData = new Dictionary<string, object>
    {
        { "level", level },
        { "exp", exp },
        { "gold", gold } // 골드 필드 추가
    };

        try
        {
            await docRef.SetAsync(userData, SetOptions.MergeAll);
            Debug.Log($"Firestore에 level/exp/gold 저장 완료.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Firestore 저장 오류: {e.Message}");
        }
    }

    // 골드
    private int CalculateGainedGold(int finalScore)
    {
        float multiplier = PlayerPrefs.GetFloat("CurrentDifficultyMultiplier", 1.0f);
        int baseGold = finalScore;
        int gainedGold = Mathf.RoundToInt(baseGold * multiplier);
        return gainedGold;
    }
    private async Task<int> LoadPlayerGoldAsync()
    {
        // LoadPlayerLevelDataAsync와 동일한 경로 사용
        DocumentReference docRef = db.Collection("alphatestusers").Document(currentUserId);
        DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

        int gold = 0;

        if (snapshot.Exists)
        {
            // 필드명은 "gold"로 가정
            if (snapshot.TryGetValue("gold", out object goldObj))
            {
                gold = System.Convert.ToInt32(goldObj);
            }
        }
        return gold;
    }

    private async Task SaveScoreByDifficultyAsync(int finalScore)
    {
        string difficultyKey = PlayerPrefs.GetString("CurrentDifficultyKey", "Default");
        if (difficultyKey == "Default")
        {
            Debug.LogWarning("CurrentDifficultyKey 로드 실패! 'Default' 경로에 점수를 저장합니다.");
        }
        else
        {
            Debug.Log($"CurrentDifficultyKey 로드 성공. '{difficultyKey}' 경로에 점수를 저장합니다.");
        }

        DocumentReference scoreDocRef = db.Collection("alphatestusers")
            .Document(currentUserId)
            .Collection("stage_scores")
            .Document(difficultyKey);

        CollectionReference scoresCollection = scoreDocRef.Collection("scores");
        // 저장할 데이터: 점수, 저장 시점
        Dictionary<string, object> scoreData = new Dictionary<string, object>
    {
        { "score", finalScore },
        { "timestamp", Timestamp.FromDateTime(System.DateTime.UtcNow) } // 저장 시점 기록
    };

        try
        {
            // AddAsync를 사용하여 Firestore가 자동으로 문서 ID를 생성하도록 합니다.
            await scoresCollection.AddAsync(scoreData);
            Debug.Log($"Firestore 유저 문서 내 난이도별 점수 저장 완료. 경로: {currentUserId}/stage_scores/{difficultyKey}/scores, 점수: {finalScore}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Firestore 난이도별 점수 저장 오류: {e.Message}");
        }
    }

    private void DisplayScores(int finalScore, int bestScore)
    {
        if (finalScoreText != null) finalScoreText.text = $"현재 점수: {finalScore}";
        if (bestScoreText != null) bestScoreText.text = $"최고 기록: {bestScore}";

        if (newBestScoreIndicator != null)
        {
            bool isNewBest = finalScore == bestScore && finalScore > 0;
            newBestScoreIndicator.SetActive(isNewBest);
        }
    }

    private void DisplayLevelInfo(int newLevel, int currentExp, int gainedExp, bool leveledUp, int requiredExp)
    {
        if (levelText != null)
            levelText.text = $"Lv.{newLevel} ({currentExp} / {requiredExp} EXP)";

        if (expGainedText != null)
            expGainedText.text = $"획득 경험치: +{gainedExp} EXP";

        if (levelUpIndicator != null)
            levelUpIndicator.SetActive(leveledUp);
    }

    private void DisplayGoldInfo(int gainedGold)
    {
        // 획득 골드를 표시
        if (goldGainedText != null)
        {
            goldGainedText.text = $"+{gainedGold} Gold";
        }

        // 애니메이션 시작 전 초기값 설정
        if (currentGoldText != null)
        {
            currentGoldText.text = initialGold.ToString("N0");
        }
    }

    private void StartGoldAnimation()
    {
        isAnimatingGold = true;
        goldAnimationStartTime = Time.time;
    }



    // PlayerPrefs에서 현재 학생의 최고 점수를 불러오는 간단한 함수입니다.
    private int GetSafeBestScore()
    {
        string studentId = PlayerPrefs.GetString("CurrentID", "99990001");
        string key = $"BestScore_{studentId}";
        return PlayerPrefs.GetInt(key, 0);
    }

    // 버튼 함수

    public void GoToLobby()
    {
        SceneManager.LoadScene("LobbyScene");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("MainGameScene");
    }
}
