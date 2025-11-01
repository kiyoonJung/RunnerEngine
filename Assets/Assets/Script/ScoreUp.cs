using System.Collections;
using System.Collections.Generic;
using UnityEngine;


//public class ScoreUp : MonoBehaviour
//{
//    // ���� ȹ�� �� ������ų �ӵ� (��: ����� ������ 0.1f�� ����)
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

    // �� �������� �̹� ������ �÷ȴ��� Ȯ���ϴ� ����
    private bool hasTriggered = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // �÷��̾ ��Ұ�(&&) "���� ������ �ø� ���� ���ٸ�"
        if (other.CompareTag("Player") && !hasTriggered)
        {
            audioSource.Play();
            // 1. "���� �ø�" ���·� ��� ����
            hasTriggered = true;


            // 2. ���� 1 ����
            Score.score++;
            
            // 3. �ӵ� ����
            Move.IncreaseSpeed(speedIncreasePerScore);
        }
        
    }
}