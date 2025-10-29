using UnityEngine;
using UnityEngine.UI; // Image 컴포넌트를 사용하기 위해 추가
using Firebase.Firestore;
using Firebase.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq; // List<T>를 사용하기 위해 System.Linq 네임스페이스 추가

public class RankDisplayManager : MonoBehaviour
{
    // Firestore 경로 상수 (ScoreManager와 동일)
    private const string RANKING_COLLECTION = "rankings";

    // UI 및 리소스 연결 필드
    [Header("UI References")]
    // 등급 이미지를 표시할 Image 컴포넌트를 Inspector에서 연결해야 합니다.
    public Image rankImage;

    [Header("Rank Sprites (Size 4 required)")]
    // 랭크 등급별 스프라이트 배열입니다. (Inspector에서 순서대로 연결)
    // 0: 1등 (1st Image)
    // 1: 2등 (2nd Image)
    // 2: 3등 (3rd Image)
    // 3: 기타 (Bronze Image)
    public Sprite[] rankSprites = new Sprite[4];

    // 현재 로그인된 학생 ID 및 Firestore 인스턴스
    private string currentStudentId;
    private FirebaseFirestore db;

    // 초기화 및 학번 로드
    void Start()
    {
        db = FirebaseFirestore.DefaultInstance;

        // ScoreManager와 동일한 로직으로 학번 로드
        currentStudentId = PlayerPrefs.GetString("CurrentStudentId", null);
        if (string.IsNullOrEmpty(currentStudentId))
        {
            // 임시 ID 처리 (ScoreManager와 일관성 유지)
            currentStudentId = "99990001";
            Debug.LogWarning("[RankDisplayManager] 로그인된 학번 정보가 없어 임시 ID를 사용합니다.");
            // 임시 ID는 랭킹을 조회할 수 없으므로, 로직을 중단합니다.
            rankImage.gameObject.SetActive(false);
            return;
        }

        if (rankImage == null)
        {
            Debug.LogError("[RankDisplayManager] Rank Image UI 컴포넌트가 연결되지 않았습니다.");
            return;
        }

        if (rankSprites.Length < 4)
        {
            Debug.LogError("[RankDisplayManager] Rank Sprites 배열 크기가 4보다 작습니다. 등급별 스프라이트를 모두 연결해주세요.");
            return;
        }

        // 랭킹 정보를 가져와 등급 이미지를 표시합니다.
        FetchAndDisplayRank();
    }

    /// <summary>
    /// Firestore에서 랭킹을 가져와 현재 플레이어의 등수를 찾고 등급 이미지를 표시합니다.
    /// </summary>
    public async void FetchAndDisplayRank()
    {
        Debug.Log("[RankDisplayManager] Firebase 랭킹 조회 시작...");

        // 1. 최고 점수(best_score)를 기준으로 내림차순(높은 점수) 정렬하여 랭킹 데이터를 가져옵니다.
        Query rankingsQuery = db.Collection(RANKING_COLLECTION)
                                 .OrderByDescending("best_score");

        try
        {
            // 비동기 작업 수행 (Unity Main Thread에서 실행되도록 ContinueWithOnMainThread를 사용하거나,
            // 더 최신 방식인 await/async와 Firebase.Extensions를 사용합니다.)
            QuerySnapshot snapshot = await rankingsQuery.GetSnapshotAsync();

            // **[수정 사항 1]** System.Linq를 사용하여 DocumentSnapshot들을 리스트로 변환합니다.
            List<DocumentSnapshot> rankedDocuments = snapshot.Documents.ToList();

            // 랭크는 1부터 시작하므로, 인덱스에 1을 더합니다.
            int playerRank = -1;

            // 2. 랭킹 목록을 순회하며 현재 플레이어의 등수를 찾습니다.
            // **[수정 사항 2]** 이제 List인 rankedDocuments를 사용합니다.
            for (int i = 0; i < rankedDocuments.Count; i++)
            {
                DocumentSnapshot doc = rankedDocuments[i];

                // Firestore 문서 ID가 현재 플레이어의 학번과 일치하는지 확인
                if (doc.Id == currentStudentId)
                {
                    playerRank = i + 1; // 0번 인덱스는 1등
                    break;
                }
            }

            // 3. 찾은 등수를 바탕으로 등급 이미지를 결정하고 표시합니다.
            if (playerRank > 0)
            {
                Debug.Log($"[RankDisplayManager] 현재 플레이어의 등수: {playerRank}등");
                DisplayRankImage(playerRank);
            }
            else
            {
                // 점수 기록이 없는 경우 (랭킹에 문서가 없는 경우)
                Debug.LogWarning("[RankDisplayManager] 현재 플레이어는 랭킹 기록이 없습니다.");
                // 기본 브론즈 이미지 또는 비활성화 처리
                DisplayRankImage(int.MaxValue);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RankDisplayManager] 랭킹 조회 중 오류 발생: {e.Message}");
        }
    }

    /// <summary>
    /// 등수를 바탕으로 적절한 등급 스프라이트를 할당합니다.
    /// </summary>
    /// <param name="rank">현재 플레이어의 등수 (1부터 시작)</param>
    private void DisplayRankImage(int rank)
    {
        Sprite targetSprite = null;

        if (rank == 1)
        {
            // 1등: 1st 이미지 (배열 인덱스 0)
            targetSprite = rankSprites[0];
        }
        else if (rank == 2)
        {
            // 2등: 2st 이미지 (배열 인덱스 1)
            targetSprite = rankSprites[1];
        }
        else if (rank == 3)
        {
            // 3등: 3st 이미지 (배열 인덱스 2)
            targetSprite = rankSprites[2];
        }
        else
        {
            // 4등 이하 또는 랭킹 기록 없음: 브론즈 이미지 (배열 인덱스 3)
            // 나중에 실버, 골드 등으로 확장할 때 이 부분을 수정합니다.
            targetSprite = rankSprites[3];
        }

        if (targetSprite != null && rankImage != null)
        {
            rankImage.sprite = targetSprite;
            rankImage.gameObject.SetActive(true); // 이미지를 표시
        }
        else
        {
            // 스프라이트 할당에 문제가 있거나, 랭킹 정보가 없어서 이미지를 숨기는 경우
            rankImage.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// (선택 사항) 나중에 실버, 골드 등 더 많은 티어로 확장할 때 사용할 수 있는 유틸리티 함수입니다.
    /// 현재는 rank <= 3, 그 외로 단순 분류합니다.
    /// </summary>
    private string GetTierName(int rank)
    {
        if (rank == 1) return "1st";
        if (rank == 2) return "2nd";
        if (rank == 3) return "3rd";

        // 향후 확장 계획
        // if (rank <= 10) return "Gold";
        // if (rank <= 50) return "Silver";
        return "Bronze"; // 현재는 4등 이하 모두 Bronze
    }
}
