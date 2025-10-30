using UnityEngine;
using UnityEngine.UI; // UI 관련 컴포넌트를 사용하기 위해 필요

public class TutorialManager : MonoBehaviour
{
    // 튜토리얼 이미지 5개를 인스펙터 창에서 드래그하여 연결합니다.
    public GameObject[] tutorialImages;

    // 현재 표시 중인 이미지의 인덱스
    private int currentImageIndex = 0;

    // PlayerPrefs에 튜토리얼 완료 여부를 저장할 키
    private const string TUTORIAL_KEY = "IsTutorialDone";
    private const int TOTAL_PAGES = 5; // 전체 튜토리얼 페이지 수

    void Start()
    {
        // 1. 튜토리얼 완료 여부 확인
        int isDone = PlayerPrefs.GetInt(TUTORIAL_KEY, 0); // 기본값 0 (안 했음)

        if (isDone == 1)
        {
            // 튜토리얼을 이미 완료했다면, 모든 이미지를 숨기고 스크립트 비활성화
            HideAllImages();
            this.enabled = false; // 스크립트의 Update() 등이 더 이상 호출되지 않도록 비활성화
            Debug.Log("튜토리얼을 이미 완료했습니다.");
        }
        else
        {
            // 튜토리얼을 진행해야 한다면, 첫 번째 이미지를 표시하고 나머지 숨기기
            ShowFirstImage();
            Debug.Log("튜토리얼을 시작합니다.");
        }
    }

    void Update()
    {
        // 2. 마우스 클릭(터치) 감지
        if (Input.GetMouseButtonDown(0)) // 0은 마우스 왼쪽 버튼 (모바일 터치에도 반응)
        {
            GoToNextPage();
        }
    }

    // 다음 튜토리얼 페이지로 넘어가는 함수
    public void GoToNextPage()
    {
        // 현재 이미지를 숨깁니다.
        tutorialImages[currentImageIndex].SetActive(false);
        currentImageIndex++;

        // 3. 다음 페이지가 존재하는지 확인
        if (currentImageIndex < TOTAL_PAGES)
        {
            // 다음 이미지를 표시합니다.
            tutorialImages[currentImageIndex].SetActive(true);
        }
        else
        {
            // 4. 모든 페이지를 다 봤다면 튜토리얼 완료 처리
            TutorialCompleted();
        }
    }

    // 튜토리얼 완료 처리 함수
    private void TutorialCompleted()
    {
        // PlayerPrefs에 튜토리얼 완료 상태 저장 (1: 완료)
        PlayerPrefs.SetInt(TUTORIAL_KEY, 1);
        PlayerPrefs.Save(); // 저장된 데이터를 디스크에 기록

        Debug.Log("튜토리얼 완료! 완료 상태가 저장되었습니다.");

        // 씬에서 튜토리얼 관련 오브젝트를 모두 숨기거나 파괴
        // 이 예제에서는 스크립트 자체를 비활성화합니다.
        this.enabled = false;

        // *여기서 로비의 다음 액션(예: 일반 UI 활성화, BGM 시작 등)을 호출할 수 있습니다.*
    }

    // 시작 시 모든 튜토리얼 이미지를 숨기는 헬퍼 함수
    private void HideAllImages()
    {
        foreach (GameObject img in tutorialImages)
        {
            if (img != null)
            {
                img.SetActive(false);
            }
        }
    }

    // 튜토리얼 시작 시 첫 페이지만 표시하는 헬퍼 함수
    private void ShowFirstImage()
    {
        // 모든 이미지를 일단 숨긴 후, 첫 페이지만 활성화
        HideAllImages();
        if (tutorialImages.Length > 0 && tutorialImages[0] != null)
        {
            tutorialImages[0].SetActive(true);
        }
    }
}