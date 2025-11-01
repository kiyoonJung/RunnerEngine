using UnityEngine;
using Firebase;
using Firebase.Firestore;
using System.Collections.Generic;

// 이 스크립트는 학생에게 우편(보상) 문서를 Firestore에 추가하는 역할을 담당합니다.
public class MailSender : MonoBehaviour
{
    private FirebaseFirestore db;

    // MailSender가 활성화될 때 Firestore 인스턴스를 초기화합니다.
    void Awake()
    {
        InitializeFirebase();
    }

    /// <summary>
    /// Firebase 및 Firestore 인스턴스를 초기화하고 가져옵니다.
    /// </summary>
    private void InitializeFirebase()
    {
        // 1. Firebase App 종속성 확인
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                // 2. Firestore 인스턴스 가져오기
                db = FirebaseFirestore.DefaultInstance;
                Debug.Log("[MailSender] Firebase Firestore 초기화 성공.");
            }
            else
            {
                // 3. 종속성 문제 발생 시 오류 로깅
                Debug.LogError(
                    "[MailSender] Firebase 종속성 문제: " + dependencyStatus);
            }
        });
    }

    /// <summary>
    /// 지정된 학생에게 보상을 포함한 우편 문서를 Firestore에 저장합니다.
    /// </summary>
    /// <param name="studentId">수신자 학생 ID (학번)</param>
    /// <param name="title">우편 제목</param>
    /// <param name="content">우편 내용</param>
    /// <param name="rewardItemId">지급할 보상 아이템의 고유 ID</param>
    public void SendMailDocument(string studentId, string title, string content, string rewardItemId)
    {
        if (db == null)
        {
            // 초기화가 완료되지 않았을 경우, 재시도를 위해 초기화 함수를 다시 호출할 수 있지만,
            // 여기서는 단순하게 오류를 로그하고 반환합니다.
            Debug.LogError("[MailSender] Firestore 미초기화. 우편 발송 실패.");
            // 초기화가 진행 중일 경우를 대비해 나중에 다시 시도하는 로직을 추가하는 것이 좋지만,
            // 일단은 오류를 수정하는 데 집중합니다.
            return;
        }

        // Firestore에 저장할 데이터 구조
        Dictionary<string, object> mailData = new Dictionary<string, object>
        {
            // Firestore 필드 이름은 카멜 케이스(camelCase)를 사용합니다.
            { "title", title },
            { "content", content },
            { "received", false }, // 수령 여부 플래그
            { "timestamp", FieldValue.ServerTimestamp }, // 서버 시간 기록
            { "rewardItemId", rewardItemId } // 실제 인벤토리에 지급될 아이템 ID
        };

        // Firestore 경로: users/{studentId}/mails/{auto_id}
        db.Collection("users").Document(studentId).Collection("mails")
            .AddAsync(mailData)
            .ContinueWith(task => {
                if (task.IsCompletedSuccessfully)
                {
                    Debug.Log($"[MailSender] 우편 발송 성공. 수신자: {studentId}, 보상 ID: {rewardItemId}");
                }
                else
                {
                    Debug.LogError($"[MailSender] 우편 발송 실패: {task.Exception}");
                }
            });
    }
}
