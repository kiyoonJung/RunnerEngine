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