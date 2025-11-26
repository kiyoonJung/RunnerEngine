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
    
    private int lastDisplayedScore = -1; // 점수 변경을 감지하기 위한 변수
    // ---

    void Awake()
    {
        bestScore = PlayerPrefs.GetInt("BestScore", 0);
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
            lastDisplayedScore = Score.score;
        }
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

            if (charIndex < 0)
            {
                // 4. 점수보다 앞자리(패딩)는 이미지를 끈다.
                // (만약 0으로 채우고 싶다면: digitImages[i].sprite = numberSprites[0]; digitImages[i].enabled = true;)
                digitImages[i].enabled = false;
            }
            else
            {
                // 5. 이 칸은 숫자에 해당하므로 이미지를 켠다.
                digitImages[i].enabled = true;
                
                // 6. 해당 자리의 숫자 문자를 가져옴 (예: '1')
                char digitChar = scoreString[charIndex];
                
                // 7. 문자 '1'을 숫자 1로 변환
                int digit = digitChar - '0';
                
                // 8. 올바른 스프라이트를 할당
                if (digit >= 0 && digit < numberSprites.Length)
                {
                    digitImages[i].sprite = numberSprites[digit];
                }
            }
        }
    }
}