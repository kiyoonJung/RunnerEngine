using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro 사용 필수
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class AutoIntroDialogueManager : MonoBehaviour
{
    // 컷신 하나에 대한 정보 (그림 + 대사)를 담는 구조체
    [System.Serializable]
    public struct IntroCutscene
    {
        public Sprite image;      // 보여줄 그림
        [TextArea(2, 3)]
        public string dialogue;   // 보여줄 대사
    }

    [Header("설정")]
    public List<IntroCutscene> cutsceneSequence; // 순서대로 등록할 리스트
    public string nextSceneName = "LevelSelect"; // 다음 씬 이름
    public float cutDuration = 3.0f; // 한 장면당 머무르는 시간
    public float fadeDuration = 0.5f; // 페이드 속도

    [Header("UI 연결")]
    public Image displayImage;        // 그림 보여줄 이미지
    public TextMeshProUGUI displayText; // 대사 보여줄 텍스트
    public CanvasGroup uiCanvasGroup; // 페이드 효과 대상 (Canvas에 붙어있는 것)

    void Start()
    {
        // 시작 시 투명하게 초기화 후 시퀀스 시작
        uiCanvasGroup.alpha = 0f;
        StartCoroutine(PlayIntroSequence());
    }

    IEnumerator PlayIntroSequence()
    {
        // 리스트에 등록된 모든 컷신을 순서대로 재생
        for (int i = 0; i < cutsceneSequence.Count; i++)
        {
            // 1. 내용(그림, 대사) 교체
            SetupCutscene(i);

            // 2. 페이드 인 (점점 나타남)
            yield return StartCoroutine(Fade(0f, 1f));

            // 3. 지정된 시간만큼 대기 (감상 시간)
            yield return new WaitForSeconds(cutDuration);

            // 4. 페이드 아웃 (점점 사라짐)
            yield return StartCoroutine(Fade(1f, 0f));

            // (옵션) 장면 사이에 약간의 검은 화면 대기 시간
            yield return new WaitForSeconds(0.2f);
        }

        // 모든 시퀀스가 끝나면 다음 씬 로드
        Debug.Log("인트로 종료. 다음 씬으로 이동.");
        SceneManager.LoadScene(nextSceneName);
    }

    // 현재 인덱스에 맞는 그림과 대사를 UI에 세팅하는 함수
    void SetupCutscene(int index)
    {
        if (index < cutsceneSequence.Count)
        {
            if (displayImage != null)
                displayImage.sprite = cutsceneSequence[index].image;

            if (displayText != null)
                displayText.text = cutsceneSequence[index].dialogue;
        }
    }

    // 페이드 효과를 처리하는 코루틴 (startAlpha -> endAlpha)
    IEnumerator Fade(float startAlpha, float endAlpha)
    {
        float timer = 0f;
        uiCanvasGroup.alpha = startAlpha;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            uiCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timer / fadeDuration);
            yield return null;
        }
        uiCanvasGroup.alpha = endAlpha;
    }
}