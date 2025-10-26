using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//public class ScoreUp : MonoBehaviour
//{
//    //점수 획득시 속도 증가
//    public float speedIncreasePerScore = 0.1f;
//    private void OnTriggerEnter2D(Collider2D other)
//    {
//        Score.score++;

//    }
//}

public class ScoreUp : MonoBehaviour
{
    // 점수 획득 시 증가시킬 속도 (예: 통과할 때마다 0.1f씩 증가)
    public float speedIncreasePerScore = 0.1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Score.score++;
        Move.IncreaseSpeed(speedIncreasePerScore);

    }
}