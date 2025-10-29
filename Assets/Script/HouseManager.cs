using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// 이 스크립트는 집 내부의 가구 디스플레이를 관리합니다.
// InventoryManager가 소유한 아이템 목록을 기반으로 실제 게임 오브젝트를 활성화/비활성화합니다.
public class HouseManager : MonoBehaviour
{
    public static HouseManager Instance { get; private set; }

    [Header("Dependencies")]
    // InventoryManager 참조 필드를 private으로 변경하고, 싱글톤으로 접근하도록 로직을 변경합니다.
    // public InventoryManager inventoryManager; // Inspector 연결 대신 코드로 찾습니다.
    private InventoryManager inventoryManager;

    // 아이템 ID와 실제 게임 오브젝트를 매핑할 내부 딕셔너리
    private Dictionary<string, GameObject> houseDisplayItems = new Dictionary<string, GameObject>(); 

    [Header("Furniture References")]
    // 아이템 ID와 실제 게임 오브젝트를 연결하는 딕셔너리
    public GameObject warmCarpetObject; // 카펫 오브젝트
    public GameObject trophy_1stObject; // 1등 트로피
    public GameObject trophy_2ndObject; // 2등 트로피
    public GameObject trophy_3rdObject; // 3등 트로피

    // 씬 로드 시 HouseManager가 인벤토리 상태를 확인하고 화면을 갱신하도록 보장합니다.
    private void Start()
    {
        // 싱글톤 초기화
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // InventoryManager 싱글톤 인스턴스를 찾습니다.
        inventoryManager = InventoryManager.Instance;

        if (inventoryManager == null)
        {
            Debug.LogError("[HouseManager] InventoryManager.Instance를 찾을 수 없습니다. 인벤토리 초기화 확인이 필요합니다.");
            return;
        }

        // 인스펙터에서 연결된 오브젝트들을 ID와 함께 딕셔너리에 추가합니다.
        if (warmCarpetObject != null) houseDisplayItems.Add("warm_carpet", warmCarpetObject);
        if (trophy_1stObject != null) houseDisplayItems.Add("trophy_1st", trophy_1stObject);
        if (trophy_2ndObject != null) houseDisplayItems.Add("trophy_2nd", trophy_2ndObject);
        if (trophy_3rdObject != null) houseDisplayItems.Add("trophy_3rd", trophy_3rdObject);

        //씬 로드 시 디스플레이 업데이트
        UpdateHouseDisplay();
        Debug.Log("[HouseManager] 씬 로드 후 디스플레이 초기 갱신 완료.");
        // -----------------------------------------------------------------
    }

    /// 인벤토리 데이터를 기반으로 집 내부의 가구 디스플레이를 갱신합니다.
    /// InventoryManager 또는 MailManager에서 아이템 획득 시 호출됩니다.
    public void UpdateHouseDisplay()
    {
        // 씬 로드 시 inventoryManager 참조를 HouseManager.Start()에서 이미 설정했는지 확인합니다.
        if (inventoryManager == null)
        {
            Debug.LogError("[HouseManager] InventoryManager가 없습니다. 화면 업데이트 실패.");
            return;
        }

        // 1등, 2등, 3등 트로피 및 카펫을 포함한 모든 아이템을 반복문으로 처리합니다.
        // 이 패턴은 아이템이 100개로 늘어나도 코드를 수정할 필요가 없습니다.
        foreach (var item in houseDisplayItems)
        {
            string itemId = item.Key; // "warm_carpet", "trophy_1st" 등
            GameObject displayObject = item.Value; // 연결된 게임 오브젝트

            if (displayObject != null)
            {
                // 인벤토리 상태 확인
                bool isOwned = inventoryManager.IsItemOwned(itemId);

                // 소유 상태에 따라 오브젝트 활성화/비활성화
                displayObject.SetActive(isOwned);
                // Debug.Log($"[HouseManager] 아이템 '{itemId}' 상태 갱신: 소유={isOwned}");
            }
            else
            {
                Debug.LogWarning($"[HouseManager] 아이템 ID '{itemId}'에 해당하는 GameObject가 딕셔너리에 연결되어 있지만, 오브젝트 필드가 null입니다. 인스펙터 연결을 확인하세요.");
            }
        }
    }
}

