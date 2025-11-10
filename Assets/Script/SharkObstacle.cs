using System.Collections;
using UnityEngine;

public class SharkObstacle : MonoBehaviour
{
    [Tooltip("상어의 속도 배율. (1 = 파이프와 동일, 1.5 = 1.5배 빠름)")]
    public float speedMultiplier = 1.5f; 
    
    public GameObject warningSign;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool isAttacking = false;
    
    // 콜라이더를 매번 찾는 대신, 시작할 때 한 번만 찾아둡니다.
    private BoxCollider2D imagesCollider; 

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        
        // [수정] "Images" 자식 오브젝트의 BoxCollider2D를 미리 찾아둡니다.
        imagesCollider = transform.Find("Images")?.GetComponent<BoxCollider2D>();
        
        // "Images" 오브젝트나 콜라이더를 찾지 못했을 경우 경고
        if (imagesCollider == null)
        {
            Debug.LogWarning("SharkObstacle: 자식 오브젝트 'Images'에서 BoxCollider2D를 찾지 못했습니다.");
        }
        
        rb.gravityScale = 0;

        if (warningSign != null)
        {
            warningSign.SetActive(false);
        }
        StartCoroutine(AttackSequence());
    }

    IEnumerator AttackSequence()
    {
        int blinkCount = 3;
        float blinkDuration = 0.5f;

        if (warningSign != null)
        {
            float sharkViewportY = mainCamera.WorldToViewportPoint(transform.position).y;
            Vector3 warningPosition = mainCamera.ViewportToWorldPoint(new Vector3(1, sharkViewportY, 10));
            warningSign.transform.position = new Vector3(warningPosition.x, warningPosition.y, 0);

            for (int i = 0; i < blinkCount; i++)
            {
                warningSign.SetActive(true);
                yield return new WaitForSeconds(blinkDuration);
                warningSign.SetActive(false);
                yield return new WaitForSeconds(blinkDuration);
            }
        }
        else
        {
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

    // --- [수정] 플레이어와 충돌 시 자식 콜라이더를 끄도록 변경 ---
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // 플레이어와 부딪혔는지 확인
        if (collision.gameObject.CompareTag("Player"))
        {
            // Start에서 미리 찾아둔 'Images' 자식의 콜라이더를 비활성화
            if (imagesCollider != null)
            {
                imagesCollider.enabled = false;
            }
        }
    }

    void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}