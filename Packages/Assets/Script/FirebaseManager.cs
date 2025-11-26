using UnityEngine;
using Firebase.Firestore;
using System.Threading.Tasks; // Task 사용을 위해 추가
using Unity.Services.Core; // UGS 초기화를 위해 추가
using Unity.Services.Analytics; // Unity Analytics 사용을 위해 추가

public class FirebaseManager : MonoBehaviour
{
    // 유일한 인스턴스에 접근할 정적 변수 (전역 접근점)
    public static FirebaseManager Instance { get; private set; }
    // 다른 스크립트가 사용할 Firestore 인스턴스
    public FirebaseFirestore db { get; private set; }
    // 다른 스크립트가 사용할 UGS(유니티 게임 서버)
    public bool IsUGSInitialized { get; private set; } = false;

    private async void Awake()
    {
        // 3. 인스턴스가 아직 생성되지 않았다면,
        if (Instance == null)
        {
            // 현재 자신을 유일한 인스턴스로 지정
            Instance = this;
            // 씬이 바뀌어도 파괴되지 않도록 유지 (선택 사항)
            DontDestroyOnLoad(gameObject);
            // Firestore 인스턴스 초기화
            db = FirebaseFirestore.DefaultInstance;
        }
        else
        {
            // 이미 인스턴스가 존재한다면, 새로 생성된 자신은 파괴 (중복 방지)
            Destroy(gameObject);
            return;
        }

        // 2. UGS (Unity Game Services - Analytics 포함) 초기화
        try
        {
            Debug.Log("Unity Services 초기화 시작...");
            // UnityServices.InitializeAsync() 호출
            await UnityServices.InitializeAsync();
            IsUGSInitialized = true;
            Debug.Log("Unity Services (Analytics 포함) 초기화 성공!");

            // Unity Analytics 동의 플래그 설정 (GDPR 등 준수)
            // 사용자 동의를 얻었다고 가정하고 Analytics를 시작합니다.
            AnalyticsService.Instance.StartDataCollection();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Unity Services 초기화 실패: " + e.Message);
            IsUGSInitialized = false;
        }

    }
}