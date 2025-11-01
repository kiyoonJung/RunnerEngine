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
    // Element 0: Bronze (가장 낮은 등급)
    // Element 1: Silver
    // Element 2: Gold
    // Element 3: Platinum
    // Element 4: Diamond
    // Element 5: Master (가장 높은 등급)
    public Sprite[] rankSprites = new Sprite[6];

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
        //배열크기 바뀌면 수정필요
        if (rankSprites.Length < 6)
        {
            Debug.LogError("[RankDisplayManager] Rank Sprites 배열 크기가 4보다 작습니다. 등급별 스프라이트를 모두 연결해주세요.");
            return;
        }

        // 랭킹 정보를 가져와 등급 이미지를 표시합니다.
        FetchAndDisplayRank();
    }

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
    private void DisplayRankImage(int rank)
    {
        // 랭크 등급 기준 설정 (총 6개 티어: Bronze, Silver, Gold, Platinum, Diamond, Master)
        // 랭크가 낮을수록 인덱스가 높습니다.
        int tierIndex = 0; // 기본은 Bronze (Element 0)
        string tierName = "Bronze";

        if (rank == 1) // 1등
        {
            tierIndex = 5; // Master (Element 5)
            tierName = "Master";
        }
        else if (rank <= 3) // 2등 ~ 3등
        {
            tierIndex = 4; // Diamond (Element 4)
            tierName = "Diamond";
        }
        else if (rank <= 10) // 4등 ~ 10등
        {
            tierIndex = 3; // Platinum (Element 3)
            tierName = "Platinum";
        }
        else if (rank <= 20) // 11등 ~ 20등
        {
            tierIndex = 2; // Gold (Element 2)
            tierName = "Gold";
        }
        else if (rank <= 50) // 21등 ~ 50등
        {
            tierIndex = 1; // Silver (Element 1)
            tierName = "Silver";
        }
        else
        {
            // 51등 이하 또는 기록 없음 (int.MaxValue로 넘어온 경우)
            tierIndex = 0; // Bronze (Element 0)
            tierName = "Bronze";
        }

        Debug.Log($"[RankDisplayManager] Assigned Tier: {tierName} (Rank: {rank})");

        // 스프라이트 할당
        Sprite targetSprite = rankSprites[tierIndex];

        if (targetSprite != null && rankImage != null)
        {
            rankImage.sprite = targetSprite;
            rankImage.gameObject.SetActive(true); // 이미지를 표시
        }
        else
        {
            rankImage.gameObject.SetActive(false);
            Debug.LogError($"[RankDisplayManager] Failed to set tier sprite. Tier Index: {tierIndex}");
        }
    }
}
