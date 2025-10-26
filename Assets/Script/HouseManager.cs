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


    [Header("Furniture References")]
    // 아이템 ID와 실제 게임 오브젝트를 연결하는 딕셔너리
    // Key: InventoryManager에 저장된 아이템 ID (예: "warm_carpet")
    // Value: 해당 아이템에 해당하는 게임 오브젝트
    public GameObject warmCarpetObject; // 예시로 카펫 오브젝트를 노출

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

        // --- [핵심 수정 1] InventoryManager 싱글톤 인스턴스를 찾습니다. ---
        // InventoryManager는 DontDestroyOnLoad로 유지되므로, 언제든 Instance로 접근 가능합니다.
        inventoryManager = InventoryManager.Instance;

        if (inventoryManager == null)
        {
            Debug.LogError("[HouseManager] InventoryManager.Instance를 찾을 수 없습니다. 인벤토리 초기화 확인이 필요합니다.");
            return;
        }

        // --- [핵심 수정 2] 씬 로드 시 무조건 디스플레이를 업데이트합니다. ---
        // InventoryManager의 데이터 로드가 HouseManager의 Start보다 늦을 수 있으므로, 
        // UpdateHouseDisplay()는 IsItemOwned()를 통해 로컬 캐시를 확인합니다.
        // HouseManager의 Start()는 씬 로드 시마다 호출되므로, 씬 복귀 시 상태가 갱신됩니다.
        UpdateHouseDisplay();
        Debug.Log("[HouseManager] 씬 로드 후 디스플레이 초기 갱신 완료.");
        // -----------------------------------------------------------------
    }

    /// <summary>
    /// 인벤토리 데이터를 기반으로 집 내부의 가구 디스플레이를 갱신합니다.
    /// InventoryManager 또는 MailManager에서 아이템 획득 시 호출됩니다.
    /// </summary>
    public void UpdateHouseDisplay()
    {
        // 씬 로드 시 inventoryManager 참조를 HouseManager.Start()에서 이미 설정했는지 확인합니다.
        if (inventoryManager == null)
        {
            Debug.LogError("[HouseManager] InventoryManager가 없습니다. 화면 업데이트 실패.");
            return;
        }

        // 1. warm_carpet 확인
        const string carpetItemId = "warm_carpet";

        // InventoryManager의 로컬 캐시를 통해 소유 여부를 즉시 확인합니다.
        bool isCarpetOwned = inventoryManager.IsItemOwned(carpetItemId);

        if (warmCarpetObject != null)
        {
            // 소유 상태에 따라 오브젝트 활성화/비활성화
            warmCarpetObject.SetActive(isCarpetOwned);
            Debug.Log($"[HouseManager] 카펫 상태 갱신: 소유={isCarpetOwned}");
        }
        else
        {
            Debug.LogWarning("[HouseManager] warmCarpetObject가 연결되지 않았습니다.");
        }

        // TODO: 다른 가구 아이템들이 추가되면 여기에 같은 패턴으로 추가하세요.
    }
}
