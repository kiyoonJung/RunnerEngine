//using UnityEngine;
//using Firebase.Firestore;
//using TMPro;
//using System.Collections.Generic;
//using System.Linq;
//using Firebase.Extensions;

//public class RankingManager : MonoBehaviour
//{
//    public GameObject rankingPanel; // 랭킹패널
//    public TextMeshProUGUI rankingDisplay; // 랭킹을 표시할 TMP 텍스트 영역

//    private FirebaseFirestore db;
//    private const int RANKING_COUNT = 10;

//    void Awake()
//    {
//        db = FirebaseFirestore.DefaultInstance;

//        // 랭킹 패널을 초기에는 숨김 (Inspector에서 설정되어 있지 않다면 안전하게 숨깁니다.)
//        if (rankingPanel != null)
//        {
//            rankingPanel.SetActive(false);
//        }
//    }

//    public void ToggleRankingDisplay()
//    {
//        if (rankingPanel == null || rankingDisplay == null)
//        {
//            Debug.LogError("RankingManager의 UI 요소 연결을 확인해주세요!");
//            return;
//        }

//        bool isActive = rankingPanel.activeSelf;
//        rankingPanel.SetActive(!isActive); // 현재 상태를 반전 (숨김 <-> 표시)

//        // 패널이 활성화될 때만 랭킹 데이터를 새로 불러옵니다.
//        if (!isActive)
//        {
//            rankingDisplay.text = "랭킹 데이터를 불러오는 중...";

//            LoadRanking();
//        }
//    }
//    // firestore 랭킹불러오기
//    public void LoadRanking()
//    {
//        //디버그
//        Debug.Log("LoadRanking 함수 실행됨.");
//        // 'high_scores' 컬렉션에서 'score' 필드를 기준으로 내림차순 정렬 후 상위 10개만 가져오기
//        Query query = db.Collection("rankings_alphatest").OrderByDescending("best_score").Limit(RANKING_COUNT);

//        query.GetSnapshotAsync().ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                rankingDisplay.text = $"랭킹 로드 실패: {task.Exception.Message}";
//                Debug.LogError($"Firestore 랭킹 로드 실패: {task.Exception}");
//                return;
//            }
//            Debug.Log("데이터 로드 성공. 이제 UI를 업데이트합니다.");

//            QuerySnapshot snapshot = task.Result;
//            Debug.Log($"불러온 rankings 문서 개수: {snapshot.Documents.Count()}개");
//            // 1. 순위표 헤더 설정 (순위 / 유저 / 점수)
//            string rankingText = "---최고 랭킹 (Top 10)---\n";
//            rankingText += "순위 | 유저 이름 | 점수\n";
//            rankingText += "----------------------\n"; // 가로 구분선

//            int rank = 1;

//            if (snapshot.Documents.Count() == 0)
//            {
//                rankingText += "아직 기록된 점수가 없습니다.";
//            }
//            else
//            {
//                // 2. 데이터 순회 및 포맷 적용
//                foreach (DocumentSnapshot documentSnapshot in snapshot.Documents)
//                {
//                    // 문서에서 'student_id'과 'score' 필드 값을 가져옴
//                    string username = documentSnapshot.GetValue<string>("nickname");
//                    long score = documentSnapshot.GetValue<long>("best_score");

//                    // TMP의 고정폭 폰트(Mono Font)를 사용하거나, 텍스트 정렬을 잘 활용하여 포맷합니다.
//                    // 여기서는 간단한 공백 정렬을 사용합니다.
//                    rankingText += $"{rank,-3} | {username,-10} | {score,5:N0}\n"; // {score,5:N0}는 콤마(,)와 오른쪽 정렬을 위해 사용
//                    rank++;
//                }
//            }
//            Debug.Log($"업데이트될 최종 랭킹 텍스트:\n---\n{rankingText}\n---");
//            //랭크표시
//            rankingDisplay.text = rankingText;
//        });
//    }
//}

using UnityEngine;
using Firebase.Firestore;
using TMPro;
using System.Collections.Generic;
using System.Threading.Tasks; // Task 사용을 위해 추가
using System.Linq; // List 사용을 위해 추가
using Firebase.Extensions; // ContinueWithOnMainThread 사용을 위해 추가
using UnityEngine.UI; 

public class RankingManager : MonoBehaviour
{
    // --- UI 참조 ---
    [Header("UI Panels & Toggles")]
    public GameObject rankingPanel;             // 랭킹패널 전체
    public Transform rankingListParent;          // 랭킹 목록 프리팹들이 생성될 부모 Transform
    public RankingEntryUI myRankingEntryUI;     // 하단에 고정 표시될 내 순위 UI


    [Header("Stage Specific UI Elements")]
    public GameObject stage1Display;
    public GameObject number1Display;
    public GameObject stage2Display;
    public GameObject number2Display;
    public TextMeshProUGUI stageNameText;


    [Header("Prefabs & Assets")]
    public RankingEntryUI rankingEntryPrefab;
    public Sprite[] gradeSprites;               // 등급 이미지 배열 
    public Sprite[] profileSprites;             // 이건 프로필 이미지 배열

    [Header("Stage Tabs")]
    public Button stage1Button;                 // Stage 1 탭 버튼
    public Button stage2Button;                 // Stage 2 탭 버튼
    public TopMessageManager topMessageManager;
    private List<RankingEntryUI> activeRankingEntries = new List<RankingEntryUI>();

    // --- 데이터 및 상태 ---
    private FirebaseFirestore db;
    private const int RANKING_COUNT = 50; // 최대 표시할 랭킹 수
    private const string USERS_COLLECTION = "alphatestusers";
    // 현재 스테이지에 따라 변경될 점수 필드 이름
    private string currentScoreFieldName = "best_score"; //or best_score_stage2

    private const string DEFAULT_PROFILE_NAME = "기본프로필";
    private string currentUserId = "PLAYER_USER_ID_PLACEHOLDER";

    void Awake()
    {
        currentUserId = PlayerPrefs.GetString("CurrentID", "GUEST_USER");
        if (currentUserId == "GUEST_USER")
        {
            Debug.LogWarning("[RankingManager] PlayerPrefs에 'CurrentID'가 없어 임시 게스트 ID를 사용합니다.");
        }

        db = FirebaseFirestore.DefaultInstance;
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(false);
        }

        // 탭 버튼 리스너 연결
        if (stage1Button != null) stage1Button.onClick.AddListener(() => ChangeStage(1));
        if (stage2Button != null) stage2Button.onClick.AddListener(() => ChangeStage(2));
        ChangeStage(1);
    }

    /// <summary>
    /// 스테이지를 변경하고 해당 랭킹을 불러옵니다.
    /// </summary>
    public void ChangeStage(int stageId)
    {
        bool isStage1 = (stageId == 1);
        string stageName = "";

        if (stageId == 1)
        {
            currentScoreFieldName = "best_score";
            stageName = "얕은 산호 숲";
        }
        else if (stageId == 2)
        {
            currentScoreFieldName = "best_score_stage2";
            stageName = "고대 유적지";
        }
        
        if (stage1Display != null)
        {
            stage1Display.SetActive(isStage1);
        }
        if (number1Display != null)
        {
            number1Display.SetActive(isStage1);
        }

        if (stage2Display != null)
        {
            stage2Display.SetActive(!isStage1);
        }
        if (number2Display != null)
        {
            number2Display.SetActive(!isStage1);
        }
        if (stageNameText != null)
        {
            stageNameText.text = stageName;
        }

        LoadRanking();
    }

    public void ToggleRankingDisplay()
    {
        if (rankingPanel == null)
        {
            Debug.LogError("RankingManager의 UI 요소 연결을 확인해주세요!");
            return;
        }

        bool isActive = rankingPanel.activeSelf;
        rankingPanel.SetActive(!isActive);

        if (!isActive)
        {
            ChangeStage(1); // 패널이 활성화될 때 기본적으로 Stage 1 랭킹을 로드
        }
    }

    // 랭킹 등수를 기준으로 등급 스프라이트를 결정합니다. 
    private Sprite GetGradeSpriteByRank(int rank)
    {
        // gradeSprites 배열의 인덱스 순서: 0: Bronze, 1: Silver, 2: Gold, 3: Platinum, 4: Diamond, 5: Master
        if (gradeSprites == null || gradeSprites.Length < 6)
        {
            return null;
        }

        int tierIndex = 0; // Bronze (51등 이하 기본값)

        if (rank == 1)
        {
            tierIndex = 5; // Master
        }
        else if (rank <= 3)
        {
            tierIndex = 4; // Diamond
        }
        else if (rank <= 10)
        {
            tierIndex = 3; // Platinum
        }
        else if (rank <= 20)
        {
            tierIndex = 2; // Gold
        }
        else if (rank <= 50)
        {
            tierIndex = 1; // Silver
        }

        return gradeSprites[tierIndex];
    }
    private Sprite GetProfileSpriteByName(string profileName)
    {
        if (profileSprites == null || profileSprites.Length == 0)
        {
            return null;
        }

        // profileSprites 배열에서 이름이 일치하는 스프라이트를 찾습니다.
        foreach (Sprite sprite in profileSprites)
        {
            if (sprite != null && sprite.name == profileName)
            {
                return sprite;
            }
        }

        // 일치하는 이미지가 없을 경우, 배열의 첫 번째 이미지를 기본값으로 반환합니다.
        return profileSprites[0];
    }

    // firestore 랭킹 불러오기
    public async void LoadRanking()
    {
        // 랭킹 목록 비우기
        if (rankingListParent != null)
        {
            foreach (Transform child in rankingListParent)
            {
                Destroy(child.gameObject);
            }
        }
        // 내 순위 UI 초기화
        if (myRankingEntryUI != null)
        {
            myRankingEntryUI.Initialize(0, "로딩 중...", 0, 0, "Loading...", null, null, true);
        }

        // 1. 상위 랭킹 로드 (최대 RANKING_COUNT만큼)
        Query topQuery = db.Collection(USERS_COLLECTION)
            .OrderByDescending(currentScoreFieldName)
            .Limit(RANKING_COUNT);

        DocumentSnapshot[] topDocuments;
        try
        {
            QuerySnapshot snapshot = await topQuery.GetSnapshotAsync();
            topDocuments = snapshot.Documents.ToArray();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Firestore 상위 랭킹 로드 실패: {e}");
            return;
        }

        int rank = 1;
        bool isMyRankInTop = false;

        bool isUserTopRanker = false;
        if (topDocuments.Length > 0)
        {
            string topUserId = topDocuments[0].Id;
            isUserTopRanker = (topUserId == currentUserId);
        }

        if (topMessageManager != null)
        {
            // currentScoreFieldName을 기반으로 현재 스테이지 ID (1 또는 2)를 결정
            int currentStageIdNum = currentScoreFieldName.Contains("stage2") ? 2 : 1;

            // TopMessageManager의 UI 및 데이터 로드를 실행
            topMessageManager.UpdateTopRankInfo(currentStageIdNum, isUserTopRanker);
        }

        // 랭킹 항목 동적 생성 및 UI 업데이트
        foreach (DocumentSnapshot documentSnapshot in topDocuments)
        {
            // GetValue<T>를 사용하여 안전하게 데이터 파싱 (오류 발생 FieldValue.Integer 해결)
            string userId = documentSnapshot.Id;
            string nickname = documentSnapshot.GetValue<string>("nickname") ?? "Unknown";
            long score = documentSnapshot.GetValue<long>(currentScoreFieldName);
            long level = documentSnapshot.GetValue<long?>("level") ?? 1;
            string title = documentSnapshot.GetValue<string>("title") ?? "신입거북이";
            string profileName = documentSnapshot.GetValue<string>("currentProfileName");
            if (string.IsNullOrEmpty(profileName))
            {
                profileName = DEFAULT_PROFILE_NAME;
            }
            Sprite profileSprite = GetProfileSpriteByName(profileName);

            if (rankingEntryPrefab != null && rankingListParent != null)
            {
                RankingEntryUI entry = Instantiate(rankingEntryPrefab, rankingListParent);

                Sprite gradeSprite = GetGradeSpriteByRank(rank);
                bool isPlayer = (userId == currentUserId);

                // 업데이트된 Initialize 함수 호출
                entry.Initialize(rank, nickname, score, (int)level, title, gradeSprite, profileSprite, isPlayer);

                if (isPlayer)
                {
                    isMyRankInTop = true;
                    // 내 순위 UI에도 동일한 데이터 반영 (하이라이트 처리 포함)
                    myRankingEntryUI.Initialize(rank, nickname, score, (int)level, title, gradeSprite, profileSprite, true);
                }
            }

            rank++;
        }

        // 2. 내 순위가 Top 50 안에 없는 경우 별도 로드
        if (!isMyRankInTop)
        {
            LoadMyRanking();
        }
    }
 
    // 내 랭킹
    private async void LoadMyRanking()
    {
        // 1. 내 점수 로드
        DocumentReference myDocRef = db.Collection(USERS_COLLECTION).Document(currentUserId);
        DocumentSnapshot mySnapshot;
        try
        {
            mySnapshot = await myDocRef.GetSnapshotAsync();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"내 문서 로드 실패: {e}");
            return;
        }

        if (!mySnapshot.Exists)
        {
            // 내 기록이 없는 경우
            myRankingEntryUI?.Initialize(0, "기록 없음", 0, 0, "초보자", null, null, true);
            return;
        }

        string nickname = mySnapshot.GetValue<string>("nickname") ?? "Unknown"; //여기
        long myScore = mySnapshot.GetValue<long>(currentScoreFieldName);
        long myLevel = mySnapshot.GetValue<long?>("level") ?? 1;
        string myTitle = mySnapshot.GetValue<string>("title") ?? "초보자";
        string myProfileName = mySnapshot.GetValue<string>("currentProfileName");
        if (string.IsNullOrEmpty(myProfileName))
        {
            myProfileName = DEFAULT_PROFILE_NAME;
        }
        Sprite myProfileSprite = GetProfileSpriteByName(myProfileName);

        // 2. 내 점수보다 높은 점수를 가진 문서 개수를 세서 순위 계산
        Query higherScoreQuery = db.Collection(USERS_COLLECTION)
            .WhereGreaterThan(currentScoreFieldName, myScore);

        QuerySnapshot higherSnapshot;
        try
        {
            // 순위 계산을 위해 모든 상위 항목을 가져옵니다.
            higherSnapshot = await higherScoreQuery.GetSnapshotAsync();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"순위 계산을 위한 상위 문서 로드 실패: {e}");
            Sprite fallbackSprite = GetGradeSpriteByRank(int.MaxValue);
            myRankingEntryUI?.Initialize(0, nickname, myScore, (int)myLevel, myTitle, fallbackSprite, null, true);
            return;
        }

        // 나보다 점수가 높은 사람 수 + 1 = 나의 순위
        int myRank = higherSnapshot.Count + 1;

        // 순위에 따른 등급 스프라이트 결정
        Sprite myGradeSprite = GetGradeSpriteByRank(myRank);

        // 내 순위 UI 업데이트
        myRankingEntryUI?.Initialize(myRank, nickname, myScore, (int)myLevel, myTitle, myGradeSprite, myProfileSprite, true);
    }
}