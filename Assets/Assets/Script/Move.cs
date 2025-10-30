//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using System.Linq;

//public class Move : MonoBehaviour
//{
//    // static으로 선언하여 모든 인스턴스가 하나의 speed 값을 공유하도록 합니다.
//    public static float speed = 3f;
//    // speed 효과를 활성화할 속도 기준
//    private static readonly float ACTIVATION_SPEED = 4f;
//    // UI 참조 및 상태 변수
//    private static GameObject speedIndicatorUI; // 특정 속도 도달 시 표시할 UI 오브젝트
//    private static bool uiShown = false; // UI가 이미 표시되었는지 확인하는 플래그


//    // 비활성화된 오브젝트를 포함하여 태그로 찾는 헬퍼 함수
//    private static GameObject FindInactiveObjectWithTag(string tag)
//    {
//        // 씬의 모든 Transform 컴포넌트(비활성 포함)를 가져와서 태그를 확인합니다.
//        // 이는 비활성화된 Canvas 내부의 자식 오브젝트를 찾기 위한 일반적인 방법입니다.
//        return Resources.FindObjectsOfTypeAll<GameObject>()
//               .FirstOrDefault(go => go.tag == tag);
//    }
//    void Start()
//    {
//        // UI 요소를 한 번만 찾고 초기화합니다.
//        if (speedIndicatorUI == null)
//        {
//            // 씬에서 "SpeedIndicator" 태그가 붙은 UI GameObject를 찾습니다.
//            speedIndicatorUI = FindInactiveObjectWithTag("SpeedIndicator");

//            if (speedIndicatorUI != null)
//            {
//                // 시작 시 UI를 숨깁니다.
//                speedIndicatorUI.SetActive(false);
//            }
//            else
//            {
//                // UI 오브젝트를 찾지 못했을 경우 명확한 에러 메시지를 출력합니다.
//                Debug.LogError("Error: UI GameObject with Tag 'SpeedIndicator' not found. Please ensure the UI element has the correct Tag in the Inspector.");
//            }
//        }
//    }

//    // Update is called once per frame
//    void Update()
//    {
//        // static speed를 사용하여 이동
//        transform.position += Vector3.left * speed * Time.deltaTime;
//    }

//    /// 외부 스크립트에서 파이프의 이동 속도를 증가시키는 정적 함수입니다.
//    /// <param name="increaseAmount">증가시킬 속도 값</param>
//    public static void IncreaseSpeed(float increaseAmount)
//    {
//        speed += increaseAmount;
//        // 디버그 용: 속도가 증가했음을 콘솔에 표시
//        Debug.Log("Pipe speed increased to: " + speed);
//        // 속도가 4f 이상에 도달했고, 아직 UI가 표시되지 않았다면 표시합니다.
//        if (speed >= ACTIVATION_SPEED && !uiShown)
//        {
//            if (speedIndicatorUI != null)   
//            {
//                speedIndicatorUI.SetActive(true);
//                uiShown = true;
//                Debug.Log("Speed (10f) reached! Indicator UI displayed.");
//            }
//        }
//    }

//    public static void ResetSpeed()
//    {
//        speed = 3f;
//        // 디버그 용: 리셋
//        Debug.Log("Pipe speed reset");
//        // --- 속도 리셋 시 UI 숨김 로직 ---
//        if (speedIndicatorUI != null && uiShown)
//        {
//            speedIndicatorUI.SetActive(false);
//            uiShown = false;
//        }
//    }
//}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // Image 컴포넌트를 사용하기 위해 추가
using System.Linq;

public class Move : MonoBehaviour
{
    private static readonly float INITIAL_SPEED = 3f;
    // UI를 활성화할 속도 기준 (4f부터 시작)
    private static readonly float ACTIVATION_SPEED = 10f;

    // --- 색상 변경 관련 상수 및 변수 ---
    // 속도 단계가 이 값(2f) 증가할 때마다 색상이 변경됩니다.
    private static readonly float COLOR_CHANGE_STEP = 5f;

    // 속도 단계별로 적용할 색상 배열 (원하는 색상으로 변경 가능)
    private static readonly Color[] SPEED_COLORS = new Color[]
    {
        Color.red,       // 4f ~ 5.9f
        Color.magenta,   // 6f ~ 7.9f
        Color.yellow,    // 8f ~ 9.9f
        Color.cyan       // 10f ~ 11.9f (이후 순환)
    };
    private static int currentColorIndex = 0; // 현재 적용된 색상 인덱스
    // -------------------------------------

    // 정적 변수: 모든 파이프 인스턴스가 하나의 speed 값을 공유하도록 합니다.
    public static float speed = INITIAL_SPEED;

    // UI 참조 및 상태 변수
    private static GameObject speedIndicatorUI;
    private static Image speedIndicatorImage; // 색상 조작을 위한 Image 컴포넌트 참조
    private static bool uiShown = false;

    // 비활성화된 오브젝트를 포함하여 태그로 찾는 헬퍼 함수
    private static GameObject FindInactiveObjectWithTag(string tag)
    {
        // FindObjectsOfTypeAll은 비활성화된 오브젝트도 찾을 수 있지만,
        // UnityEngine.Resources 네임스페이스에 의존합니다.
        return Resources.FindObjectsOfTypeAll<GameObject>()
               .FirstOrDefault(go => go.tag == tag);
    }

    void Start()
    {
        // UI 요소를 한 번만 찾고 초기화합니다.
        if (speedIndicatorUI == null)
        {
            speedIndicatorUI = FindInactiveObjectWithTag("SpeedIndicator");

            if (speedIndicatorUI != null)
            {
                // Image 컴포넌트 참조 획득
                speedIndicatorImage = speedIndicatorUI.GetComponent<Image>();

                // 시작 시 UI를 숨깁니다.
                speedIndicatorUI.SetActive(false);
            }
            else
            {
                Debug.LogError("Error: UI GameObject with Tag 'SpeedIndicator' not found. Please ensure the UI element has the correct Tag in the Inspector.");
            }
        }

        // 정적 변수는 한 번만 초기화되므로, 이미 ACTIVATION_SPEED를 넘었을 경우 상태를 동기화합니다.
        if (speed >= ACTIVATION_SPEED && speedIndicatorUI != null)
        {
            speedIndicatorUI.SetActive(true);
            uiShown = true;
            // 시작 시 이미 ACTIVATION_SPEED를 넘었을 경우 색상 적용
            UpdateColorBasedOnSpeed();
        }
    }

    // Update는 프레임당 한 번 호출됩니다.
    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;
    }

    /// <summary>
    /// 속도 단계에 따라 UI 이미지의 색상을 업데이트합니다.
    /// </summary>
    private static void UpdateColorBasedOnSpeed()
    {
        if (speedIndicatorImage == null || !uiShown) return;

        // ACTIVATION_SPEED (4f) 미만이면 색상 변경 불필요
        if (speed < ACTIVATION_SPEED) return;

        // 4f를 기준으로 2f 단위로 인덱스를 계산합니다.
        // 예시: (4.0f - 4f) / 2f = 0, (6.0f - 4f) / 2f = 1
        int newIndex = Mathf.FloorToInt((speed - ACTIVATION_SPEED) / COLOR_CHANGE_STEP);

        // 배열 크기를 벗어나지 않도록 나머지 연산으로 순환시킵니다.
        int colorArrayLength = SPEED_COLORS.Length;
        int targetColorIndex = newIndex % colorArrayLength;

        // 색상 인덱스가 실제로 변경되었을 때만 업데이트
        if (targetColorIndex != currentColorIndex)
        {
            currentColorIndex = targetColorIndex;
            speedIndicatorImage.color = SPEED_COLORS[currentColorIndex];
            Debug.Log($"Speed Color Changed to Index: {currentColorIndex}, Color: {SPEED_COLORS[currentColorIndex]}");
        }
    }

    /// <summary>
    /// 외부 스크립트에서 파이프의 이동 속도를 증가시키는 정적 함수입니다.
    /// </summary>
    /// <param name="increaseAmount">증가시킬 속도 값</param>
    public static void IncreaseSpeed(float increaseAmount)
    {
        speed += increaseAmount;

        // --- UI 표시 로직 ---
        // 속도가 4f 이상에 도달했고, 아직 UI가 표시되지 않았다면 표시합니다.
        if (speed >= ACTIVATION_SPEED && !uiShown)
        {
            if (speedIndicatorUI != null)
            {
                speedIndicatorUI.SetActive(true);
                uiShown = true;
                // UI가 처음 표시될 때의 색상도 즉시 적용합니다.
                UpdateColorBasedOnSpeed();
                Debug.Log($"Speed ({ACTIVATION_SPEED}f) reached! Indicator UI displayed.");
            }
        }

        // 속도가 증가할 때마다 색상 업데이트 로직을 호출합니다.
        if (uiShown)
        {
            UpdateColorBasedOnSpeed();
        }
        // -----------------------------

        Debug.Log("Pipe speed increased to: " + speed);
    }

    /// <summary>
    /// 외부 스크립트에서 파이프의 이동 속도를 초기 값(3f)으로 재설정하는 정적 함수입니다.
    /// </summary>
    public static void ResetSpeed()
    {
        speed = INITIAL_SPEED;

        // --- 속도 리셋 시 UI 숨김 및 상태 초기화 로직 ---
        if (speedIndicatorUI != null && uiShown)
        {
            speedIndicatorUI.SetActive(false);
            uiShown = false;
            // 색상 인덱스도 초기화합니다.
            currentColorIndex = 0;
        }
        // ------------------------------------------

        Debug.Log("Pipe speed reset to 3f");
    }
}
