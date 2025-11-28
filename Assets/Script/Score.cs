using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; 
public class Score : MonoBehaviour
{
    public static int score = 0;
    public static int bestScore = 0;

    [Tooltip("숫자 0-9 스프라이트 (number_0 ~ number_9 순서대로 연결)")]
    public Sprite[] numberSprites;
    
    [Tooltip("미터(m)를 표시할 스프라이트 (number_10)")]
    public Sprite mSprite; // 'm'을 위한 전용 변수

    [Header("UI 이미지 연결")]
    [Tooltip("점수를 표시할 UI 이미지들 (예: 100의 자리, 10의 자리, 1의 자리 순)")]
    public Image[] digitImages;

    [Tooltip("미터(m)를 표시할 UI 이미지")]
    public Image mImage; // 'm' 이미지를 위한 전용 변수

    [Header("스코어 이펙트 설정")]
    [Tooltip("이펙트를 적용할 대상 (점수 이미지들의 부모 오브젝트). 비워두면 이 스크립트가 붙은 객체가 움직입니다.")]
    public Transform scoreContainer;

    [Tooltip("몇 점마다 이펙트를 줄 것인가? (예: 5점)")]
    public int effectInterval = 5;

    [Tooltip("점수가 커지는 배율 (예: 1.5배)")]
    public float scaleFactor = 1.5f;

    [Tooltip("이펙트 지속 시간")]
    public float effectDuration = 0.2f;

    [Tooltip("점수 단계별 색상 목록 (예: 흰색 -> 노랑 -> 주황 -> 빨강...)")]
    public Color[] comboColors;

    [Tooltip("이펙트 발동 시 재생할 효과음 (선택 사항)")]
    public AudioClip milestoneSound;
    private AudioSource audioSource;

    [Header("콤보 이미지 팝업")]
    [Tooltip("오른쪽 상단에 띄울 이미지 컴포넌트")]
    public Image comboPopupImage;

    [Tooltip("콤보 달성 시 보여줄 스프라이트 목록")]
    public Sprite[] comboSprites;

    [Tooltip("팝업 지속 시간")]
    public float popupDuration = 1.0f;

    private int lastDisplayedScore = -1; // 점수 변경을 감지하기 위한 변수
    private Vector3 originalScale; // 원래 크기 저장용
    private Quaternion originalRotation; // 원래 회전값 저장
    private Color currentColor = Color.white; // 현재 적용된 색상
    private Vector3 popupOriginalScale;
    // ---

    void Awake()
    {
        bestScore = PlayerPrefs.GetInt("BestScore", 0);

        // 오디오 소스 설정
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        score = 0;

        // 'm' 이미지는 게임 시작 시 한 번만 설정하고 켜둡니다.
        if (mImage != null && mSprite != null)
        {
            mImage.sprite = mSprite;
            mImage.enabled = true;
        }

        // 이펙트 대상이 연결 안 되어 있으면 자기 자신을 대상으로 설정
        if (scoreContainer == null) scoreContainer = this.transform;

        // 원래 크기 저장
        originalScale = scoreContainer.localScale;
        originalRotation = scoreContainer.localRotation;

        // 시작 색상은 배열의 첫 번째 색이나 흰색으로 초기화
        if (comboColors.Length > 0) currentColor = comboColors[0];
        else currentColor = Color.white;

        if (comboPopupImage != null)
        {
            popupOriginalScale = comboPopupImage.transform.localScale;
            comboPopupImage.gameObject.SetActive(false);
        }

        // 게임 시작 시 "0"으로 표시되도록 UI 업데이트
        UpdateScoreDisplay(); 
        lastDisplayedScore = 0;
    }

    // Update는 점수 변경을 감지하는 역할만 합니다.
    void Update()
    {
        // 텍스트 업데이트 대신, 점수가 변경될 때만 이미지 업데이트를 호출
        if (Score.score != lastDisplayedScore)
        {
            UpdateScoreDisplay();

            // [추가 로직] 점수가 올랐고, 0점이 아니며, 설정한 간격(5점/10점)의 배수일 때
            if (Score.score > lastDisplayedScore && Score.score > 0 && Score.score % effectInterval == 0)
            {
                // 콤보 색상 변경 (단계별로 착착 바뀜)
                ChangeComboColor();

                // 이펙트 실행
                StartCoroutine(PlayScoreEffect());
                StartCoroutine(PlayComboPopup());
            }
            lastDisplayedScore = Score.score;
        }
    }

    // 콤보 색상 변경 로직
    void ChangeComboColor()
    {
        // 100점(예시) 이상이면 무지개색 모드
        if (Score.score >= 150)
        {
            // 시간(Time.time)에 따라 색상이 계속 변함 (무지개)
            currentColor = Color.HSVToRGB(Mathf.PingPong(Time.time * 0.5f, 1f), 1f, 1f);
            ApplyColorToImages();
            return;
        }

        if (comboColors == null || comboColors.Length == 0) return;

        // 현재 점수를 구간으로 나눠서 색상 인덱스 결정
        // 예: 5점=1단계, 10점=2단계... (배열 길이 넘으면 순환)
        int colorIndex = (Score.score / effectInterval) % comboColors.Length;

        currentColor = comboColors[colorIndex];

        // 즉시 색상 적용
        ApplyColorToImages();
    }

    // 모든 숫자 이미지에 현재 색상 적용
    void ApplyColorToImages()
    {
        foreach (Image img in digitImages)
        {
            if (img != null) img.color = currentColor;
        }
        if (mImage != null) mImage.color = currentColor;
    }

    // 이펙트 코루틴: 커졌다가 작아짐 + 소리 재생
    IEnumerator PlayScoreEffect()
    {
        // 1. 소리 재생
        if (milestoneSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(milestoneSound);
        }

        // 살짝 회전시킬 랜덤 각도 (-15도 ~ 15도)
        float randomZ = Random.Range(-15f, 15f);
        Quaternion targetRotation = Quaternion.Euler(0, 0, randomZ);

        // 2. 크기 키우기 (커짐)
        float elapsed = 0f;
        while (elapsed < effectDuration / 2)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (effectDuration / 2);
            // Lerp를 사용하여 부드럽게 키움
            scoreContainer.localScale = Vector3.Lerp(originalScale, originalScale * scaleFactor, t);
            scoreContainer.localRotation = Quaternion.Lerp(originalRotation, targetRotation, t);
            yield return null;
        }

        // 3. 크기 줄이기 (원상복구)
        elapsed = 0f;
        while (elapsed < effectDuration / 2)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (effectDuration / 2);
            // Lerp를 사용하여 부드럽게 줄임
            scoreContainer.localScale = Vector3.Lerp(originalScale * scaleFactor, originalScale, t);
            scoreContainer.localRotation = Quaternion.Lerp(targetRotation, originalRotation, t);
            yield return null;
        }

        // 확실하게 원래 크기로 고정
        scoreContainer.localScale = originalScale;
        scoreContainer.localRotation = originalRotation;
    }

    IEnumerator PlayComboPopup()
    {
        if (comboPopupImage == null || comboSprites.Length == 0) yield break;

        // 1. 스프라이트 랜덤 선택 (또는 점수 단계별 선택 가능)
        // 여기서는 랜덤하게 골라서 다양함을 줍니다.
        int randomIndex = Random.Range(0, comboSprites.Length);
        comboPopupImage.sprite = comboSprites[randomIndex];

        comboPopupImage.transform.localRotation = Quaternion.identity; // 회전 0도
        comboPopupImage.transform.localScale = popupOriginalScale;     // 원본 크기

        // 3. 켜기 (즉시 등장)
        comboPopupImage.gameObject.SetActive(true);

        // 4. 대기 (보여주는 시간)
        yield return new WaitForSeconds(popupDuration);

        // 5. 끄기 (즉시 사라짐)
        comboPopupImage.gameObject.SetActive(false);
    }

    // 점수를 기반으로 숫자 이미지들을 업데이트하는 함수
    void UpdateScoreDisplay()
    {
        // 1. 현재 점수를 문자열로 변환 (예: 12)
        string scoreString = Score.score.ToString();
        int scoreLength = scoreString.Length;
        int numSlots = digitImages.Length; // 점수를 표시할 칸의 수 (예: 3칸)

        // 2. 모든 숫자 이미지 칸(digitImages)을 순회
        for (int i = 0; i < numSlots; i++)
        {
            // 3. 점수를 오른쪽 정렬하기 위한 인덱스 계산
            // 예: 점수 "12", 슬롯 3개 ("_12")
            // i=0 (첫번째 칸): charIndex = 2 - 3 + 0 = -1 (패딩)
            // i=1 (두번째 칸): charIndex = 2 - 3 + 1 =  0 (숫자 '1')
            // i=2 (세번째 칸): charIndex = 2 - 3 + 2 =  1 (숫자 '2')
            int charIndex = scoreLength - numSlots + i;

            if (charIndex < 0 || charIndex >= scoreLength)
            {
                // 4. 점수보다 앞자리(패딩)는 이미지를 끈다.
                // (만약 0으로 채우고 싶다면: digitImages[i].sprite = numberSprites[0]; digitImages[i].enabled = true;)
                digitImages[i].enabled = false;
            }
            else
            {
                // 5. 이 칸은 숫자에 해당하므로 이미지를 켠다.
                digitImages[i].enabled = true;
                // [중요] 이미지가 켜질 때 현재 콤보 색상을 유지하도록 적용
                digitImages[i].color = currentColor;

                // 6. 해당 자리의 숫자 문자를 가져옴 (예: '1')
                char digitChar = scoreString[charIndex];
                
                // 7. 문자 '1'을 숫자 1로 변환
                int digit = digitChar - '0';
                
                // 8. 올바른 스프라이트를 할당
                if (numberSprites != null && digit >= 0 && digit < numberSprites.Length)
                {
                    digitImages[i].sprite = numberSprites[digit];
                }
            }
        }
        // m 이미지도 색상 유지
        if (mImage != null) mImage.color = currentColor;
    }
}