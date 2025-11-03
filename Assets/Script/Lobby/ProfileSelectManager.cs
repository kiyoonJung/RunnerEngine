using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic; // List를 사용하기 위해 추가
using TMPro;

using Firebase.Firestore;
using Firebase.Extensions;

public class ProfileSelectManager : MonoBehaviour
{
    public GameObject profilePanel;

    // --- UI 요소 연결 (오른쪽 패널) ---
    [Header("Current Selection UI")]
    // 선택된 프로필 이미지를 표시할 Image 컴포넌트 (계층 구조의 currentProfileImage에 해당)
    public Image currentProfileImage;

    // 선택된 프로필 이름을 표시할 Text 컴포넌트 (계층 구조의 currentProfileText에 해당)
    public TextMeshProUGUI currentProfileText;

    // 최종 선택 버튼 (Select)
    public Button selectButton;

    // 캔버스에 최종적으로 적용될 UI-Image 컴포넌트 (profile이라고 부르는 그 이미지)
    public Image appliedProfileImage;

    // --- 데이터 및 선택 항목 연결 (왼쪽 패널) ---
    [Header("Profile Data and Select Items")]
    // 모든 프로필 데이터를 저장할 리스트 (ProfileData.cs에서 정의)
    public List<ProfileData> allProfiles;

    // UI에서 클릭 가능한 모든 프로필 선택 Image 컴포넌트 (selectProfileImage (1) ~ (8))
    public List<Image> selectProfileImages;

    // UI에서 선택 가능한 모든 프로필 이름 Text 컴포넌트 (selectProfileText (1) ~ (8))
    public List<TextMeshProUGUI> selectProfileTexts;

    // --- 내부 상태 변수 ---
    private ProfileData selectedProfile; // 현재 사용자가 선택한 프로필 데이터를 임시 저장

    // Firebase Firestore 변수
    private FirebaseFirestore db;
    private string currentPlayerNickname;

    void Start()
    {
        // 파베 가져오기
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.db != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스 또는 Firestore DB를 찾을 수 없습니다. Firestore 연동이 불가능합니다.");
            selectButton.interactable = false;
        }
        // 현재 사용자 닉네임 로드
        currentPlayerNickname = PlayerPrefs.GetString("CurrentStudentId", null);
        if (string.IsNullOrEmpty(currentPlayerNickname))
        {
            Debug.LogError("PlayerPrefs에 저장된 'CurrentStudentId' (닉네임)이 없습니다. 로그인 상태를 확인하세요.");
            selectButton.interactable = false;
        }

        // 1. 프로필 데이터를 UI에 초기 설정합니다.
        for (int i = 0; i < allProfiles.Count; i++)
        {
            // 선택 가능한 이미지에 스프라이트를 설정합니다.
            if (i < selectProfileImages.Count)
            {
                selectProfileImages[i].sprite = allProfiles[i].profileSprite;
            }

            // 선택 가능한 텍스트에 이름을 설정합니다.
            if (i < selectProfileTexts.Count)
            {
                selectProfileTexts[i].text = allProfiles[i].profileName;
            }

            // 2. 각 Image에 클릭 이벤트를 연결합니다.
            // 클로저 문제를 피하기 위해 임시 변수 `index`를 사용합니다.
            int index = i;
            if (i < selectProfileImages.Count)
            {
                Button button = selectProfileImages[i].GetComponent<Button>();
                if (button != null)
                {
                    button.onClick.AddListener(() => OnProfileSelected(allProfiles[index]));
                }
                else
                {
                    Debug.LogWarning($"Profile Image {index} does not have a Button component. Please add one to make it clickable.");
                }
            }
            // 열고 닫기
            if (profilePanel != null)
            {
                profilePanel.SetActive(false);
            }
            if (allProfiles.Count > 0)
            {
                OnProfileSelected(allProfiles[0]);
            }
        }

        // 3. Select 버튼에 최종 적용 이벤트를 연결합니다.
        if (selectButton != null)
        {
            selectButton.onClick.AddListener(OnSelectConfirmed);
        }

        // 4. 초기 상태 설정 (첫 번째 프로필로 초기 선택)
        if (allProfiles.Count > 0)
        {
            OnProfileSelected(allProfiles[0]);
        }
    }

    // 프로필 선택 이미지 클릭 시 호출되는 함수입니다.
    public void OnProfileSelected(ProfileData profile)
    {
        selectedProfile = profile;

        // 오른쪽 패널의 현재 선택 이미지와 텍스트를 업데이트합니다.
        currentProfileImage.sprite = selectedProfile.profileSprite;
        currentProfileText.text = selectedProfile.profileName;
        Debug.Log($"선택된 프로필: {selectedProfile.profileName}");
    }

    // "Select" 버튼 클릭 시 최종적으로 적용하는 함수입니다.
    public void OnSelectConfirmed()
    {
        if (selectedProfile != null)
        {
            // 최종 적용할 이미지의 Sprite를 현재 선택된 프로필의 Sprite로 변경합니다.
            if (appliedProfileImage != null)
            {
                appliedProfileImage.sprite = selectedProfile.profileSprite;

                Debug.Log($"**{selectedProfile.profileName}** 프로필이 최종 적용 이미지에 반영되었습니다.");
            }
            // Firestore 데이터 저장 로직 실행
            SaveProfileSelectionToFirestore(selectedProfile.profileName);

            // 3. PlayerPrefs에 현재 선택된 프로필 이름 저장 (선택 사항)
            PlayerPrefs.SetString("CurrentProfileName", selectedProfile.profileName);
            PlayerPrefs.Save();
        }
        else
        {
            Debug.LogWarning("Applied Profile Image가 Inspector에 연결되지 않았습니다!");
        }
    }
    //프로필 열기
    public void OpenPanel()
    {
        if (profilePanel != null)
        {
            profilePanel.SetActive(true);
            Debug.Log("프로필 설정 패널 열림.");
        }
    }

    // 프로필 설정 패널 닫기
    public void ClosePanel()
    {
        if (profilePanel != null)
        {
            profilePanel.SetActive(false);
            Debug.Log("프로필 설정 패널 닫힘.");
        }
    }
    private void SaveProfileSelectionToFirestore(string profileName)
    {
        // 사용자 문서 (users/{nickname})에 '현재 사용 프로필 이름' 기록
        DocumentReference userDocRef = db.Collection("users").Document(currentPlayerNickname);

        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "currentProfileName", profileName },
            { "lastProfileSelectionTime", FieldValue.ServerTimestamp }
        };

        // 기존 필드 유지하며 병합 (MergeAll)
        userDocRef.SetAsync(userData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                Debug.Log($"[Firestore] 사용자 ({currentPlayerNickname}) 프로필 이름 업데이트 성공: {profileName}");
            }
            else if (task.IsFaulted)
            {
                Debug.LogError($"[Firestore] 사용자 프로필 업데이트 실패: {task.Exception}");
            }
        });

        // 통계 전용 컬렉션에 기록합니다. (컬렉션 이름은 ProfileStats)
        DocumentReference statsDocRef = db.Collection("ProfileStats").Document(profileName);

        Dictionary<string, object> statsUpdate = new Dictionary<string, object>
        {
            { "selectionCount", FieldValue.Increment(1) } // 선택 횟수 1 증가
        };

        statsDocRef.SetAsync(statsUpdate, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted)
            {
                Debug.Log($"[Firestore] 프로필 통계 ({profileName}) 선택 횟수 1 증가 성공.");
            }
            else if (task.IsFaulted)
            {
                Debug.LogError($"[Firestore] 프로필 통계 업데이트 실패: {task.Exception}");
            }
        });
    }
}