using System.Security.Cryptography.X509Certificates;
using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LifeManager : MonoBehaviour
{
    //  UI 이미지 배열
    public Image[] lifeIcons;

    // 현재 목숨 (초기값 3)
    private int currentLives = 3;

    // 게임 오버 연출용 설정 추가했습니다.
    public Sprite deadSprite; // 이미지
    public float bounceForce = 5f; // 튕기는 힘
    public float waitBeforeDrop = 0.5f; // 떨어지기 전 정지 시간

    // --- 1. 죽음 연출용 변수 추가 ---
    [Header("Death Effects")]
    public Image deathEffectPanel; // 2단계에서 만든 "DeathEffectPanel" UI 이미지
    public float shakeDuration = 0.2f;  // 화면 흔들림 시간
    public float shakeMagnitude = 0.15f; // 화면 흔들림 강도
    public float flashDuration = 0.1f;   // 화면 번쩍임 시간
    public float pauseDuration = 0.5f;   // 게임 정지 시간
    public float fadeDuration = 1f;      // 화면 암전 시간

    private CameraShake cameraShake; // 1단계에서 만든 카메라 스크립트

    // 💡 1. 게임오버 효과음 변수 추가
    [Header("Audio")]
    public AudioClip gameOverSound;
    private AudioSource audioSource;

    void Start()
    {
        // 게임 시작 시 UI를 초기화
        UpdateLifeUI();

        // 오디오 소스 컴포넌트 가져오기
        audioSource = GetComponent<AudioSource>();

        // Main Camera에서 CameraShake 스크립트를 찾아옵니다.
        cameraShake = Camera.main.GetComponent<CameraShake>();

        // 패널을 투명하게 초기화
        if (deathEffectPanel != null)
        {
            deathEffectPanel.color = new Color(0, 0, 0, 0); // 완전 투명
        }
    }

    // Life가 깎였을 때 외부에서 호출하는 함수
    public void LoseLife(BirdJump bird)
    {
        // 화면 흔들림 효과 시작
        if (cameraShake != null)
        {
            cameraShake.StartShake(shakeDuration, shakeMagnitude);
        }

        if (currentLives > 0)
        {
            currentLives--;
            Debug.Log("Lives decreased. Current Lives NOW: " + currentLives);
            UpdateLifeUI();

            // 목숨이 0이 되면 게임 오버 처리
            if (currentLives == 0)
            {
                Debug.Log("Game Over!");
                // 기존의 Game Over 씬 로딩 대신 연출 코루틴 시작
                //StartCoroutine(GameOverSequence(bird));
                
                // 게임 오버 사운드 즉시 재생!
                if (audioSource != null && gameOverSound != null)
                {
                    // Ignore Listener Pause가 켜져 있어야 Time.timeScale=0 에서도 재생됨
                    audioSource.PlayOneShot(gameOverSound);
                }
                // 게임 오버 로직 대신, 죽음 연출 코루틴을 시작
                StartCoroutine(HandleDeathSequence());
            }
        }
        else
        {
            bird.StartCoroutine(bird.BecomeInvincible());
        }

    }

    // UI를 현재 목숨 상태에 맞게 업데이트하는 함수
    private void UpdateLifeUI()
    {
        Debug.Log("UpdateLifeUI() called. Array Size: " + lifeIcons.Length);

        // lifeIcons 배열을 순회하며 목숨 개수보다 크면 비활성화
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null) continue;

            Color c = lifeIcons[i].color;
            // i (0, 1, 2)가 currentLives (3, 2, 1)보다 작을 때만 활성화
            if (i < currentLives)
            {
                c.a = 1f;
            }
            else
            {
                c.a = 0f;
            }
            lifeIcons[i].color = c;
        }
    }

    // 죽음 연출 코루틴
    private IEnumerator HandleDeathSequence()
    {
        // --- 1. 화면 흔들림 (0.2초) ---
        if (cameraShake != null)
            cameraShake.StartShake(shakeDuration, shakeMagnitude);

        // --- 2. 화면 번쩍임 (0.1초) ---
        if (deathEffectPanel != null)
        {
            // 흰색(Color.white)으로 70% 정도 불투명하게 번쩍임
            deathEffectPanel.color = new Color(1, 1, 1, 0.7f);
            yield return new WaitForSeconds(flashDuration); // 0.1초 대기
            deathEffectPanel.color = Color.clear; // 다시 투명하게
        }

        // --- 3. 게임 정지 (0.5초) ---
        Time.timeScale = 0f; // 게임 시간 정지

        // Time.timeScale이 0이어도 작동하는 WaitForSecondsRealtime 사용
        yield return new WaitForSecondsRealtime(pauseDuration);

        // --- 4. 화면 암전 (Fade to Black) ---
        if (deathEffectPanel != null)
        {
            float timer = 0f;
            while (timer < fadeDuration)
            {
                // unscaledDeltaTime: Time.timeScale이 0이어도 흐르는 시간
                timer += Time.unscaledDeltaTime;

                // fadeDuration에 걸쳐 Alpha 값을 0에서 1로 (검은색으로)
                float alpha = Mathf.Lerp(0, 1, timer / fadeDuration);
                deathEffectPanel.color = new Color(0, 0, 0, alpha);
                yield return null;
            }
        }
        Time.timeScale = 1f; // 게임 시간 재개
        SceneManager.LoadScene("GameOverScene");
    }
    //// 게임 오버시 캐릭터의 사망 연출 코루틴입니당
    //private IEnumerator GameOverSequence(BirdJump bird)
    //{
    //    // 1. BirdJump의 물리 제어 중지 및 스프라이트 변경
    //    if (bird != null)
    //    {
    //        // BirdJump의 물리적 움직임을 비활성화합니다.
    //        bird.DisablePhysics();

    //        // 1. 스프라이트 변경
    //        SpriteRenderer birdRenderer = bird.GetComponent<SpriteRenderer>(); // SpriteRenderer를 한 번만 가져옵니다.

    //        if (birdRenderer != null && deadSprite != null)
    //        {
    //            // ⭐ Dead Sprite 적용 (핵심)
    //            birdRenderer.sprite = deadSprite;
    //            Debug.Log("Bird sprite changed to dead sprite.");
    //        }

    //        // 2. 위로 튕겨 오르는 힘 적용
    //        bird.GetComponent<Rigidbody2D>().AddForce(Vector2.up * bounceForce, ForceMode2D.Impulse);

    //        // 3. 잠시 대기 (최고점에 도달할 때까지)
    //        yield return new WaitForSeconds(waitBeforeDrop);

    //        // 4. 낙하 시작 (회전)
    //        // 중력은 이미 BirdJump의 DisablePhysics에서 다시 켰으므로, 회전만 남았습니다.
    //        Rigidbody2D rb = bird.GetComponent<Rigidbody2D>();
    //        if (rb != null)
    //        {
    //            // 회전 시 중력에 의해 떨어지도록 angularVelocity 대신 회전을 직접 적용합니다.
    //            // 90도 회전을 목표로 합니다.
    //            rb.angularVelocity = 0; // 혹시 모를 이전 각속도 초기화

    //            float rotationSpeed = 300f; // 초당 회전 각도
    //            float targetAngle = -90f; // 목표 각도 (아래를 향함)

    //            while (bird.transform.eulerAngles.z > 90 || bird.transform.eulerAngles.z == 0)
    //            {
    //                // 현재 각도에서 목표 각도까지 부드럽게 회전
    //                float currentAngle = bird.transform.eulerAngles.z;
    //                // Unity는 0~360도를 사용하므로, -90도는 270도와 같습니다.
    //                if (currentAngle > 180) currentAngle -= 360;

    //                float newAngle = Mathf.MoveTowards(currentAngle, targetAngle, rotationSpeed * Time.deltaTime);
    //                bird.transform.rotation = Quaternion.Euler(0, 0, newAngle);

    //                if (newAngle == targetAngle) break;

    //                yield return null;
    //            }
    //        }
    //    }
    //    // 5. 화면 밖으로 완전히 떨어질 때까지 기다려야 하지만, 간단하게 2초 더 기다리겠습니다.
    //    yield return new WaitForSeconds(2.0f);
    //    // 6. 씬 전환 (점수 기록은 OnCollisionEnter2D에서 처리되므로 여기서는 씬 전환만)
    //    SceneManager.LoadScene("GameOverScene");
    //}

}