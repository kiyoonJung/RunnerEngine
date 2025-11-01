//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using System.Linq;

//public class Move : MonoBehaviour
//{
//    // static���� �����Ͽ� ��� �ν��Ͻ��� �ϳ��� speed ���� �����ϵ��� �մϴ�.
//    public static float speed = 3f;
//    // speed ȿ���� Ȱ��ȭ�� �ӵ� ����
//    private static readonly float ACTIVATION_SPEED = 4f;
//    // UI ���� �� ���� ����
//    private static GameObject speedIndicatorUI; // Ư�� �ӵ� ���� �� ǥ���� UI ������Ʈ
//    private static bool uiShown = false; // UI�� �̹� ǥ�õǾ����� Ȯ���ϴ� �÷���


//    // ��Ȱ��ȭ�� ������Ʈ�� �����Ͽ� �±׷� ã�� ���� �Լ�
//    private static GameObject FindInactiveObjectWithTag(string tag)
//    {
//        // ���� ��� Transform ������Ʈ(��Ȱ�� ����)�� �����ͼ� �±׸� Ȯ���մϴ�.
//        // �̴� ��Ȱ��ȭ�� Canvas ������ �ڽ� ������Ʈ�� ã�� ���� �Ϲ����� ����Դϴ�.
//        return Resources.FindObjectsOfTypeAll<GameObject>()
//               .FirstOrDefault(go => go.tag == tag);
//    }
//    void Start()
//    {
//        // UI ��Ҹ� �� ���� ã�� �ʱ�ȭ�մϴ�.
//        if (speedIndicatorUI == null)
//        {
//            // ������ "SpeedIndicator" �±װ� ���� UI GameObject�� ã���ϴ�.
//            speedIndicatorUI = FindInactiveObjectWithTag("SpeedIndicator");

//            if (speedIndicatorUI != null)
//            {
//                // ���� �� UI�� ����ϴ�.
//                speedIndicatorUI.SetActive(false);
//            }
//            else
//            {
//                // UI ������Ʈ�� ã�� ������ ��� ��Ȯ�� ���� �޽����� ����մϴ�.
//                Debug.LogError("Error: UI GameObject with Tag 'SpeedIndicator' not found. Please ensure the UI element has the correct Tag in the Inspector.");
//            }
//        }
//    }

//    // Update is called once per frame
//    void Update()
//    {
//        // static speed�� ����Ͽ� �̵�
//        transform.position += Vector3.left * speed * Time.deltaTime;
//    }

//    /// �ܺ� ��ũ��Ʈ���� �������� �̵� �ӵ��� ������Ű�� ���� �Լ��Դϴ�.
//    /// <param name="increaseAmount">������ų �ӵ� ��</param>
//    public static void IncreaseSpeed(float increaseAmount)
//    {
//        speed += increaseAmount;
//        // ����� ��: �ӵ��� ���������� �ֿܼ� ǥ��
//        Debug.Log("Pipe speed increased to: " + speed);
//        // �ӵ��� 4f �̻� �����߰�, ���� UI�� ǥ�õ��� �ʾҴٸ� ǥ���մϴ�.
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
//        // ����� ��: ����
//        Debug.Log("Pipe speed reset");
//        // --- �ӵ� ���� �� UI ���� ���� ---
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
using UnityEngine.UI; // Image ������Ʈ�� ����ϱ� ���� �߰�
using System.Linq;

public class Move : MonoBehaviour
{
    private static readonly float INITIAL_SPEED = 3f;
    // UI�� Ȱ��ȭ�� �ӵ� ���� (4f���� ����)
    private static readonly float ACTIVATION_SPEED = 10f;

    // --- ���� ���� ���� ��� �� ���� ---
    // �ӵ� �ܰ谡 �� ��(2f) ������ ������ ������ ����˴ϴ�.
    private static readonly float COLOR_CHANGE_STEP = 5f;

    // �ӵ� �ܰ躰�� ������ ���� �迭 (���ϴ� �������� ���� ����)
    private static readonly Color[] SPEED_COLORS = new Color[]
    {
        Color.red,       // 4f ~ 5.9f
        Color.magenta,   // 6f ~ 7.9f
        Color.yellow,    // 8f ~ 9.9f
        Color.cyan       // 10f ~ 11.9f (���� ��ȯ)
    };
    private static int currentColorIndex = 0; // ���� ����� ���� �ε���
    // -------------------------------------

    // ���� ����: ��� ������ �ν��Ͻ��� �ϳ��� speed ���� �����ϵ��� �մϴ�.
    public static float speed = INITIAL_SPEED;

    // UI ���� �� ���� ����
    private static GameObject speedIndicatorUI;
    private static Image speedIndicatorImage; // ���� ������ ���� Image ������Ʈ ����
    private static bool uiShown = false;

    // ��Ȱ��ȭ�� ������Ʈ�� �����Ͽ� �±׷� ã�� ���� �Լ�
    private static GameObject FindInactiveObjectWithTag(string tag)
    {
        // FindObjectsOfTypeAll�� ��Ȱ��ȭ�� ������Ʈ�� ã�� �� ������,
        // UnityEngine.Resources ���ӽ����̽��� �����մϴ�.
        return Resources.FindObjectsOfTypeAll<GameObject>()
               .FirstOrDefault(go => go.tag == tag);
    }

    void Start()
    {
        // UI ��Ҹ� �� ���� ã�� �ʱ�ȭ�մϴ�.
        if (speedIndicatorUI == null)
        {
            speedIndicatorUI = FindInactiveObjectWithTag("SpeedIndicator");

            if (speedIndicatorUI != null)
            {
                // Image ������Ʈ ���� ȹ��
                speedIndicatorImage = speedIndicatorUI.GetComponent<Image>();

                // ���� �� UI�� ����ϴ�.
                speedIndicatorUI.SetActive(false);
            }
            else
            {
                Debug.LogError("Error: UI GameObject with Tag 'SpeedIndicator' not found. Please ensure the UI element has the correct Tag in the Inspector.");
            }
        }

        // ���� ������ �� ���� �ʱ�ȭ�ǹǷ�, �̹� ACTIVATION_SPEED�� �Ѿ��� ��� ���¸� ����ȭ�մϴ�.
        if (speed >= ACTIVATION_SPEED && speedIndicatorUI != null)
        {
            speedIndicatorUI.SetActive(true);
            uiShown = true;
            // ���� �� �̹� ACTIVATION_SPEED�� �Ѿ��� ��� ���� ����
            UpdateColorBasedOnSpeed();
        }
    }

    // Update�� �����Ӵ� �� �� ȣ��˴ϴ�.
    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;
    }

    /// <summary>
    /// �ӵ� �ܰ迡 ���� UI �̹����� ������ ������Ʈ�մϴ�.
    /// </summary>
    private static void UpdateColorBasedOnSpeed()
    {
        if (speedIndicatorImage == null || !uiShown) return;

        // ACTIVATION_SPEED (4f) �̸��̸� ���� ���� ���ʿ�
        if (speed < ACTIVATION_SPEED) return;

        // 4f�� �������� 2f ������ �ε����� ����մϴ�.
        // ����: (4.0f - 4f) / 2f = 0, (6.0f - 4f) / 2f = 1
        int newIndex = Mathf.FloorToInt((speed - ACTIVATION_SPEED) / COLOR_CHANGE_STEP);

        // �迭 ũ�⸦ ����� �ʵ��� ������ �������� ��ȯ��ŵ�ϴ�.
        int colorArrayLength = SPEED_COLORS.Length;
        int targetColorIndex = newIndex % colorArrayLength;

        // ���� �ε����� ������ ����Ǿ��� ���� ������Ʈ
        if (targetColorIndex != currentColorIndex)
        {
            currentColorIndex = targetColorIndex;
            speedIndicatorImage.color = SPEED_COLORS[currentColorIndex];
            Debug.Log($"Speed Color Changed to Index: {currentColorIndex}, Color: {SPEED_COLORS[currentColorIndex]}");
        }
    }

    /// <summary>
    /// �ܺ� ��ũ��Ʈ���� �������� �̵� �ӵ��� ������Ű�� ���� �Լ��Դϴ�.
    /// </summary>
    /// <param name="increaseAmount">������ų �ӵ� ��</param>
    public static void IncreaseSpeed(float increaseAmount)
    {
        speed += increaseAmount;

        // --- UI ǥ�� ���� ---
        // �ӵ��� 4f �̻� �����߰�, ���� UI�� ǥ�õ��� �ʾҴٸ� ǥ���մϴ�.
        if (speed >= ACTIVATION_SPEED && !uiShown)
        {
            if (speedIndicatorUI != null)
            {
                speedIndicatorUI.SetActive(true);
                uiShown = true;
                // UI�� ó�� ǥ�õ� ���� ���� ��� �����մϴ�.
                UpdateColorBasedOnSpeed();
                Debug.Log($"Speed ({ACTIVATION_SPEED}f) reached! Indicator UI displayed.");
            }
        }

        // �ӵ��� ������ ������ ���� ������Ʈ ������ ȣ���մϴ�.
        if (uiShown)
        {
            UpdateColorBasedOnSpeed();
        }
        // -----------------------------

        Debug.Log("Pipe speed increased to: " + speed);
    }

    /// <summary>
    /// �ܺ� ��ũ��Ʈ���� �������� �̵� �ӵ��� �ʱ� ��(3f)���� �缳���ϴ� ���� �Լ��Դϴ�.
    /// </summary>
    public static void ResetSpeed()
    {
        speed = INITIAL_SPEED;

        // --- �ӵ� ���� �� UI ���� �� ���� �ʱ�ȭ ���� ---
        if (speedIndicatorUI != null && uiShown)
        {
            speedIndicatorUI.SetActive(false);
            uiShown = false;
            // ���� �ε����� �ʱ�ȭ�մϴ�.
            currentColorIndex = 0;
        }
        // ------------------------------------------

        Debug.Log("Pipe speed reset to 3f");
    }
}
