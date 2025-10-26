//using UnityEngine;
//using Firebase.Firestore;
//using Firebase.Extensions;
//using System.Collections.Generic;
//using System.Threading.Tasks;

//// 이 스크립트는 게임 내 로직(예: Upgrader)에 의해 호출되어
//// Firestore에 우편 문서를 생성하는 핵심 기능을 담당합니다.
//public class MailSender : MonoBehaviour
//{
//    // Firestore 인스턴스
//    private FirebaseFirestore db;

//    // Firestore 컬렉션 및 문서 경로 상수
//    private const string APP_ID = "default-app-id";
//    private const string USERS_COLLECTION = "users";
//    private const string MAILS_COLLECTION = "mails";
//    // RANKING_COLLECTION 상수는 사용되지 않아 제거했습니다.

//    void Start()
//    {
//        // Firebase 초기화
//        db = FirebaseFirestore.DefaultInstance;
//    }

//    /// <summary>
//    /// [핵심] Firestore에 우편 문서를 추가하여 보상을 지급합니다.
//    /// 이 함수는 Upgrader 등 다른 스크립트에서 호출됩니다.
//    /// </summary>
//    // 이 함수가 public이어야 Upgrader.cs에서 접근할 수 있습니다.
//    public void SendMailDocument(string studentId, string title, string content)
//    {
//        if (db == null)
//        {
//            Debug.LogError("[MailSender] Firestore 미초기화. 우편 발송 실패.");
//            return;
//        }
//        if (string.IsNullOrEmpty(studentId))
//        {
//            Debug.LogError("[MailSender] 학생 ID(학번)가 유효하지 않습니다. 우편 발송 실패.");
//            return;
//        }

//        // 데이터 저장 경로: /artifacts/{APP_ID}/users/{studentId}/mails
//        CollectionReference mailRef = db.Collection("artifacts")
//                                        .Document(APP_ID)
//                                        .Collection(USERS_COLLECTION)
//                                        .Document(studentId)
//                                        .Collection(MAILS_COLLECTION);

//        Dictionary<string, object> mailData = new Dictionary<string, object>
//        {
//            { "Title", title },
//            { "Content", content },
//            { "DaysRemaining", 7 }, // 우편 보관 기한 (7일)
//            { "IsReceived", false }, // 수령 여부
//            { "SentTime", FieldValue.ServerTimestamp } // 서버 시간으로 기록
//        };

//        // 비동기적으로 Firestore에 새 문서 추가
//        mailRef.AddAsync(mailData).ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                Debug.LogError($"[MailSender] 우편 발송 실패 (ID: {studentId}, Error: {task.Exception})");
//            }
//            else
//            {
//                Debug.Log($"[MailSender] 우편 발송 성공 (ID: {studentId}). 문서 ID: {task.Result.Id}");
//            }
//        });
//    }
//}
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
