using UnityEngine;
using UnityEngine.UI;

public class LifeManager : MonoBehaviour
{
    //  UI 이미지 배열
    public Image[] lifeIcons;

    // 현재 목숨 (초기값 3)
    private int currentLives = 3;

    void Start()
    {
        // 게임 시작 시 UI를 초기화
        UpdateLifeUI();
    }

    // Life가 깎였을 때 외부에서 호출하는 함수
    public void LoseLife(BirdJump bird)
    {
        if (currentLives > 0)
        {
            currentLives--;
            Debug.Log("Lives decreased. Current Lives NOW: " + currentLives);
            UpdateLifeUI();

            // 목숨이 0이 되면 게임 오버 처리
            if (currentLives == 0)
            {
                Debug.Log("Game Over!");
            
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
            Color c = lifeIcons[i].color;

            // i (0, 1, 2)가 currentLives (3, 2, 1)보다 작을 때만 활성화
            if (i < currentLives)
            {
                c.a = 1f; 
            }
            else
            {
                
                c.a = 0f; 

               
                lifeIcons[i].color = c;
            }
        }
    }
    
}