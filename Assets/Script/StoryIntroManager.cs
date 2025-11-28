using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class FinalIntroManager : MonoBehaviour
{
    [System.Serializable]
    public struct IntroCutscene
    {
        public Sprite image;
        [TextArea(2, 3)]
        public string dialogue;
        public AudioClip sfx;
        public bool useScreenShake;
    }

    [Header("컷신 설정")]
    public List<IntroCutscene> cutsceneSequence;
    public string nextSceneName = "main scene";
    public float cutDuration = 3.0f;
    public float fadeDuration = 0.5f;

    [Header("둥실둥실 효과 설정")]
    public bool enableBobbing = true;
    public float bobSpeed = 2f;
    public float bobHeight = 10f;

    // [핵심 수정 1] 둥실둥실 움직일 대상을 따로 지정할 변수
    public Transform bobbingTarget;
    private Vector3 targetOriginalPos;

    [Header("Screen Shake 설정")]
    public Transform cameraTransform;
    public float shakeDuration = 0.5f;
    public float shakeMagnitude = 0.2f;
    private Vector3 cameraOriginalPos;

    [Header("UI 연결")]
    public Image displayImage; // 이미지를 교체할 대상 (CutsceneImage)
    public TextMeshProUGUI displayText;
    public CanvasGroup contentCanvasGroup;

    [Header("사운드 연결")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    private bool isPlaying = false;
    private int currentSfxIndex = -1;
    private AsyncOperation asyncLoad;

    void Start()
    {
        if (cameraTransform != null) cameraOriginalPos = cameraTransform.localPosition;

        // [핵심 수정 2] 그림이 아니라 '움직일 대상(ImageMask)'의 위치를 저장
        if (bobbingTarget != null)
        {
            targetOriginalPos = bobbingTarget.localPosition;
        }
        // 만약 bobbingTarget을 연결 안 했다면, 자동으로 displayImage를 타겟으로 잡음 (안전장치)
        else if (displayImage != null)
        {
            bobbingTarget = displayImage.transform;
            targetOriginalPos = bobbingTarget.localPosition;
        }

        if (contentCanvasGroup != null) contentCanvasGroup.alpha = 0f;

        StartCoroutine(PreloadNextScene());

        if (!isPlaying)
        {
            StartCoroutine(PlayIntroSequence());
        }
    }

    IEnumerator PreloadNextScene()
    {
        asyncLoad = SceneManager.LoadSceneAsync(nextSceneName);
        asyncLoad.allowSceneActivation = false;
        yield return null;
    }

    void Update()
    {
        // [핵심 수정 3] bobbingTarget(ImageMask)을 움직임
        if (enableBobbing && bobbingTarget != null)
        {
            float newY = targetOriginalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            bobbingTarget.localPosition = new Vector3(targetOriginalPos.x, newY, targetOriginalPos.z);
        }
    }

    IEnumerator PlayIntroSequence()
    {
        isPlaying = true;

        for (int i = 0; i < cutsceneSequence.Count; i++)
        {
            currentSfxIndex = -1;
            SetupCutscene(i);

            if (cutsceneSequence[i].useScreenShake)
            {
                StartCoroutine(ShakeCamera());
            }

            yield return StartCoroutine(Fade(0f, 1f));

            float timer = 0f;
            while (timer < cutDuration)
            {
                timer += Time.deltaTime;
                if (Input.GetMouseButtonDown(0))
                {
                    break;
                }
                yield return null;
            }

            yield return StartCoroutine(Fade(1f, 0f));
            yield return new WaitForSeconds(0.2f);
        }

        Debug.Log("인트로 종료. 씬 이동.");

        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }

        if (contentCanvasGroup != null) contentCanvasGroup.alpha = 0f;
        asyncLoad.allowSceneActivation = true;
    }

    void SetupCutscene(int index)
    {
        if (index < cutsceneSequence.Count)
        {
            if (displayImage != null) displayImage.sprite = cutsceneSequence[index].image;
            if (displayText != null) displayText.text = cutsceneSequence[index].dialogue;

            if (sfxSource != null && cutsceneSequence[index].sfx != null && currentSfxIndex != index)
            {
                sfxSource.Stop();
                sfxSource.clip = cutsceneSequence[index].sfx;
                sfxSource.Play();
                currentSfxIndex = index;
            }
        }
    }

    IEnumerator ShakeCamera()
    {
        float elapsed = 0.0f;
        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;
            cameraTransform.localPosition = new Vector3(cameraOriginalPos.x + x, cameraOriginalPos.y + y, cameraOriginalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        cameraTransform.localPosition = cameraOriginalPos;
    }

    IEnumerator Fade(float startAlpha, float endAlpha)
    {
        if (contentCanvasGroup == null) yield break;

        float timer = 0f;
        contentCanvasGroup.alpha = startAlpha;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            contentCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timer / fadeDuration);
            yield return null;
        }
        contentCanvasGroup.alpha = endAlpha;
    }
}