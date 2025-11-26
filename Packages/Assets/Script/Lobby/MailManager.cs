using UnityEngine;
using UnityEngine.UI; // Button, Image 컴포넌트를 위해 필요
using TMPro; // TextMeshProUGUI를 위해 필요
using System.Collections.Generic;
using System.Threading.Tasks;

// MailData를 사용하는 우편함 관리 클래스
public class MailManager : MonoBehaviour
{
    // 싱글톤 패턴 추가: 다른 스크립트에서 MailManager.Instance로 접근 가능
    public static MailManager Instance { get; private set; }

    [Header("Mail Data (Test)")]
    [Tooltip("Inspector에서 우편함 항목들을 추가/수정하는 리스트입니다.")]
    public List<MailData> Mails = new List<MailData>();

    [Header("UI References")]
    // 우편함 전체를 담는 최상위 패널 (SetActive로 열고 닫음)
    public GameObject mailPanelRoot;

    // 우편함 목록이 동적으로 생성될 부모 컨테이너 (Vertical Layout Group이 붙어있음)
    public Transform mailContainer;

    // 동적으로 생성할 우편함 항목 프리팹
    public GameObject mailItemPrefab;

    void Awake()
    {
        // 싱글톤 인스턴스 초기화
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    // Start에서는 우편함 초기화를 위해 InitializeMails()를 호출합니다.
    void Start()
    {
        InitializeMails();
        // 초기에는 우편함 패널을 닫아 둡니다.
        if (mailPanelRoot != null) mailPanelRoot.SetActive(false);
    }

    /// <summary>
    /// 우편함 UI를 초기화하고 동적으로 항목들을 생성합니다.
    /// </summary>
    public void InitializeMails()
    {
        // 컨테이너 비우기
        if (mailContainer != null)
        {
            foreach (Transform child in mailContainer)
            {
                Destroy(child.gameObject);
            }
        }
        else
        {
            Debug.LogError("[MailManager] mailContainer가 연결되지 않았습니다.");
            return;
        }

        foreach (MailData mail in Mails)
        {
            // 이미 받은 우편은 표시하지 않습니다. (MailData.IsReceived)
            if (mail.IsReceived) continue;

            // 1. 프리팹을 복제하고 컨테이너의 자식으로 설정합니다.
            GameObject mailItemObject = Instantiate(mailItemPrefab, mailContainer);
            mailItemObject.name = $"MailItem_{mail.Id}"; // ID 대신 고유 ID 사용도 가능

            // 2. 우편함 항목의 UI 컴포넌트들을 찾습니다.
            Image itemImage = mailItemObject.transform.Find("ItemImage")?.GetComponent<Image>();
            TextMeshProUGUI titleText = mailItemObject.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI contentText = mailItemObject.transform.Find("ContentText")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI timeText = mailItemObject.transform.Find("TimeRemainingText")?.GetComponent<TextMeshProUGUI>();
            Button receiveButton = mailItemObject.transform.Find("ReceiveButton")?.GetComponent<Button>();

            // Null 체크
            if (itemImage == null || titleText == null || receiveButton == null)
            {
                Debug.LogError($"[MailManager] MailItem Prefab ({mailItemPrefab.name})의 UI 컴포넌트 경로가 잘못되었습니다.");
                Destroy(mailItemObject);
                continue;
            }

            // 3. 데이터를 UI에 연결합니다.
            itemImage.sprite = mail.ItemImage;
            titleText.text = mail.Title;
            contentText.text = mail.Content;
            timeText.text = mail.DaysRemaining > 0 ? $"{mail.DaysRemaining}일 남음" : "만료 임박";

            // 4. 받기 버튼에 클릭 이벤트를 연결합니다. (람다식을 사용하여 MailData 객체를 전달)
            receiveButton.onClick.AddListener(() => OnReceiveMailAsync(mail, mailItemObject));
        }

        Debug.Log($"[Mail] {Mails.Count}개의 우편함 항목 초기화 완료.");
    }

    /// <summary>
    /// '받기' 버튼 클릭 시 호출되는 비동기 함수. 보상을 지급하고 UI를 업데이트합니다.
    /// </summary>
    private async void OnReceiveMailAsync(MailData mail, GameObject mailItemObject)
    {
        // 1. InventoryManager 인스턴스 확인
        if (InventoryManager.Instance == null)
        {
            Debug.LogError("[Mail] InventoryManager를 찾을 수 없어 보상을 획득할 수 없습니다.");
            return;
        }

        Debug.Log($"[Mail] '{mail.Title}' 우편함의 보상 획득 시작. 아이템 ID: {mail.RewardItemId}");

        // 2. 보상 지급 로직: InventoryManager를 통해 Firebase에 아이템 소유 상태를 기록합니다.
        // RewardItemId (대문자) 사용!
        bool claimSuccess = await InventoryManager.Instance.ClaimItem(mail.RewardItemId);

        if (claimSuccess)
        {
            // 3. 데이터 업데이트 (로컬 상태 업데이트)
            // IsReceived (대문자) 사용!
            mail.IsReceived = true;
            Debug.Log($"[Mail] 보상 획득 성공! {mail.RewardItemId} 인벤토리에 추가됨.");

            // 4. 로비 가구 상태 업데이트
            if (HouseManager.Instance != null)
            {
                // HouseManager를 호출하여 획득한 아이템(카펫)을 로비에 표시합니다.
                HouseManager.Instance.UpdateHouseDisplay();
            }
            else
            {
                Debug.LogError("[Mail] HouseManager 인스턴스를 찾을 수 없습니다. 카펫 표시 업데이트 실패.");
            }
        }
        else
        {
            Debug.LogError($"[Mail] 보상 획득 실패: {mail.RewardItemId}. InventoryManager 오류 또는 이미 소유 중.");
            // 실패 시 사용자에게 알림을 표시하는 등의 추가 처리가 필요할 수 있습니다.
        }

        // 5. UI 업데이트: 보상 획득 성공/실패 여부와 관계없이 우편함 항목을 제거합니다. (일회성 보상 가정)
        if (mailItemObject != null)
        {
            Destroy(mailItemObject);
        }

        // 6. 남은 우편 확인 (모두 받았으면 우편함 닫기)
        CheckRemainingMails();
    }

    // 남은 우편이 있는지 확인하는 함수
    private void CheckRemainingMails()
    {
        // 컨테이너의 자식 개수로 미수령 우편물 수를 확인합니다.
        if (mailContainer.childCount == 0)
        {
            Debug.Log("[Mail] 모든 우편을 수령했습니다. 우편함 자동 닫힘.");
            // 모든 우편 수령 시 자동 닫힘
            ToggleMailPanel(false);
        }
    }

    // 우편함 패널을 열거나 닫습니다. (LobbyManager에서 호출)
    public void ToggleMailPanel(bool open)
    {
        if (mailPanelRoot != null)
        {
            mailPanelRoot.SetActive(open);
        }
    }
}

