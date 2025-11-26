using UnityEngine;
using UnityEngine.UI; 
using UnityEngine.SceneManagement;

using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
public class LevelSelect : MonoBehaviour
{
    public Button normalButton;
    public Button hardButton;
    public Button veryHardButton;

    public GameObject normalLock;
    public GameObject hardLock;
    public GameObject veryHardLock;

    void Start()
    {
        
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 2);

        if (unlockedLevel >= 2)
        {
            normalButton.interactable = true; 
            normalLock.SetActive(false);     
        }
        else
        {
            normalButton.interactable = false; 
            normalLock.SetActive(true);
        }

        if (unlockedLevel >= 3)
        {
            hardButton.interactable = true;
            hardLock.SetActive(false);
        }
        else
        {
            hardButton.interactable = false;
            hardLock.SetActive(true);
        }

        if (unlockedLevel >= 4)
        {
            veryHardButton.interactable = true;
            veryHardLock.SetActive(false);
        }
        else
        {
            veryHardButton.interactable = false;
            veryHardLock.SetActive(true);
        }
    }

    public void SelectDifficulty(string difficulty)
    {
        float multiplier = 1.0f;

        // 초기값을 'easy' 또는 'stage1'로 통일하여 ScoreManager에서 기본 필드("best_score")를 사용하도록 유도합니다.
        string scoreModeKey = "easy";

        if (difficulty == "stage 2")
        {
            multiplier = 1.5f;
            scoreModeKey = "stage2";

            PlayerPrefs.SetString("CurrentDifficultyKey", difficulty);
            PlayerPrefs.SetFloat("CurrentDifficultyMultiplier", multiplier);

            PlayerPrefs.SetString("CurrentScoreMode", scoreModeKey);
            PlayerPrefs.Save();

            SceneManager.LoadScene("Play2 Scene");
        }
        else if (difficulty == "stage 1")
        {
            multiplier = 1.0f;
            scoreModeKey = "easy"; // ScoreManager에서 'best_score' 필드를 사용하도록 'easy'로 설정

            PlayerPrefs.SetString("CurrentDifficultyKey", difficulty);
            PlayerPrefs.SetFloat("CurrentDifficultyMultiplier", multiplier);

            PlayerPrefs.SetString("CurrentScoreMode", scoreModeKey);
            PlayerPrefs.Save();

            SceneManager.LoadScene("Play Scene");
        }
        else
        {
            // stage 3, 4 등 아직 씬이 없는 경우 기본 씬으로 보냅니다.
            Debug.LogWarning("Loading default 'Play Scene' for: " + difficulty);

            scoreModeKey = "easy"; // 미정 난이도도 기본 필드를 사용하도록 설정

            PlayerPrefs.SetString("CurrentDifficultyKey", difficulty);
            PlayerPrefs.SetFloat("CurrentDifficultyMultiplier", multiplier);
            PlayerPrefs.SetString("CurrentScoreMode", scoreModeKey);
            PlayerPrefs.Save();

            SceneManager.LoadScene("Play Scene");
        }

        PlayerPrefs.SetString("CurrentScoreMode", scoreModeKey);
        PlayerPrefs.SetFloat("CurrentDifficultyMultiplier", multiplier);


        //난이도 정보
        GameManager.selectedDifficulty = difficulty;
        //파이어베이스 접근
        FirebaseFirestore firestore = FirebaseManager.Instance.db;
        //데이터 보낼 내용
        Dictionary<string, object> logData = new Dictionary<string, object>
        {
            // 사용자가 선택한 난이도
            { "difficulty", difficulty }, 
            // 로그가 기록된 서버 시간 (정확한 시간 기록)
            { "timestamp", FieldValue.ServerTimestamp }
        };
        //데이터베이스에 로그 보내기
        firestore.Collection("difficulty_logs").AddAsync(logData).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"난이도 '{difficulty}' 로그 기록 실패: " + task.Exception);
            }
            else
            {
                Debug.Log($"난이도 '{difficulty}' 로그 기록 성공!");
            }
        });
    }
}