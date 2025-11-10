using UnityEngine;
using UnityEngine.UI;
using Firebase.Firestore; // Firebase Firestore 사용을 위해 추가
using Firebase.Extensions; // ContinueWithOnMainThread 사용을 위해 추가
using System.Collections.Generic; // Dictionary 사용을 위해 추가

public class TutorialManager : MonoBehaviour
{
    public GameObject tutorialRoot;
    // 튜토리얼 이미지 6개를 인스펙터 창에서 드래그하여 연결합니다.
    public GameObject[] tutorialImages;

    // 현재 표시 중인 이미지의 인덱스
    private int currentImageIndex = 0;

    // **삭제됨:** PlayerPrefs 기반의 TUTORIAL_KEY 및 TOTAL_PAGES 상수는 사용하지 않습니다.

    // Firebase 관련 변수
    private FirebaseFirestore db;
    private string currentUserID;
    private int totalPages; // 전체 페이지 수는 배열 길이로 결정

    void Start()
    {
        // 1. 초기 설정 (스크립트 기본 비활성화, Firebase 연결 시도)
        this.enabled = false; // Firebase 조회 완료 전까지 클릭 감지(Update) 방지
        totalPages = tutorialImages.Length;
        if (tutorialRoot == null)
        {
            Debug.LogError("튜토리얼 Root 오브젝트가 연결되지 않았습니다. 튜토리얼을 스킵합니다.");
            SkipTutorial();
            return;
        }

        // 2. Firebase 인스턴스 가져오기
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.db != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스 또는 Firestore DB를 찾을 수 없습니다. 튜토리얼을 스킵합니다.");
            SkipTutorial();
            return;
        }

        // 3. 현재 로그인된 사용자 ID(닉네임) 가져오기 (LoginManager에서 저장한 PlayerPrefs 키 사용)
        currentUserID = PlayerPrefs.GetString("CurrentStudentId", string.Empty);

        if (string.IsNullOrEmpty(currentUserID))
        {
            Debug.LogError("로그인된 사용자 ID(닉네임)를 찾을 수 없습니다. 튜토리얼을 스킵합니다.");
            SkipTutorial();
            return;
        }

        // 4. Firebase에서 튜토리얼 완료 상태 비동기 확인 시작
        CheckTutorialStatus();
    }

    // Firebase 상태 조회 메서드 (비동기)
    private void CheckTutorialStatus()
    {
        Debug.Log($"사용자 {currentUserID}의 튜토리얼 완료 상태를 Firebase에서 조회합니다.");

        DocumentReference docRef = db.Collection("users").Document(currentUserID);

        docRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Firestore에서 튜토리얼 상태 조회 실패: " + task.Exception);
                // 서버 오류 시 강제 스킵 (사용자 경험 보호)
                SkipTutorial();
                return;
            }

            DocumentSnapshot snapshot = task.Result;
            bool isDone = false;

            // 닉네임 문서가 존재하면 필드 값을 확인합니다.
            if (snapshot.Exists)
            {
                // 수정된 부분: TryGetValue<T>()를 사용하여 안전하게 값을 가져오고 성공 여부(true/false)를 확인합니다.
                if (snapshot.TryGetValue("tutorial_done", out bool tutorialCompleted))
                {
                    isDone = tutorialCompleted;
                }
                // else: 필드가 아예 없으면 isDone은 기본값인 false를 유지합니다.
            }

            if (isDone)
            {
                // 튜토리얼 완료 상태
                SkipTutorial();
            }
            else
            {
                // 튜토리얼 시작
                StartTutorial();
            }
        });
    }

    private void SkipTutorial()
    {
        HideAllImages();
        if (tutorialRoot != null)
        {
            tutorialRoot.SetActive(false);
        }
        this.enabled = false; // 스크립트 비활성화
        Debug.Log("튜토리얼을 이미 완료했습니다 (Firebase 기록).");
    }

    private void StartTutorial()
    {
        if (tutorialRoot != null)
        {
            tutorialRoot.SetActive(true);
        }
        ShowFirstImage();
        this.enabled = true; // Update() 활성화 (클릭 감지 시작)
        Debug.Log("튜토리얼을 시작합니다.");
    }

    //-----------------------------------------------------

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

        // 3. 다음 페이지가 존재하는지 확인 (배열의 길이 사용)
        if (currentImageIndex < totalPages)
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

    // 튜토리얼 완료 처리 함수 (Firebase에 기록)
    private void TutorialCompleted()
    {
        Debug.Log("튜토리얼 완료! Firebase에 완료 상태를 기록합니다.");

        // 1. Firebase에 완료 상태 기록 (비동기)
        DocumentReference userDocRef = db.Collection("users").Document(currentUserID);

        // 튜토리얼 완료 상태를 true로 설정하여 업데이트
        Dictionary<string, object> updateData = new Dictionary<string, object>
        {
            { "tutorial_done", true }
        };

        userDocRef.SetAsync(updateData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Firebase 튜토리얼 완료 상태 기록 실패: " + task.Exception);
            }
            else
            {
                Debug.Log($"사용자 '{currentUserID}'의 튜토리얼 완료 상태가 Firebase에 성공적으로 기록되었습니다.");
            }

            // 2. 씬에서 튜토리얼 관련 오브젝트를 모두 숨기거나 파괴
            this.enabled = false; // 스크립트 비활성화

            // *여기서 로비의 다음 액션(예: 일반 UI 활성화, BGM 시작 등)을 호출할 수 있습니다.*
        });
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