using UnityEngine;
using TMPro;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
using System; // Convert.ToInt32를 위해 추가

public class ScoreManager : MonoBehaviour
{
    // 오류 수정: 싱글톤 인스턴스 선언 추가
    public static ScoreManager Instance;

    // Firestore 경로 상수를 사용합니다.
    private const string APP_ID = "default-app-id"; // 현재 사용되지 않으나 유지
    private const string RANKING_COLLECTION = "rankings";

    // 이전에 논의된 UI 참조 필드 추가
    [Header("Best Score UI Reference")]
    // 최고 점수를 표시할 TMP 컴포넌트를 Inspector에서 연결해야 합니다.
    public TextMeshProUGUI bestScoreTextUI;

    // Inspector에서 연결할 컴포넌트들
    [Header("Dependencies")]
    public Upgrader upgrader; // 업적 보상 지급 로직을 가진 Upgrader 스크립트

    // 현재 로그인된 학생 ID
    private string currentStudentId;
    private FirebaseFirestore db;

    // 실시간 점수
    private int currentScore = 0;
    private int bestScore = 0;

    // 싱글톤 Awake 함수 (이전 대화에서 가정하고 생략되었던 부분)
    void Awake()
    {
        // 1. 싱글톤 초기화 로직 (DontDestroyOnLoad 포함)
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // 2. 학번 로드 및 임시 ID 설정 (로그인 오류 방지 로직 복구)
        // LoginManager에서 저장한 "CurrentStudentId" 키를 사용합니다.
        currentStudentId = PlayerPrefs.GetString("CurrentStudentId", null);
        if (string.IsNullOrEmpty(currentStudentId))
        {
            // 학번이 없으면 임시 ID를 설정하여 null 오류를 방지하고 디버깅을 돕습니다.
            currentStudentId = "99990001";
            Debug.LogWarning("[ScoreManager] 로그인된 학번 정보가 없어 임시 ID를 사용합니다.");
        }
    }

    void Start()
    {
        // Firebase DefaultInstance 사용 시 별도 초기화 과정은 생략
        db = FirebaseFirestore.DefaultInstance;

        if (upgrader == null)
        {
            Debug.LogError("[ScoreManager] Upgrader 컴포넌트가 연결되지 않았습니다. 업적 확인 불가.");
        }

        // Firebase와 PlayerPrefs에서 최고 점수를 모두 로드합니다.
        LoadBestScore();

        // 씬 로드 시마다 UI가 존재하면 업데이트를 시도합니다.
        // Lobby 씬으로 돌아왔을 때 최고 점수가 표시되도록 합니다.
        LoadAndDisplayBestScore();
    }

    /// <summary>
    /// PlayerPrefs에서 해당 학번의 최고 점수를 불러와 UI를 업데이트합니다.
    /// 이 함수는 ScoreManager UI 통합을 위해 추가되었습니다.
    /// </summary>
    public void LoadAndDisplayBestScore()
    {
        // 1. UI 컴포넌트가 연결되어 있는지 확인
        if (bestScoreTextUI == null)
        {
            //Debug.LogWarning("[ScoreManager] UI Text 컴포넌트(bestScoreTextUI)가 연결되지 않아 점수 표시를 건너뜁니다.");
            return;
        }

        // 2. PlayerPrefs에서 최고 점수를 불러옵니다. (빠른 로딩)
        string key = GetBestScoreKey(currentStudentId);
        // bestScore 변수 대신 PlayerPrefs에서 바로 가져와 표시
        int localBestScore = PlayerPrefs.GetInt(key, 0);

        // 3. UI 갱신
        bestScoreTextUI.text = $"최고 점수: {localBestScore}";
        Debug.Log($"[ScoreManager] ID {currentStudentId}의 로컬 최고 점수 로드 완료 및 UI 업데이트: {localBestScore}");
    }

    /// <summary>
    /// Firebase에서 해당 학생의 최고 점수 기록을 가져오고, 로컬 bestScore 변수를 업데이트합니다.
    /// </summary>
    private void LoadBestScore()
    {
        if (string.IsNullOrEmpty(currentStudentId)) return; // 학번 없으면 로드 시도 안함

        // 컬렉션 이름은 'rankings'를 사용하고, Document ID는 학번을 사용합니다.
        DocumentReference docRef = db.Collection(RANKING_COLLECTION).Document(currentStudentId);

        docRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("최고 점수 로드 실패: " + task.Exception);
                return;
            }

            DocumentSnapshot snapshot = task.Result;
            if (snapshot.Exists)
            {
                if (snapshot.TryGetValue("best_score", out object scoreObj))
                {
                    int firebaseScore = Convert.ToInt32(scoreObj);

                    // Firebase 점수를 로컬 bestScore 변수에 저장
                    bestScore = firebaseScore;

                    Debug.Log($"[ScoreManager] Firebase 최고 점수 로드 성공: {bestScore}");

                    // PlayerPrefs에 저장된 로컬 점수와 Firebase 점수를 비교하여 더 높은 점수를 사용
                    string key = GetBestScoreKey(currentStudentId);
                    int localScore = PlayerPrefs.GetInt(key, 0);

                    if (firebaseScore > localScore)
                    {
                        // Firebase 점수가 로컬 점수보다 높으면 로컬 점수 갱신
                        PlayerPrefs.SetInt(key, firebaseScore);
                        PlayerPrefs.Save();
                        // UI도 갱신합니다.
                        LoadAndDisplayBestScore();
                        Debug.Log("[ScoreManager] 로컬 점수가 Firebase 점수보다 낮아 갱신했습니다.");
                    }
                    else if (localScore > firebaseScore)
                    {
                        // 만약 로컬 점수가 더 높다면 (Firestore 갱신 실패 후 로드 시 등) Firebase에 다시 갱신을 시도합니다.
                        UpdateFirebaseScore(localScore);
                        bestScore = localScore; // 로컬 점수가 더 높으니 bestScore 변수도 로컬 값으로 설정
                    }
                }
            }
            else
            {
                Debug.Log("[ScoreManager] 새로운 학생입니다. 초기 점수 0.");
            }

            // Firebase 로드가 완료되면 UI를 업데이트하여 최신 점수를 반영합니다.
            LoadAndDisplayBestScore();
        });
    }

    /// <summary>
    /// 게임 플레이 중 점수를 추가하고, 최고 점수 갱신 및 업적 확인을 수행합니다.
    /// 이 함수는 BirdJump.cs의 게임 오버 시 최종 점수를 전달받아 처리합니다.
    /// </summary>
    public void AddScore(int amount)
    {
        currentScore = amount;
        Debug.Log($"최종 점수: {currentScore}");

        // 현재 점수가 로컬 최고 점수(bestScore)를 갱신했는지 확인
        if (currentScore > bestScore)
        {
            bestScore = currentScore;

            // 1. Firebase에 최고 점수 갱신 요청 (랭킹 기록)
            UpdateFirebaseScore(bestScore);

            // 2. PlayerPrefs에 저장 (UI 로드와 동일한 키 사용)
            string key = GetBestScoreKey(currentStudentId);
            PlayerPrefs.SetInt(key, bestScore);
            PlayerPrefs.Save();

            // 3. UI도 바로 갱신합니다. (Game Over Scene에서 최고 점수 갱신 후 바로 보여주기 위함)
            LoadAndDisplayBestScore();

            Debug.Log($"*** New Best Score! ({bestScore}) 기록 성공. ***");
        }
        else
        {
            Debug.Log($"최고 점수 갱신 실패. 기존 최고: {bestScore}");
        }

        // 4. 점수 업데이트 후 업적 확인 로직 호출 (최고 점수를 기준으로 확인)
        if (upgrader != null)
        {
            // Upgrader 스크립트가 bestScore를 매개변수로 받는 CheckScoreAchievements 함수를 가지고 있다고 가정
            // Upgrader.cs 파일이 없으므로, 이 부분에서 오류가 나지 않도록 Upgrader가 연결되어 있는지 확인합니다.
            upgrader.CheckScoreAchievements(bestScore);
        }
    }

    /// <summary>
    /// Firebase에 최고 점수를 기록합니다. (랭킹 업데이트)
    /// </summary>
    private void UpdateFirebaseScore(int newScore)
    {
        if (string.IsNullOrEmpty(currentStudentId) || currentStudentId == "99990001")
        {
            Debug.LogWarning("임시 ID로는 Firebase에 점수를 기록하지 않습니다.");
            return;
        }

        DocumentReference docRef = db.Collection(RANKING_COLLECTION).Document(currentStudentId);

        Dictionary<string, object> data = new Dictionary<string, object>
        {
            { "best_score", newScore },
            { "student_id", currentStudentId }, // 랭킹 조회 시 필요
            { "last_updated", FieldValue.ServerTimestamp }
        };

        docRef.SetAsync(data, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Firebase 점수 업데이트 실패: " + task.Exception);
            }
            else
            {
                Debug.Log($"[ScoreManager] 최고 점수 Firebase 업데이트 성공: {newScore}");
            }
        });
    }

    /// <summary>
    /// PlayerPrefs에서 사용할 학번별 고유 키를 생성합니다.
    /// </summary>
    private string GetBestScoreKey(string id)
    {
        return $"BestScore_{id}";
    }

    /// <summary>
    /// 현재 게임의 최종 점수를 반환합니다. (GameOver 씬에서 사용)
    /// </summary>
    public int GetCurrentScore()
    {
        return currentScore;
    }
}
