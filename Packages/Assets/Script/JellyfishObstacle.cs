using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JellyfishObstacle : MonoBehaviour
{
    public float moveSpeed = 3f; 
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.left * moveSpeed;
    }

    void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}