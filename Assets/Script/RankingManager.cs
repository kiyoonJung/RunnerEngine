using UnityEngine;
using Firebase.Firestore;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using Firebase.Extensions;

public class RankingManager : MonoBehaviour
{
    public GameObject rankingPanel; // 랭킹패널
    public TextMeshProUGUI rankingDisplay; // 랭킹을 표시할 TMP 텍스트 영역

    private FirebaseFirestore db;
    private const int RANKING_COUNT = 10;

    void Awake()
    {
        db = FirebaseFirestore.DefaultInstance;

        // 랭킹 패널을 초기에는 숨김 (Inspector에서 설정되어 있지 않다면 안전하게 숨깁니다.)
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(false);
        }
    }

    public void ToggleRankingDisplay()
    {
        if (rankingPanel == null || rankingDisplay == null)
        {
            Debug.LogError("RankingManager의 UI 요소 연결을 확인해주세요!");
            return;
        }

        bool isActive = rankingPanel.activeSelf;
        rankingPanel.SetActive(!isActive); // 현재 상태를 반전 (숨김 <-> 표시)

        // 패널이 활성화될 때만 랭킹 데이터를 새로 불러옵니다.
        if (!isActive)
        {
            rankingDisplay.text = "랭킹 데이터를 불러오는 중...";

            LoadRanking();
        }
    }
    // firestore 랭킹불러오기
    public void LoadRanking()
    {
        //디버그
        Debug.Log("LoadRanking 함수 실행됨.");
        // 'high_scores' 컬렉션에서 'score' 필드를 기준으로 내림차순 정렬 후 상위 10개만 가져오기
        Query query = db.Collection("rankings_alphatest").OrderByDescending("best_score").Limit(RANKING_COUNT);

        query.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                rankingDisplay.text = $"랭킹 로드 실패: {task.Exception.Message}";
                Debug.LogError($"Firestore 랭킹 로드 실패: {task.Exception}");
                return;
            }
            Debug.Log("데이터 로드 성공. 이제 UI를 업데이트합니다.");

            QuerySnapshot snapshot = task.Result;
            Debug.Log($"불러온 rankings 문서 개수: {snapshot.Documents.Count()}개");
            // 1. 순위표 헤더 설정 (순위 / 유저 / 점수)
            string rankingText = "---최고 랭킹 (Top 10)---\n";
            rankingText += "순위 | 유저 이름 | 점수\n";
            rankingText += "----------------------\n"; // 가로 구분선

            int rank = 1;

            if (snapshot.Documents.Count() == 0)
            {
                rankingText += "아직 기록된 점수가 없습니다.";
            }
            else
            {
                // 2. 데이터 순회 및 포맷 적용
                foreach (DocumentSnapshot documentSnapshot in snapshot.Documents)
                {
                    // 문서에서 'student_id'과 'score' 필드 값을 가져옴
                    string username = documentSnapshot.GetValue<string>("nickname");
                    long score = documentSnapshot.GetValue<long>("best_score");

                    // TMP의 고정폭 폰트(Mono Font)를 사용하거나, 텍스트 정렬을 잘 활용하여 포맷합니다.
                    // 여기서는 간단한 공백 정렬을 사용합니다.
                    rankingText += $"{rank,-3} | {username,-10} | {score,5:N0}\n"; // {score,5:N0}는 콤마(,)와 오른쪽 정렬을 위해 사용
                    rank++;
                }
            }
            Debug.Log($"업데이트될 최종 랭킹 텍스트:\n---\n{rankingText}\n---");
            //랭크표시
            rankingDisplay.text = rankingText;
        });
    }
}

//using UnityEngine;
//using Firebase.Firestore;
//using TMPro;
//using System.Collections.Generic;
//using System.Linq;
//using Firebase.Extensions;
//using UnityEngine.UI; // Image, Sprite 사용을 위해 추가

//public class RankingManager : MonoBehaviour
//{
//    // --- UI 참조 ---
//    [Header("UI Panels & Toggles")]
//    public GameObject rankingPanel;             // 랭킹패널 전체
//    public Transform rankingListParent;          // 랭킹 목록 프리팹들이 생성될 부모 Transform
//    public RankingEntryUI myRankingEntryUI;     // 하단에 고정 표시될 내 순위 UI

//    [Header("Prefabs & Assets")]
//    public RankingEntryUI rankingEntryPrefab;    // 동적으로 생성될 랭킹 항목 프리팹 (RankingEntryUI 컴포넌트 포함)
//    // 인스펙터에 연결된 순서: 0: Bronze, 1: Silver, 2: Gold, 3: Platinum, 4: Diamond, 5: Master
//    public Sprite[] gradeSprites;               // 등급 이미지 스프라이트 배열 

//    [Header("Stage Tabs")]
//    public Button stage1Button;                 // Stage 1 탭 버튼
//    public Button stage2Button;                 // Stage 2 탭 버튼

//    // --- 데이터 및 상태 ---
//    private FirebaseFirestore db;
//    private const int RANKING_COUNT = 50; // 최대 표시할 랭킹 수
//    private string currentStageCollection = "rankings_alphatest_stage1"; // 기본값 설정
//    private string currentUserId = "PLAYER_USER_ID_PLACEHOLDER"; // 실제 사용자 ID로 대체 필요

//    void Awake()
//    {
//        // Firebase Auth가 완료된 후 User ID를 설정해야 합니다. (여기서는 임시값)
//        // currentUserId = FirebaseAuth.DefaultInstance.CurrentUser.UserId; 

//        db = FirebaseFirestore.DefaultInstance;

//        if (rankingPanel != null)
//        {
//            rankingPanel.SetActive(false);
//        }

//        // 탭 버튼 리스너 연결
//        stage1Button.onClick.AddListener(() => ChangeStage(1));
//        stage2Button.onClick.AddListener(() => ChangeStage(2));
//    }

//    /// <summary>
//    /// 스테이지를 변경하고 해당 랭킹을 불러옵니다.
//    /// </summary>
//    public void ChangeStage(int stageId)
//    {
//        // 탭 활성화/비활성화 시각적 처리 (버튼 이미지 변경 등)는 추가 구현이 필요합니다.

//        if (stageId == 1)
//        {
//            currentStageCollection = "rankings_alphatest_stage1";
//            Debug.Log("Stage 1 랭킹 로드 준비.");
//        }
//        else if (stageId == 2)
//        {
//            currentStageCollection = "rankings_alphatest_stage2";
//            Debug.Log("Stage 2 랭킹 로드 준비.");
//        }

//        // 랭킹 로드 시작
//        LoadRanking();
//    }

//    public void ToggleRankingDisplay()
//    {
//        if (rankingPanel == null)
//        {
//            Debug.LogError("RankingManager의 UI 요소 연결을 확인해주세요!");
//            return;
//        }

//        bool isActive = rankingPanel.activeSelf;
//        rankingPanel.SetActive(!isActive);

//        if (!isActive)
//        {
//            // 패널이 활성화될 때 기본적으로 Stage 1 랭킹을 로드
//            ChangeStage(1);
//        }
//    }

//    /// <summary>
//    /// 랭킹 등수를 기준으로 등급 스프라이트를 결정합니다. (RankDisplayManager 로직 참조)
//    /// </summary>
//    private Sprite GetGradeSpriteByRank(int rank)
//    {
//        // 최소 6개의 스프라이트가 연결되어 있는지 확인 (Bronze, Silver, Gold, Platinum, Diamond, Master)
//        if (gradeSprites == null || gradeSprites.Length < 6)
//        {
//            Debug.LogError("[RankingManager] 등급 스프라이트(gradeSprites) 배열 크기가 6보다 작습니다. Inspector를 확인하세요.");
//            return null;
//        }

//        int tierIndex = 0; // 0: Bronze (기본값)

//        if (rank == 1)
//        {
//            tierIndex = 5; // Master (Index 5)
//        }
//        else if (rank <= 3)
//        {
//            tierIndex = 4; // Diamond (Index 4)
//        }
//        else if (rank <= 10)
//        {
//            tierIndex = 3; // Platinum (Index 3)
//        }
//        else if (rank <= 20)
//        {
//            tierIndex = 2; // Gold (Index 2)
//        }
//        else if (rank <= 50)
//        {
//            tierIndex = 1; // Silver (Index 1)
//        }
//        // 51등 이하 또는 기록 없음 (rank > 50)은 tierIndex = 0 (Bronze)가 됩니다.

//        return gradeSprites[tierIndex];
//    }

//    // firestore 랭킹 불러오기
//    public void LoadRanking()
//    {
//        // 랭킹 목록 비우기
//        foreach (Transform child in rankingListParent)
//        {
//            Destroy(child.gameObject);
//        }

//        // 내 순위 UI 초기화 (로딩 표시)
//        myRankingEntryUI.Initialize(0, "로딩 중...", 0, 0, "", null, true);


//        // 1. 상위 랭킹 로드
//        Query topQuery = db.Collection(currentStageCollection)
//            .OrderByDescending("best_score")
//            .Limit(RANKING_COUNT);

//        topQuery.GetSnapshotAsync().ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                Debug.LogError($"Firestore 랭킹 로드 실패: {task.Exception}");
//                // 랭킹 목록에 실패 메시지 표시 등을 구현할 수 있습니다.
//                return;
//            }

//            QuerySnapshot snapshot = task.Result;
//            int rank = 1;
//            bool isMyRankInTop = false;

//            // 랭킹 항목 동적 생성
//            foreach (DocumentSnapshot documentSnapshot in snapshot.Documents)
//            {
//                // 데이터 파싱
//                string userId = documentSnapshot.Id; // Document ID가 사용자 ID라고 가정
//                string nickname = documentSnapshot.GetValue<string>("nickname") ?? "Unknown";
//                long score = documentSnapshot.GetValue<long>("best_score");
//                long level = documentSnapshot.GetValue<long>("level", FieldValue.Integer.NullValue) ?? 1; // 기본값 1
//                string title = documentSnapshot.GetValue<string>("title") ?? "초보자";

//                // 프리팹 생성 및 데이터 설정
//                RankingEntryUI entry = Instantiate(rankingEntryPrefab, rankingListParent);

//                // 순위에 따른 등급 스프라이트 결정 (새로운 로직 적용)
//                Sprite gradeSprite = GetGradeSpriteByRank(rank);

//                bool isPlayer = (userId == currentUserId);

//                entry.Initialize(rank, nickname, score, (int)level, title, gradeSprite, isPlayer);

//                if (isPlayer)
//                {
//                    isMyRankInTop = true;
//                    // 내 순위 UI에도 동일한 데이터 반영 (하이라이트 처리 포함)
//                    myRankingEntryUI.Initialize(rank, nickname, score, (int)level, title, gradeSprite, true);
//                }

//                rank++;
//            }

//            // 2. 내 순위가 Top RANKING_COUNT 안에 없는 경우 별도 로드
//            if (!isMyRankInTop)
//            {
//                LoadMyRanking(currentStageCollection);
//            }
//        });
//    }

//    /// <summary>
//    /// 현재 유저의 순위를 별도로 찾아서 하단 UI에 표시합니다. (Top 50 밖일 경우)
//    /// </summary>
//    private void LoadMyRanking(string collectionPath)
//    {
//        // *주의: Firestore는 랭킹을 찾는 공식적인 방법이 없으므로,
//        // 현재 유저의 점수를 기준으로 순위를 계산하는 방식으로 대체합니다.

//        // 1. 내 점수 로드
//        DocumentReference myDocRef = db.Collection(collectionPath).Document(currentUserId);
//        myDocRef.GetSnapshotAsync().ContinueWithOnMainThread(myTask =>
//        {
//            if (myTask.IsFaulted || !myTask.Result.Exists)
//            {
//                // 내 기록이 없는 경우
//                myRankingEntryUI.Initialize(0, "기록 없음", 0, 0, "초보자", null, true);
//                return;
//            }

//            DocumentSnapshot mySnapshot = myTask.Result;
//            string nickname = mySnapshot.GetValue<string>("nickname") ?? "Unknown";
//            long myScore = mySnapshot.GetValue<long>("best_score");
//            long myLevel = mySnapshot.GetValue<long>("level", FieldValue.Integer.NullValue) ?? 1;
//            string myTitle = mySnapshot.GetValue<string>("title") ?? "초보자";
//            // 기존의 Score 기반 등급 결정 로직 제거됨. 순위가 확정된 후 결정됩니다.

//            // 2. 내 점수보다 높은 점수를 가진 문서 개수를 세서 순위 계산
//            Query countQuery = db.Collection(collectionPath)
//                .WhereGreaterThan("best_score", myScore);

//            countQuery.Count().GetSnapshotAsync().ContinueWithOnMainThread(countTask =>
//            {
//                if (countTask.IsFaulted)
//                {
//                    Debug.LogError($"순위 계산 실패: {countTask.Exception}");
//                    // 순위를 알 수 없으므로, 기본 브론즈로 임시 표시합니다.
//                    Sprite fallbackSprite = GetGradeSpriteByRank(int.MaxValue); // 브론즈 등급 (51등 이상)
//                    myRankingEntryUI.Initialize(0, nickname, myScore, (int)myLevel, myTitle, fallbackSprite, true);
//                    return;
//                }

//                // 나보다 점수가 높은 사람 수 + 1 = 나의 순위
//                int myRank = (int)countTask.Result.Count + 1;

//                // 순위에 따른 등급 스프라이트 결정 (새로운 로직 적용)
//                Sprite myGradeSprite = GetGradeSpriteByRank(myRank);

//                // 내 순위 UI 업데이트
//                myRankingEntryUI.Initialize(myRank, nickname, myScore, (int)myLevel, myTitle, myGradeSprite, true);
//            });
//        });
//    }
//}