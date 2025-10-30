using System.Collections;
using System.Collections.Generic;
using UnityEngine;


//public class ScoreUp : MonoBehaviour
//{
//    // 점수 획득 시 증가시킬 속도 (예: 통과할 때마다 0.1f씩 증가)
//    public float speedIncreasePerScore = 0.1f;

//    private void OnTriggerEnter2D(Collider2D other)
//    {
//        Score.score++;
//        Move.IncreaseSpeed(speedIncreasePerScore);

//    }
//}

public class ScoreUp : MonoBehaviour
{
    private AudioSource audioSource;
    public float speedIncreasePerScore = 0.3f;

    // 이 점수판이 이미 점수를 올렸는지 확인하는 변수
    private bool hasTriggered = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어가 닿았고(&&) "아직 점수를 올린 적이 없다면"
        if (other.CompareTag("Player") && !hasTriggered)
        {
            audioSource.Play();
            // 1. "점수 올림" 상태로 즉시 변경
            hasTriggered = true;

          
            // 2. 점수 1 증가
            Score.score++;
        }
        // 3. 속도 증가
        Move.IncreaseSpeed(speedIncreasePerScore);
    }
}