using UnityEngine;
using UnityEngine.UI;

public class ProfileImageManager : MonoBehaviour
{
    private const string KEY = "ProfileAvatarIndex";

    public Image profileImage;            // 오른쪽 프로필 이미지
    public GameObject avatarPickerPanel;  // 썸네일들이 들어있는 패널

    public Sprite[] avatarOptions;        // 썸네일과 동일한 스프라이트 목록
    public bool wireButtonsAutomatically = true;

    void Awake()
    {
        // 저장된 아바타 인덱스 로드
        int saved = PlayerPrefs.GetInt(KEY, -1);
        if (saved >= 0 && avatarOptions != null && saved < avatarOptions.Length)
        {
            profileImage.sprite = avatarOptions[saved];
        }

        if (avatarPickerPanel != null)
            avatarPickerPanel.SetActive(false);

        // 썸네일 버튼들을 자동으로 찾아 onClick 연결 (원하면 끄기)
        if (wireButtonsAutomatically && avatarPickerPanel != null)
        {
            int i = 0;
            foreach (Button btn in avatarPickerPanel.GetComponentsInChildren<Button>(true))
            {
                int idx = i; // 클로저 캡쳐 방지
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectAvatarByIndex(idx));
                i++;
            }
        }
    }

    // 프로필 이미지를 눌렀을 때 호출
    public void OpenPicker()
    {
        if (avatarPickerPanel != null)
            avatarPickerPanel.SetActive(true);
    }

    public void ClosePicker()
    {
        if (avatarPickerPanel != null)
            avatarPickerPanel.SetActive(false);
    }

    // 인덱스로 선택 (자동 배선 쓰는 경우)
    public void SelectAvatarByIndex(int index)
    {
        if (avatarOptions == null || index < 0 || index >= avatarOptions.Length) return;

        profileImage.sprite = avatarOptions[index];
        PlayerPrefs.SetInt(KEY, index);
        PlayerPrefs.Save();

        ClosePicker();
    }

    // 썸네일 버튼에 직접 스프라이트를 넘기고 싶을 때 쓸 수 있는 오버로드
    public void SelectAvatarBySprite(Sprite sprite)
    {
        if (sprite == null) return;

        profileImage.sprite = sprite;

        // 인덱스도 저장하고 싶으면 avatarOptions에서 찾기
        int idx = (avatarOptions != null) ? System.Array.IndexOf(avatarOptions, sprite) : -1;
        if (idx >= 0)
        {
            PlayerPrefs.SetInt(KEY, idx);
            PlayerPrefs.Save();
        }

        ClosePicker();
    }
}