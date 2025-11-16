//using UnityEngine;
//using TMPro;
//using Firebase.Firestore;
//using Firebase.Extensions;
//using System.Collections.Generic;
//using System; // Convert.ToInt32를 위해 추가

//public class ScoreManager : MonoBehaviour
//{
//    public static ScoreManager Instance;

//    // Firestore 경로
//    private const string USER_COLLECTION = "alphatestusers";
//    private const string RANKING_COLLECTION = "rankings_alphatest";

//    public TextMeshProUGUI bestScoreTextUI;
//    public Upgrader upgrader; // 업적 보상 지급 로직을 가진 Upgrader 스크립트

//    // 현재 로그인된 학생 ID
//    private string currentUserID;
//    private string currentUserNickname;
//    private FirebaseFirestore db;

//    // 실시간 점수
//    private int currentScore = 0;
//    private int bestScore = 0;

//    // 싱글톤 Awake 함수 (이전 대화에서 가정하고 생략되었던 부분)
//    void Awake()
//    {
//        // 1. 싱글톤 초기화 로직 (DontDestroyOnLoad 포함)
//        if (Instance == null)
//        {
//            Instance = this;
//            DontDestroyOnLoad(gameObject);
//        }
//        else
//        {
//            Destroy(gameObject);
//        }

//        currentUserID = PlayerPrefs.GetString("CurrentID", null);
//        currentUserNickname = PlayerPrefs.GetString("CurrentNickname", null);

//        if (string.IsNullOrEmpty(currentUserID))
//        {
//            // 학번이 없으면 임시 ID를 설정하여 null 오류를 방지하고 디버깅을 돕습니다.
//            currentUserID = "99990001";
//            currentUserNickname = "임시닉네임";
//            Debug.LogWarning("[ScoreManager] 로그인된 정보가 없어 임시 ID를 사용합니다.");
//        }
//    }

//    void Start()
//    {
//        // Firebase DefaultInstance 사용 시 별도 초기화 과정은 생략
//        if (FirebaseManager.Instance != null)
//        {
//            db = FirebaseManager.Instance.db;
//        }
//        else
//        {
//            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다. 점수 로드 실패.");
//            return;
//        }

//        if (upgrader == null)
//        {
//            Debug.LogError("[ScoreManager] Upgrader 컴포넌트가 연결되지 않았습니다. 업적 확인 불가.");
//        }

//        // Firebase와 PlayerPrefs에서 최고 점수를 모두 로드합니다.
//        LoadBestScore();

//        // 씬 로드 시마다 UI가 존재하면 업데이트를 시도합니다.
//        // Lobby 씬으로 돌아왔을 때 최고 점수가 표시되도록 합니다.
//        LoadAndDisplayBestScore();
//    }

//    public void LoadAndDisplayBestScore()
//    {
//        // 1. UI 컴포넌트가 연결되어 있는지 확인
//        if (bestScoreTextUI == null)
//        {
//            //Debug.LogWarning("[ScoreManager] UI Text 컴포넌트(bestScoreTextUI)가 연결되지 않아 점수 표시를 건너뜁니다.");
//            return;
//        }

//        // 2. PlayerPrefs에서 최고 점수를 불러옵니다. (빠른 로딩)
//        string key = GetBestScoreKey(currentUserID);
//        // bestScore 변수 대신 PlayerPrefs에서 바로 가져와 표시
//        int localBestScore = PlayerPrefs.GetInt(key, 0);

//        // 3. UI 갱신
//        bestScoreTextUI.text = $"최고 점수: {localBestScore}";
//        Debug.Log($"[ScoreManager] ID {currentUserID}의 로컬 최고 점수 로드 완료 및 UI 업데이트: {localBestScore}");
//    }

//    // Firebase에서 해당 학생의 최고 점수 기록을 가져오고, 로컬 bestScore 변수를 업데이트합니다.
//    private void LoadBestScore()
//    {
//        if (string.IsNullOrEmpty(currentUserID) || currentUserID == "99990001")
//        {
//            Debug.Log("[ScoreManager] 임시 ID이므로 Firebase에서 점수를 로드하지 않습니다.");
//            LoadAndDisplayBestScore();
//            return;
//        }

//        DocumentReference docRef = db.Collection(USER_COLLECTION).Document(currentUserID);

//        docRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                Debug.LogError("최고 점수 로드 실패: " + task.Exception);
//                return;
//            }

//            DocumentSnapshot snapshot = task.Result;
//            if (snapshot.Exists)
//            {
//                if (snapshot.TryGetValue("best_score", out object scoreObj))
//                {
//                    int firebaseScore = Convert.ToInt32(scoreObj);

//                    // Firebase 점수를 로컬 bestScore 변수에 저장
//                    bestScore = firebaseScore;

//                    Debug.Log($"[ScoreManager] Firebase 최고 점수 로드 성공: {bestScore}");

//                    // PlayerPrefs에 저장된 로컬 점수와 Firebase 점수를 비교하여 더 높은 점수를 사용
//                    string key = GetBestScoreKey(currentUserID);
//                    int localScore = PlayerPrefs.GetInt(key, 0);

//                    if (firebaseScore > localScore)
//                    {
//                        // Firebase 점수가 로컬 점수보다 높으면 로컬 점수 갱신
//                        PlayerPrefs.SetInt(key, firebaseScore);
//                        PlayerPrefs.Save();
//                        // UI도 갱신합니다.
//                        LoadAndDisplayBestScore();
//                        Debug.Log("[ScoreManager] 로컬 점수가 Firebase 점수보다 낮아 갱신했습니다.");
//                    }
//                    else if (localScore > firebaseScore)
//                    {
//                        // 만약 로컬 점수가 더 높다면 (Firestore 갱신 실패 후 로드 시 등) Firebase에 다시 갱신을 시도합니다.
//                        UpdateFirebaseScore(localScore);
//                        bestScore = localScore; // 로컬 점수가 더 높으니 bestScore 변수도 로컬 값으로 설정
//                    }
//                }
//            }
//            else
//            {
//                Debug.Log("[ScoreManager] 새로운 학생입니다. 초기 점수 0.");
//            }

//            // Firebase 로드가 완료되면 UI를 업데이트하여 최신 점수를 반영합니다.
//            LoadAndDisplayBestScore();
//        });
//    }

//    // 게임 플레이 중 점수를 추가하고, 최고 점수 갱신 및 업적 확인을 수행합니다.
//    // 이 함수는 BirdJump.cs의 게임 오버 시 최종 점수를 전달받아 처리합니다.
//    public void AddScore(int amount)
//    {
//        currentScore = amount;
//        Debug.Log($"최종 점수: {currentScore}");

//        // 현재 점수가 로컬 최고 점수(bestScore)를 갱신했는지 확인
//        if (currentScore > bestScore)
//        {
//            bestScore = currentScore;

//            // 1. Firebase에 최고 점수 갱신 요청 (랭킹 기록)
//            UpdateFirebaseScore(bestScore);

//            // 2. PlayerPrefs에 저장 (UI 로드와 동일한 키 사용)
//            string key = GetBestScoreKey(currentUserID);
//            PlayerPrefs.SetInt(key, bestScore);
//            PlayerPrefs.Save();

//            // 3. UI도 바로 갱신합니다. (Game Over Scene에서 최고 점수 갱신 후 바로 보여주기 위함)
//            LoadAndDisplayBestScore();

//            Debug.Log($"*** New Best Score! ({bestScore}) 기록 성공. ***");
//        }
//        else
//        {
//            Debug.Log($"최고 점수 갱신 실패. 기존 최고: {bestScore}");
//        }

//        // 4. 점수 업데이트 후 업적 확인 로직 호출 (최고 점수를 기준으로 확인)
//        if (upgrader != null)
//        {
//            // Upgrader 스크립트가 bestScore를 매개변수로 받는 CheckScoreAchievements 함수를 가지고 있다고 가정
//            // Upgrader.cs 파일이 없으므로, 이 부분에서 오류가 나지 않도록 Upgrader가 연결되어 있는지 확인합니다.
//            upgrader.CheckScoreAchievements(bestScore);
//        }
//    }

//    // Firebase에 최고 점수를 기록합니다. (랭킹 업데이트)
//    private void UpdateFirebaseScore(int newScore)
//    {
//        if (string.IsNullOrEmpty(currentUserID) || currentUserID == "99990001")
//        {
//            Debug.LogWarning("임시 ID로는 Firebase에 점수를 기록하지 않습니다.");
//            return;
//        }

//        DocumentReference userDocRef = db.Collection(USER_COLLECTION).Document(currentUserID);
//        Dictionary<string, object> userData = new Dictionary<string, object>
//        {
//            { "best_score", newScore },
//            { "last_score_update", FieldValue.ServerTimestamp }
//        };

//        userDocRef.SetAsync(userData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                Debug.LogError($"메인 사용자 문서 점수 업데이트 실패: {task.Exception}");
//            }
//            else
//            {
//                Debug.Log($"[ScoreManager] 메인 사용자 문서({USER_COLLECTION}) 점수 업데이트 성공: {newScore}");
//            }
//        });
//        string currentNickname = PlayerPrefs.GetString("CurrentNickname", "알수없음");
//        DocumentReference rankingDocRef = db.Collection(RANKING_COLLECTION).Document(currentUserID);

//        Dictionary<string, object> rankingData = new Dictionary<string, object>
//        {
//            { "id", currentUserID },
//            { "nickname", currentNickname }, // 랭킹 조회 시 필요
//            { "best_score", newScore },
//            { "last_updated", FieldValue.ServerTimestamp }
//        };

//        // 랭킹 컬렉션에 ID를 문서 ID로 사용하여 기록 (필드 병합)
//        rankingDocRef.SetAsync(rankingData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                Debug.LogError($"Firebase 랭킹 점수 업데이트 실패: " + task.Exception);
//            }
//            else
//            {
//                Debug.Log($"[ScoreManager] 랭킹 컬렉션({RANKING_COLLECTION}) 점수 업데이트 성공: {newScore}");
//            }
//        });
//    }


//    // PlayerPrefs에서 사용할 학번별 고유 키를 생성합니다.

//    private string GetBestScoreKey(string id)
//    {
//        return $"BestScore_{id}";
//    }

//    // 현재 게임의 최종 점수를 반환합니다. (GameOver 씬에서 사용)
//    public int GetCurrentScore()
//    {
//        return currentScore;
//    }
//}
using UnityEngine;
using TMPro;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
using System;
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;
    // Firestore 경로
    private const string USER_COLLECTION = "alphatestusers";
    private const string RANKING_COLLECTION = "rankings_alphatest";
    public TextMeshProUGUI bestScoreTextUI;
    public Upgrader upgrader; // 업적 보상 지급 로직을 가진 Upgrader 스크립트
    // 현재 로그인된 학생 ID
    private string currentUserID;
    private string currentUserNickname;
    private FirebaseFirestore db;
    // 실시간 점수
    private int currentScore = 0;
    private int bestScore = 0;

    private const string SCORE_MODE_KEY = "CurrentScoreMode";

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
        currentUserID = PlayerPrefs.GetString("CurrentID", null);
        currentUserNickname = PlayerPrefs.GetString("CurrentNickname", null);

        if (string.IsNullOrEmpty(currentUserID))
        {
            // 학번이 없으면 임시 ID를 설정하여 null 오류를 방지하고 디버깅을 돕습니다.
            currentUserID = "99990001";
            currentUserNickname = "임시닉네임";
            Debug.LogWarning("[ScoreManager] 로그인된 정보가 없어 임시 ID를 사용합니다.");
        }
    }
    void Start()
    {
        if (FirebaseManager.Instance != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다. 점수 로드 실패.");
            return;
        }
        if (upgrader == null)
        {
            Debug.LogError("[ScoreManager] Upgrader 컴포넌트가 연결되지 않았습니다. 업적 확인 불가.");
        }
        LoadBestScore();
        LoadAndDisplayBestScore();
    }
    private string GetBestScoreFieldName()
    {
        string mode = PlayerPrefs.GetString(SCORE_MODE_KEY, "stage 1");

        if (mode == "stage2")
        {
            return "best_score_stage2";
        }
        // 'easy' 또는 다른 모든 난이도는 기본 필드를 사용
        return "best_score";
    }
    public void LoadAndDisplayBestScore()
    {
        // 1. UI 컴포넌트가 연결되어 있는지 확인
        if (bestScoreTextUI == null)
        {
            //Debug.LogWarning("[ScoreManager] UI Text 컴포넌트(bestScoreTextUI)가 연결되지 않아 점수 표시를 건너뜁니다.");
            return;
        }
        // 2. PlayerPrefs에서 최고 점수를 불러옵니다. (빠른 로딩)
        string key = GetBestScoreKey(currentUserID);
        // bestScore 변수 대신 PlayerPrefs에서 바로 가져와 표시
        int localBestScore = PlayerPrefs.GetInt(key, 0);
        // 3. UI 갱신
        bestScoreTextUI.text = $"최고 점수: {localBestScore}";
        Debug.Log($"[ScoreManager] ID {currentUserID}의 로컬 최고 점수 로드 완료 및 UI 업데이트: {localBestScore}");

    }

    // Firebase에서 해당 학생의 최고 점수 기록을 가져오고, 로컬 bestScore 변수를 업데이트합니다.
    private void LoadBestScore()
    {
        if (string.IsNullOrEmpty(currentUserID) || currentUserID == "99990001")
        {
            Debug.Log("[ScoreManager] 임시 ID이므로 Firebase에서 점수를 로드하지 않습니다.");
            LoadAndDisplayBestScore();
            return;
        }
        string scoreField = GetBestScoreFieldName();
        DocumentReference docRef = db.Collection(USER_COLLECTION).Document(currentUserID);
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
                if (snapshot.TryGetValue(scoreField, out object scoreObj))
                {
                    int firebaseScore = Convert.ToInt32(scoreObj);
                    // Firebase 점수를 로컬 bestScore 변수에 저장
                    bestScore = firebaseScore;
                    Debug.Log($"[ScoreManager] Firebase 최고 점수 로드 성공: {bestScore}");
                    // PlayerPrefs에 저장된 로컬 점수와 Firebase 점수를 비교하여 더 높은 점수를 사용
                    string key = GetBestScoreKey(currentUserID);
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

    // 이 함수는 BirdJump.cs의 게임 오버 시 최종 점수를 전달받아 처리합니다.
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
            string key = GetBestScoreKey(currentUserID);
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

    // Firebase에 최고 점수를 기록합니다. (랭킹 업데이트)
    private void UpdateFirebaseScore(int newScore)
    {
        if (string.IsNullOrEmpty(currentUserID) || currentUserID == "99990001")
        {
            Debug.LogWarning("임시 ID로는 Firebase에 점수를 기록하지 않습니다.");
            return;
        }
        string scoreField = GetBestScoreFieldName();

        DocumentReference userDocRef = db.Collection(USER_COLLECTION).Document(currentUserID);
        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { scoreField, newScore },
            { "last_score_update", FieldValue.ServerTimestamp }
        };

        userDocRef.SetAsync(userData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"메인 사용자 문서 점수 업데이트 실패: {task.Exception}");
            }
            else
            {
                Debug.Log($"[ScoreManager] 메인 사용자 문서({USER_COLLECTION}) 점수 업데이트 성공: {newScore}");
            }
        });

        string currentNickname = PlayerPrefs.GetString("CurrentNickname", "알수없음");
        DocumentReference rankingDocRef = db.Collection(RANKING_COLLECTION).Document(currentUserID);
        Dictionary<string, object> rankingData = new Dictionary<string, object>
        {
            { "id", currentUserID },
            { "nickname", currentNickname }, // 랭킹 조회 시 필요
            { "best_score", newScore },
            { "last_updated", FieldValue.ServerTimestamp }

        };

        // 랭킹 컬렉션에 ID를 문서 ID로 사용하여 기록 (필드 병합)
        rankingDocRef.SetAsync(rankingData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"Firebase 랭킹 점수 업데이트 실패: " + task.Exception);
            }
            else
            {
                Debug.Log($"[ScoreManager] 랭킹 컬렉션({RANKING_COLLECTION}) 점수 업데이트 성공: {newScore}");
            }
        });
    }

    // PlayerPrefs에서 사용할 학번별 고유 키를 생성합니다.
    private string GetBestScoreKey(string id)
    {
        return $"BestScore_{id}";
    }

    // 현재 게임의 최종 점수를 반환합니다. (GameOver 씬에서 사용)
    public int GetCurrentScore()
    {
        return currentScore;
    }
}