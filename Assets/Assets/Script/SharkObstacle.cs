using System.Collections;
using UnityEngine;

public class SharkObstacle : MonoBehaviour
{
    public float moveSpeed = 10f;
    public GameObject warningSign;

    private Rigidbody2D rb;
    private Camera mainCamera;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main; 

        if (warningSign != null)
        {
            warningSign.SetActive(false);
        }
        StartCoroutine(AttackSequence());
    }

    IEnumerator AttackSequence()
    {
        if (warningSign != null)
        {
            float sharkViewportY = mainCamera.WorldToViewportPoint(transform.position).y;

            Vector3 warningPosition = mainCamera.ViewportToWorldPoint(new Vector3(1, sharkViewportY, 10));
            warningSign.transform.position = new Vector3(warningPosition.x, warningPosition.y, 0);

            warningSign.SetActive(true);
        }

        yield return new WaitForSeconds(3f);

        if (warningSign != null)
        {
            warningSign.SetActive(false);
        }

        rb.linearVelocity = Vector2.left * moveSpeed; 
    }

    void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}