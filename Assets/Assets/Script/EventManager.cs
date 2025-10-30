using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// 이벤트 배너에 표시될 데이터를 정의하는 구조체
[System.Serializable] // 이 속성이 있어야 Inspector에 리스트로 표시됩니다.
public struct EventData
{
    public int id;                     // 각 이벤트를 식별하는 고유 ID
    public string name;                // 이벤트 이름 (디버깅용)
    public Sprite bannerImage;         // 이벤트 목록에서 가로로 보이는 작은 배너 이미지 (Button의 Image 컴포넌트에 할당)
    public Sprite detailImage;         // 특정 배너 클릭 시 나오는 상세 설명 이미지
}

public class EventManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject eventPanelRoot;       // 이벤트 목록 전체를 담는 최상위 패널 (전체 화면)
    public Transform bannerContainer;       // 가로로 이벤트 배너(버튼)들이 배치될 부모 Transform (Horizontal Layout Group 필요)
    public GameObject bannerPrefab;         // 개별 이벤트 배너 UI 프리팹 (Button 컴포넌트 필수)
    public GameObject detailPanel;          // 상세 설명 이미지 패널 (화면 중앙 모달)
    public Image detailImageView;           // 상세 설명 이미지를 보여줄 Image 컴포넌트

    [Header("Event Data")]
    public List<EventData> events;         // Inspector에서 설정할 현재 진행 중인 이벤트 목록

    private void Awake()
    {
        // 시작 시 UI를 숨깁니다.
        if (eventPanelRoot != null) eventPanelRoot.SetActive(false);
        if (detailPanel != null) detailPanel.SetActive(false);
    }

    private void Start()
    {
        // 씬 로드 시 배너들을 한 번 초기화합니다.
        InitializeBanners();
    }

    // 모든 이벤트 데이터를 기반으로 배너 UI를 동적으로 생성합니다.
    private void InitializeBanners()
    {
        if (bannerPrefab == null || bannerContainer == null)
        {
            Debug.LogError("배너 생성에 필요한 Prefab 또는 Container가 연결되지 않았습니다.");
            return;
        }

        // 컨테이너를 비웁니다.
        foreach (Transform child in bannerContainer)
        {
            Destroy(child.gameObject);
        }

        // 이벤트 데이터 수만큼 배너 생성 및 설정
        for (int i = 0; i < events.Count; i++)
        {
            EventData eventData = events[i];

            // 1. 배너 오브젝트 생성 (프리팹 복제)
            GameObject bannerObj = Instantiate(bannerPrefab, bannerContainer);
            bannerObj.name = $"EventBanner_{eventData.id}"; // 오브젝트 이름 지정

            // 2. Image 설정 (배너 이미지)
            Image bannerImg = bannerObj.GetComponent<Image>();
            if (bannerImg != null && eventData.bannerImage != null)
            {
                bannerImg.sprite = eventData.bannerImage;
            }

            // 3. Button 설정 (클릭 이벤트 연결)
            Button button = bannerObj.GetComponent<Button>();
            if (button != null)
            {
                // **핵심: AddListener를 사용하여 클릭 시 OpenEventDetail 함수가 호출되도록 연결**
                // 람다 함수를 사용하여 현재 반복의 eventId 값을 정확히 캡처합니다.
                button.onClick.AddListener(() => OpenEventDetail(eventData.id));
            }

            Debug.Log($"[Event] 배너 생성 완료: ID={eventData.id}, Name={eventData.name}");
        }

        if (events.Count == 0)
        {
            Debug.LogWarning("[Event] 현재 진행 중인 이벤트 데이터가 없습니다.");
        }
    }

    // --- 외부 호출 함수 (LobbyManager에서 호출) ---

    // 이벤트 패널을 열고 닫는 함수
    public void ToggleEventPanel(bool show)
    {
        if (eventPanelRoot != null)
        {
            eventPanelRoot.SetActive(show);
            if (!show && detailPanel != null)
            {
                // 목록 패널을 닫을 때 상세 패널도 함께 닫습니다.
                detailPanel.SetActive(false);
            }
        }
    }

    // --- 내부 UI 상호작용 함수 ---

    // 특정 이벤트 ID를 받아 상세 설명 이미지를 표시합니다.
    public void OpenEventDetail(int eventId)
    {
        // 1. 해당 ID를 가진 이벤트 데이터를 찾습니다.
        EventData selectedEvent = events.Find(e => e.id == eventId);

        // 2. 상세 이미지와 UI 컴포넌트의 유효성을 확인합니다.
        if (detailPanel != null && detailImageView != null && selectedEvent.detailImage != null)
        {
            // 상세 이미지 할당 및 패널 활성화
            detailImageView.sprite = selectedEvent.detailImage;
            detailPanel.SetActive(true);

            Debug.Log($"[Event] 이벤트 상세 보기 시작: {selectedEvent.name}");
        }
        else
        {
            Debug.LogError($"[Event] 이벤트 ID {eventId}의 상세 이미지가 없거나, UI 연결이 잘못되었습니다.");
        }
    }

    // 상세 설명 이미지를 닫는 함수 (상세 패널의 닫기 버튼에 연결)
    public void CloseEventDetail()
    {
        if (detailPanel != null)
        {
            detailPanel.SetActive(false);
            Debug.Log("[Event] 이벤트 상세 패널 닫힘");
        }
    }
}
