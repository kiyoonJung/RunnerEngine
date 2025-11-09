using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

public class Move : MonoBehaviour
{
    //MakePipe.cs에서 접근할 수 있도록 public으로 변경하겠습니다
    public static readonly float INITIAL_SPEED = 3f;
    // UI를 활성화 할 속도 기준(속도이펙트)
    private static readonly float ACTIVATION_SPEED = 10f;
    // 속도에 따른 캐릭터 이미지 변경 
    [Tooltip("캐릭터가 6.9f 이상일 때 사용할 스프라이트")]
    public Sprite firstspeedimage;
    [Tooltip("캐릭터가 10f 이상일 때 사용할 스프라이트")]
    public Sprite sceondspeedimage;

    private static SpriteRenderer playerSpriteRenderer;
    private static Sprite baseSprite; // 기본 스프라이트 저장

    // 색상 변경 관리 및 변수 설정 
    private static readonly float COLOR_CHANGE_STEP = 5f;
    // 속도 단계별로 적용할 색상 배열 (원하는 색상으로 설정 가능)
    private static readonly Color[] SPEED_COLORS = new Color[]
    {
        Color.red,       // 4f ~ 5.9f
        Color.magenta,   // 6f ~ 7.9f
        Color.yellow,    // 8f ~ 9.9f
        Color.cyan       // 10f ~ 11.9f (���� ��ȯ)
    };

    private static int currentColorIndex = 0;

    // -------------------------------------

    // 현재 속도: 모든 오브젝트 인스턴스가 하나의 speed 값을 공유하도록 static으로 설정하겠습니다.
    public static float speed = INITIAL_SPEED;
    // UI 표시 상태 및 변수
    private static GameObject speedIndicatorUI;
    private static Image speedIndicatorImage;
    private static bool uiShown = false;

    // 씬에 있는 모든 'SyncAnimationToGameSpeed' 스크립트를 담아둘 리스트
    private static List<SyncAnimationToGameSpeed> syncedAnimators = new List<SyncAnimationToGameSpeed>();


    // 비활성화된 오브젝트를 포함하여 태그로 찾는 유틸리티 함수
    private static GameObject FindInactiveObjectWithTag(string tag)
    {
        // FindObjectsOfTypeAll은 비활성화된 오브젝트도 찾을 수 있습니다.
        return Resources.FindObjectsOfTypeAll<GameObject>()
               .FirstOrDefault(go => go.tag == tag);
    }

    void Start()
    {
        // 플레이어 스프라이트 초기화
        if (playerSpriteRenderer == null)
        {
            // Player 태그를 가진 오브젝트를 찾아야 합니다. (씬에 Player 태그를 가진 오브젝트가 있다고 가정)
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                playerSpriteRenderer = player.GetComponent<SpriteRenderer>();
                if (playerSpriteRenderer != null)
                {
                    baseSprite = playerSpriteRenderer.sprite;
                }
                else
                {
                    Debug.LogError("Error: Player object found, but SpriteRenderer component is missing!");
                }
            }
            else
            {
                Debug.LogError("Error: Player GameObject with Tag 'Player' not found. Cannot control sprite.");
            }
        }

        // 시작시 이펙트 초기화
        if (speedIndicatorUI == null)
        {
            speedIndicatorUI = FindInactiveObjectWithTag("SpeedIndicator");
            if (speedIndicatorUI != null)
            {
                speedIndicatorImage = speedIndicatorUI.GetComponent<Image>();
                speedIndicatorUI.SetActive(false);
            }
            else
            {
                Debug.LogError("Error: UI GameObject with Tag 'SpeedIndicator' not found. Please ensure the UI element has the correct Tag in the Inspector.");
            }
        }

        // 만약 시작하자마자 속도가 조건을 만족했을때
        if (speed >= ACTIVATION_SPEED && speedIndicatorUI != null)
        {
            speedIndicatorUI.SetActive(true);
            uiShown = true;
            UpdateColorBasedOnSpeed();
        }
        // 초기화 시 스프라이트 상태 업데이트
        UpdatePlayerSprite();
    }

    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;
    }
    // 속도에 따른 표정변화
    public void UpdatePlayerSprite()
    {
        if (BirdJump.IsInvincible || BirdJump.IsGameReallyOver) return;

        if (playerSpriteRenderer == null) return;
        // 10f 이상: 35콤보입니다.
        if (speed >= 10f)
        {
            playerSpriteRenderer.sprite = sceondspeedimage;
        }
        // 6.9f 이상 10f 미만: 20콤보입니다.
        else if (speed >= 6.9f)
        {
            playerSpriteRenderer.sprite = firstspeedimage;
        }
        // 7f 미만: 기본 스프라이트
        else
        {
            // 현재 스프라이트가 기본 스프라이트가 아닐 경우만 변경
            if (playerSpriteRenderer.sprite != baseSprite)
            {
                playerSpriteRenderer.sprite = baseSprite;
            }
        }
    }

    // 속도에 따른 이펙트 출력(ui임)
    private static void UpdateColorBasedOnSpeed()
    {
        if (speedIndicatorImage == null || !uiShown) return;
        // ACTIVATION_SPEED 미만이면 색 업데이트
        if (speed < ACTIVATION_SPEED) return;
        int newIndex = Mathf.FloorToInt((speed - ACTIVATION_SPEED) / COLOR_CHANGE_STEP);
        //배열 크기 넘어가지 않게 해주는 연산
        int colorArrayLength = SPEED_COLORS.Length;
        int targetColorIndex = newIndex % colorArrayLength;


        // 현재 인덱스랑 다르면 색 바꾸기
        if (targetColorIndex != currentColorIndex)
        {
            currentColorIndex = targetColorIndex;
            speedIndicatorImage.color = SPEED_COLORS[currentColorIndex];
            Debug.Log($"Speed Color Changed to Index: {currentColorIndex}, Color: {SPEED_COLORS[currentColorIndex]}");
        }
    }

    // --- 애니메이터를 리스트에 등록하는 함수 ---
    public static void RegisterAnimator(SyncAnimationToGameSpeed animator)
    {
        if (!syncedAnimators.Contains(animator))
        {
            syncedAnimators.Add(animator);
            // 등록될 때 현재 속도에 맞게 바로 업데이트
            animator.UpdateAnimationSpeed(speed, INITIAL_SPEED); 
        }
    }

    // --- 애니메이터를 리스트에서 제거하는 함수 ---
    public static void UnregisterAnimator(SyncAnimationToGameSpeed animator)
    {
        if (syncedAnimators.Contains(animator))
        {
            syncedAnimators.Remove(animator);
        }
    }

    public static void IncreaseSpeed(float increaseAmount)
    {
        // 속도 증가 시 스프라이트 업데이트
        Move instance = FindAnyObjectByType<Move>();
        speed += increaseAmount;
        if (speed >= ACTIVATION_SPEED && !uiShown)
        {
            if (speedIndicatorUI != null)
            {
                speedIndicatorUI.SetActive(true);
                uiShown = true;
                UpdateColorBasedOnSpeed();
                Debug.Log($"Speed ({ACTIVATION_SPEED}f) reached! Indicator UI displayed.");
            }
        }
        if (uiShown)
        {
            UpdateColorBasedOnSpeed();
        }
        // --- 모든 애니메이터 속도 업데이트 ---
        foreach (var anim in syncedAnimators)
        {
            if (anim != null)
            {
                anim.UpdateAnimationSpeed(speed, INITIAL_SPEED);
            }
        }
        if (instance != null)
        {
            instance.UpdatePlayerSprite();
        }
        Debug.Log("Pipe speed increased to: " + speed);
    }
    public static void ResetSpeed()
    {
        speed = INITIAL_SPEED;
        if (speedIndicatorUI != null && uiShown)
        {
            speedIndicatorUI.SetActive(false);
            uiShown = false;
            currentColorIndex = 0;
        }

        // --- 모든 애니메이터 속도 리셋 ---
        foreach (var anim in syncedAnimators)
        {
            if (anim != null)
            {
                // speed가 INITIAL_SPEED와 같으므로 1배속으로 리셋됨
                anim.UpdateAnimationSpeed(speed, INITIAL_SPEED);
            }
        }
        
        Move instance = FindAnyObjectByType<Move>();
        if (instance != null)
        {
            instance.UpdatePlayerSprite();
        }
        Debug.Log("Pipe speed reset to 3f");
    }
}