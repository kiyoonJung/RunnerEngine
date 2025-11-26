using System.Collections;
using UnityEngine;

public class SharkObstacle : MonoBehaviour
{
    [Tooltip("상어의 속도 배율. (1 = 파이프와 동일, 1.5 = 1.5배 빠름)")]
    public float speedMultiplier = 1.5f;

    public GameObject warningSign;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool isAttacking = false; // 공격 시작 여부

    // 콜라이더를 매번 찾는 대신, 시작할 때 한 번만 찾아둠.
    private BoxCollider2D imagesCollider;
    private SpriteRenderer warningRenderer; // 경고 박스의 색상을 조절하기 위해 필요

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        // "Images" 자식 오브젝트의 BoxCollider2D를 미리 찾아둡니다.
        imagesCollider = transform.Find("Images")?.GetComponent<BoxCollider2D>();

        // "Images" 오브젝트나 콜라이더를 찾지 못했을 경우 경고
        if (imagesCollider == null)
        {
            Debug.LogWarning("SharkObstacle: 'Images' 자식 오브젝트를 찾을 수 없습니다.");
        }

        // 경고 박스의 SpriteRenderer를 미리 찾아둠.
        if (warningSign != null)
        {
            warningRenderer = warningSign.GetComponent<SpriteRenderer>();
            if (warningRenderer == null)
            {
                // 만약 SpriteRenderer가 없다면(이미지가 아니라면) 부드러운 효과 불가능
                Debug.LogWarning("WarningSign에 SpriteRenderer가 없습니다. 부드러운 깜빡임이 작동하지 않을 수 있습니다.");
            }
            warningSign.SetActive(false);
        }

        rb.gravityScale = 0;

        StartCoroutine(AttackSequence());
    }

    IEnumerator AttackSequence()
    {
        if (warningSign != null && warningRenderer != null)
        {
            // 위치 설정
            float sharkViewportY = mainCamera.WorldToViewportPoint(transform.position).y;
            Vector3 warningPosition = mainCamera.ViewportToWorldPoint(new Vector3(1, sharkViewportY, 10));
            warningSign.transform.position = new Vector3(warningPosition.x, warningPosition.y, 0);

            warningSign.SetActive(true);

            // --- [부드러운 깜빡임 구현] ---
            float totalDuration = 3.0f; // 총 경고 시간 (3초)
            float blinkSpeed = 5.0f;    // 깜빡이는 속도 (높을수록 빠름)
            float timer = 0f;

            while (timer < totalDuration)
            {
                timer += Time.deltaTime;

                // Sin 함수를 이용해 0~1 사이의 값을 부드럽게 오가게 만듬.
                // Abs(Sin)을 쓰면 0 -> 1 -> 0 -> 1 처럼 부드럽게 변함.
                float alpha = Mathf.Abs(Mathf.Sin(timer * blinkSpeed));

                // 경고 박스의 투명도(alpha) 조절
                Color c = warningRenderer.color;
                c.a = alpha;
                warningRenderer.color = c;

                yield return null; // 다음 프레임까지 대기
            }

            // 경고 종료 후 끄기
            warningSign.SetActive(false);
        }
        else
        {
            // 경고 박스가 없거나 렌더러가 없으면 그냥 3초 대기
            yield return new WaitForSeconds(3f);
        }

        isAttacking = true;
    }

    void FixedUpdate()
    {
        if (isAttacking)
        {
            rb.linearVelocity = Vector2.left * Move.speed * speedMultiplier;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (imagesCollider != null)
            {
                imagesCollider.enabled = false;
            }
        }
    }

    void OnBecameInvisible()
    {
        // 상어가 공격을 시작했고(isAttacking == true)
        // 화면 왼쪽으로 완전히 넘어갔을 때만(X좌표 비교) 파괴함.
        if (isAttacking && transform.position.x < mainCamera.transform.position.x)
        {
            Destroy(gameObject);
        }
    }
}