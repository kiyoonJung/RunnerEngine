using UnityEngine;
using System.Collections.Generic;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Threading.Tasks;
using System.Linq; // LINQ를 사용하기 위해 추가

// 이 스크립트는 사용자가 소유한 아이템 목록(인벤토리)을 관리하며,
// Firebase Firestore를 통해 소유 상태를 영구적으로 저장합니다.
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Dependencies")]
    public HouseManager houseManager; // HouseManager 참조

    // 인벤토리 데이터를 저장할 Firestore 인스턴스
    private FirebaseFirestore db;

    // 현재 사용자 ID
    private string studentId;

    // 아이템 소유 상태를 로컬에서 관리하는 캐시 (itemId, isOwned)
    private Dictionary<string, bool> ownedItemsCache = new Dictionary<string, bool>();

    // Firestore 경로 상수
    private const string APP_ID = "default-app-id";
    private const string USERS_COLLECTION = "users";
    private const string INVENTORY_COLLECTION = "inventory";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // 씬이 전환되어도 유지되도록 설정 (옵션)
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        db = FirebaseFirestore.DefaultInstance;

        // PlayerPrefs에서 현재 로그인된 사용자 ID를 가져옵니다.
        // LoginManager.cs에서 설정한 키와 일치해야 합니다.
        studentId = PlayerPrefs.GetString("CurrentStudentId", null);

        if (string.IsNullOrEmpty(studentId))
        {
            // 실제 게임에서는 로그인 씬으로 강제 이동해야 하지만, 여기서는 디버그 처리
            Debug.LogError("[Inventory] 학생 ID를 찾을 수 없습니다. 인벤토리 로드 실패.");
            return;
        }

        // 초기 인벤토리 데이터 로드
        LoadInventoryAsync();
    }

    /// <summary>
    /// Firestore에서 현재 사용자의 인벤토리 데이터를 비동기적으로 로드합니다.
    /// </summary>
    public async Task LoadInventoryAsync()
    {
        if (db == null || string.IsNullOrEmpty(studentId)) return;

        // Inventory 컬렉션 참조: /artifacts/{APP_ID}/users/{studentId}/inventory
        CollectionReference inventoryRef = db.Collection("artifacts")
                                             .Document(APP_ID)
                                             .Collection(USERS_COLLECTION)
                                             .Document(studentId)
                                             .Collection(INVENTORY_COLLECTION);

        try
        {
            Debug.Log($"[Inventory] 사용자 {studentId}의 인벤토리 로드 시작...");

            // 모든 인벤토리 문서를 가져옵니다.
            QuerySnapshot snapshot = await inventoryRef.GetSnapshotAsync();

            ownedItemsCache.Clear(); // 캐시 초기화

            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                // 문서 ID를 아이템 ID로 사용하고, 소유 상태는 true로 간주합니다.
                ownedItemsCache[document.Id] = true;
            }

            Debug.Log($"[Inventory] 인벤토리 로드 완료. 총 {ownedItemsCache.Count}개의 아이템.");

            // 인벤토리 로드가 완료되면 HouseManager에게 디스플레이 업데이트를 요청
            if (houseManager != null)
            {
                houseManager.UpdateHouseDisplay();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Inventory] 인벤토리 로드 실패: {e.Message}");
        }
    }

    /// <summary>
    /// [핵심 함수] 우편함 보상(아이템)을 획득하고 Firestore에 기록합니다.
    /// MailManager.cs에서 호출됩니다.
    /// </summary>
    /// <param name="itemId">획득할 아이템의 고유 ID (MailData.RewardItemId)</param>
    /// <returns>획득 성공 여부 (true: 성공, false: 실패 또는 이미 소유)</returns>
    // **CS0029 오류 해결을 위해 Task<bool>로 변경되었습니다.**
    public async Task<bool> ClaimItem(string itemId)
    {
        if (db == null || string.IsNullOrEmpty(studentId))
        {
            Debug.LogError("[Inventory] DB 또는 사용자 ID가 유효하지 않습니다.");
            return false;
        }
        if (string.IsNullOrEmpty(itemId))
        {
            Debug.LogError("[Inventory] 아이템 ID가 유효하지 않습니다.");
            return false;
        }

        // 1. 이미 소유 중인지 로컬 캐시에서 확인
        if (ownedItemsCache.ContainsKey(itemId) && ownedItemsCache[itemId])
        {
            Debug.LogWarning($"[Inventory] 아이템 '{itemId}'는 이미 소유하고 있습니다. 획득 건너뜀.");
            return false;
        }

        // 2. Firestore 문서 참조 (문서 ID = itemId)
        DocumentReference itemDocRef = db.Collection("artifacts")
                                        .Document(APP_ID)
                                        .Collection(USERS_COLLECTION)
                                        .Document(studentId)
                                        .Collection(INVENTORY_COLLECTION)
                                        .Document(itemId);

        try
        {
            // 3. Firestore에 아이템 소유 기록 (새 문서 생성)
            // 빈 딕셔너리를 사용하여 문서 ID만으로 소유 여부를 기록합니다.
            Dictionary<string, object> itemData = new Dictionary<string, object>
            {
                { "obtained_time", FieldValue.ServerTimestamp }
            };

            // SetAsync를 사용하여 문서 ID(itemId)로 문서를 생성합니다.
            await itemDocRef.SetAsync(itemData);

            // 4. 로컬 캐시 업데이트
            ownedItemsCache[itemId] = true;

            Debug.Log($"[Inventory] 아이템 '{itemId}' 획득 성공 및 Firestore 기록 완료.");
            return true; // 성공적으로 획득
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Inventory] 아이템 획득 중 오류 발생 ({itemId}): {e.Message}");
            return false; // 획득 실패
        }
    }

    /// <summary>
    /// 특정 아이템을 소유하고 있는지 확인합니다.
    /// HouseManager.cs에서 호출됩니다.
    /// </summary>
    /// <param name="itemId">확인할 아이템의 ID</param>
    /// <returns>소유 여부</returns>
    public bool IsItemOwned(string itemId)
    {
        // 로컬 캐시를 통해 빠른 체크
        return ownedItemsCache.ContainsKey(itemId) && ownedItemsCache[itemId];
    }
}
