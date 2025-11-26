using System.Collections;
using System.Collections.Generic;
using Unity.Services.Analytics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BirdJump : MonoBehaviour
{
    // --- 컴포넌트 캐싱 및 의존성 ---
    private SpriteRenderer spriteRenderer; // SpriteRenderer 캐싱
    Rigidbody2D rb;
    private LifeManager lifeManager; // LifeManager 참조 변수
    private ScoreManager scoreManager; // ScoreManager 참조 변수
    private Camera mainCamera;

    // --- 설정 변수 ---
    public float jumpPower = 5f;
    public float ceilingOffset = 1f; // 천장 충돌 여유 공간
    public float invulnerabilityTime = 2f; // 무적 시간 (초)
    public int lives = 3;
    public float playerHalfWidth = 0.5f; // X축 경계 제한을 위한 플레이어 너비 (Inspector에서 조정)
    public Sprite invincibleSprite; // <<< 무적 상태일 때 사용할 스프라이트 추가
    public ParticleSystem[] jumpParticles; // 점프 시 재생할 파티클

    // --- 상태 변수 ---
    private float viewportTopY;

    private static bool isInvincible = false;
    // Move.cs 등 외부에서 상태를 읽기 위한 public static 속성 추가
    public static bool IsInvincible
    {
        get { return isInvincible; }
    }

    private float lastHitTime = 0f; // 마지막 피격 시간

    private bool isGameOverSequence = false; // 
    public static bool IsGameReallyOver = false; // 


    void Start()
    {
        // 1. 컴포넌트 초기화 (Rigidbody, SpriteRenderer)
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>(); // <<< SpriteRenderer 캐싱

        // 2. 매니저 찾기
        lifeManager = FindFirstObjectByType<LifeManager>();
        scoreManager = FindFirstObjectByType<ScoreManager>();

        if (scoreManager == null)
        {
            Debug.LogError("ScoreManager를 씬에서 찾을 수 없습니다! 점수 관리가 안됩니다.");
        }

        // 3. 카메라 경계 계산 및 캐싱
        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            viewportTopY = mainCamera.transform.position.y + mainCamera.orthographicSize;
        }
    }

    private void FixedUpdate()
    {
        if (isGameOverSequence) return;

        if (rb != null)
        {
            // [논리 수정]: X축 속도를 0으로 강제 설정하는 로직을 제거했습니다.
            // 상어 충돌 시 밀림 효과를 유지하기 위해 이 줄을 삭제/주석 처리합니다.
            // rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            // Y축 상승 제한 로직 (화면 밖으로 나가는 것 방지)
            if (transform.position.y > viewportTopY - ceilingOffset)
            {
                transform.position = new Vector3(
                    transform.position.x,
                    viewportTopY - ceilingOffset,
                    transform.position.z
                );

                // 속도 0으로 강제 설정
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

                // [논리 수정]: 하드코딩된 X축 경계 설정 로직을 제거했습니다. 
                // 이 역할은 Update()의 RestrictXMovementToScreen()이 담당합니다.
            }
            // 회전 기능을 추가했습니다 (최대 -40~40도)
            float angle = Mathf.Clamp(
                rb.linearVelocity.y * 3f, // 회전 강도 조절이에요. 숫자 크면 클수록 크게 회전
                -40f, // 최대, 최소 각도에요. 어색하면 수정해도 괜찮아요.
                40f
            );
            // 회전을 적용합니다.
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    // 플레이어의 X축 위치를 카메라 뷰포트 범위 내로 제한합니다.
    private void RestrictXMovementToScreen() // <<< 함수 이름이 RestrictMovementToScreen()에서 변경되었습니다.
    {
        if (mainCamera == null) return;

        Vector3 currentPosition = transform.position;

        // 1. 화면 좌측 경계의 월드 좌표를 계산 (뷰포트 X=0)
        Vector3 minBounds = mainCamera.ViewportToWorldPoint(new Vector3(0, 0, currentPosition.z));

        // 2. 화면 우측 경계의 월드 좌표를 계산 (뷰포트 X=1)
        Vector3 maxBounds = mainCamera.ViewportToWorldPoint(new Vector3(1, 1, currentPosition.z));

        // X축 위치 제한
        float clampedX = Mathf.Clamp(
            currentPosition.x,
            minBounds.x + playerHalfWidth,
            maxBounds.x - playerHalfWidth
        );

        // 제한된 X 값으로 위치를 업데이트합니다. Y축과 Z축은 그대로 유지됩니다.
        transform.position = new Vector3(clampedX, currentPosition.y, currentPosition.z);
    }

    void Update()
    {
        if (isGameOverSequence) return;

        // 1. 마우스 왼쪽 버튼 클릭 또는 터치 감지 (GetMouseButtonDown(0))
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
        {
            // 2. 현재 수직 속도를 초기화 (더 깔끔한 점프를 위해 권장)
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                // 3. 위쪽 방향으로 jumpPower만큼 순간적인 힘을 가합니다.
                rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);

                // 애널리스트에 점프 횟수 기록
                try
                {
                    // "Jump"라는 커스텀 이벤트를 파라미터 없이 전송합니다.
                    // 이 이벤트가 한 번 호출될 때마다 점프 횟수 1회가 기록됩니다.
                    AnalyticsService.Instance.RecordEvent("Jump");
                    Debug.Log("점프 이벤트 기록!");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"점프 Analytics 이벤트 전송 실패: {e.Message}");
                }

                // 4. 점프 소리 재생 (옵션)
                AudioSource audioSource = GetComponent<AudioSource>();
                if (audioSource != null && audioSource.clip != null)
                {
                    audioSource.Play();
                }
                // 5. 점프 파티클 재생 (옵션)
                if (jumpParticles != null)
                {
                    foreach (ParticleSystem particle in jumpParticles)
                    {
                        if (particle != null)
                        {
                            particle.Play();
                        }
                    }
                }
            }
        }
        // [CS0103 오류 수정]: 호출 이름을 정의된 함수 이름과 일치시킵니다.
        RestrictXMovementToScreen();
    }

    // BirdJump.cs에서만 사용할 내부 함수 추가
    private void SetInvincibleState(bool state)
    {
        isInvincible = state;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // [논리 수정]: 무적 상태일 경우 바로 함수를 종료합니다. (isInvincible 플래그 사용)
        if (IsInvincible || isGameOverSequence) return;

        // 1. 부딪힌 오브젝트에 SharkObstacle 스크립트가 있는지 확인합니다.
        if (collision.gameObject.GetComponent<SharkObstacle>() != null)
    {
        // 2. 현재 플레이어의 속도를 0으로 초기화합니다.
        rb.linearVelocity = Vector2.zero;
        
        // 3. 왼쪽과 위쪽으로 튕겨나가는 힘을 줍니다. 
        //    (jumpPower의 1.5배 만큼 튕겨나감 - 이 값은 조절하셔도 됩니다)
        rb.AddForce(new Vector2(-1f, 1f) * jumpPower * 0f, ForceMode2D.Impulse);
    }

        // 파이프와 충돌하지 않은 경우, 무적 시간이 아닐 경우 로직이 너무 복잡했습니다.
        // 여기서는 파이프와만 충돌한다고 가정하고, 무적 상태만 체크하면 됩니다.

        // 피격 시간 기록
        lastHitTime = Time.time;

        // LifeManager에 피해 전달 및 UI 업데이트 명령
        if (lifeManager != null)
        {
            lifeManager.LoseLife(this); // LifeManager의 LoseLife 함수 호출

            // 시각적 피드백: 빨간색으로 변경 후 ResetColor 함수 0.1초 뒤 호출
            if (spriteRenderer != null) // 캐싱된 변수 사용
            {
                spriteRenderer.color = Color.red;
            }
            Invoke("ResetColor", 0.1f);
        }
        lives--;
        Move.ResetSpeed();

        // lives가 남아있을 경우: 무적 코루틴 시작
        if (lives > 0)
        {
            StartCoroutine(BecomeInvincible());
        }
        else // lives == 0 (게임 오버)
        {
            // --- 점수 관리 로직을 ScoreManager로 위임 ---
            if (scoreManager != null)
            {
                // Score.score가 float인지 int인지 확실치 않으므로 캐스팅 유지
                int finalScore = (int)Score.score;
                scoreManager.AddScore(finalScore);
            }

            // 씬 전환 (점수 기록은 ScoreManager 내부의 UpdateFirebaseScore에서 비동기로 처리됨)
            //SceneManager.LoadScene("GameOverScene");
            // [제거] SceneManager.LoadScene("GameOverScene"); 제거
            // [추가] 게임 오버 플래그 설정
        }
    }

    // 원래 색상으로 즉시 복구
    public void ResetColor()
    {
        // 원래 색상(흰색)으로 복구 (캐싱된 변수 사용)
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
    }

    // 무적 코루틴 시작
    public IEnumerator BecomeInvincible()
    {
        if (spriteRenderer == null)
        {
            isInvincible = false;
            yield break; // 렌더러가 없으면 중단
        }
        Sprite originalSprite = spriteRenderer.sprite; // 현재 기본 스프라이트를 임시 저장합니다.
        SetInvincibleState(true);

        int birdLayer = gameObject.layer;
        int pipeLayer = LayerMask.NameToLayer("PIPE");

        Physics2D.IgnoreLayerCollision(birdLayer, pipeLayer, true);

        // 무적시간 동안 스프라이트 변경
        if (invincibleSprite != null)
        {
            spriteRenderer.sprite = invincibleSprite;
            Debug.Log("Bird sprite changed to invincible sprite.");
        }
        else
        {
            Debug.LogWarning("Invincible Sprite is null! Skipping sprite change for invincibility.");
        }
        // 2초 동안 깜빡임 (0.1초 on, 0.1초 off, 총 10회 반복 = 2초)
        for (int i = 0; i < 5; i++)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = false; // 투명
            yield return new WaitForSeconds(0.1f);
            if (spriteRenderer != null) spriteRenderer.enabled = true; // 보임
            yield return new WaitForSeconds(0.3f);
        }

        // 무적 상태 해제 및 원래 상태 복구
        Physics2D.IgnoreLayerCollision(birdLayer, pipeLayer, false);

        SetInvincibleState(false);
        spriteRenderer.enabled = true; // 깜빡임 종료 후 항상 보이게 설정
        if (spriteRenderer != null) spriteRenderer.color = Color.white; // 색상 복구

        // 2. 무적 상태 종료 시 스프라이트를 원본으로 복구
        // Move 인스턴스를 찾아 UpdatePlayerSprite()를 호출합니다.
        Move instance = FindAnyObjectByType<Move>();
        if (instance != null)
        {
            instance.UpdatePlayerSprite();
        }
        else
        {
            // Move 인스턴스가 없을 경우에 대비해 임시로 기본 스프라이트만 복구
            spriteRenderer.sprite = originalSprite;
        }
    }
   
    // LifeManager에서 호출하여 게임 오버 연출을 위해 물리를 비활성화합니다.
    public void DisablePhysics()
    {
        isGameOverSequence = true; // 연출 플래그 설정
        BirdJump.IsGameReallyOver = true; // <<< static 플래그 설정
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero; // 현재 속도 초기화 
            rb.angularVelocity = 0f;    // 회전 속도 초기화
            rb.gravityScale = 1f;       // 중력 다시 활성화 (낙하 연출에 사용)
            rb.bodyType = RigidbodyType2D.Dynamic;
            // 충돌 처리: 충돌은 계속 유지하여, LifeManager에서 제어할 수 있도록 합니다.
        }
    }
}
