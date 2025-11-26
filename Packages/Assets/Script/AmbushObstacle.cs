using System.Collections;
using UnityEngine;

public class AmbushObstacle : MonoBehaviour
{
    public GameObject warningSign;
    public GameObject obstacleSprite;
    
    // Y축 고정 위치 값
    private float topY = 4.2f;
    private float bottomY = -3.7f;

    private Transform playerTransform;

    void Start()
    {
        // "Player" 태그로 플레이어 오브젝트를 찾습니다.
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
        else
        {
            Debug.LogError("태그가 'Player'인 오브젝트를 찾을 수 없습니다!");
            Destroy(gameObject); // 플레이어가 없으면 스스로 파괴
            return;
        }
        
        // 공격 시퀀스를 시작합니다.
        StartCoroutine(AmbushSequence());
    }

    IEnumerator AmbushSequence()
    {
        // --- [수정된 위치 설정 로직] ---
        // 1. 이 코루틴이 시작되는 시점의 플레이어 X 좌표를 가져옵니다.
        float spawnX = playerTransform.position.x;

        // 2. 위(4.2) 또는 아래(-3.7) 위치 중 하나를 랜덤으로 결정합니다.
        bool spawnOnTop = (Random.Range(0, 2) == 0);
        float spawnY = spawnOnTop ? topY : bottomY;

        // 3. 최종 생성 위치를 계산합니다.
        Vector3 spawnPosition = new Vector3(spawnX, spawnY, 0);

        // 4. 장애물 자기 자신과 경고 표시의 위치를 계산된 위치로 동일하게 설정합니다.
        transform.position = spawnPosition;

        warningSign.transform.position = spawnPosition;

        // --- [위치 설정 로직 끝] ---


        // --- 기존 등장 시퀀스 ---
        // 실제 장애물은 숨기고 경고만 표시
        warningSign.SetActive(true);
        obstacleSprite.SetActive(false);

        // 3초 기다림
        yield return new WaitForSeconds(3f);

        // 경고를 끄고 실제 장애물을 나타나게 함
        warningSign.SetActive(false);
        obstacleSprite.SetActive(true);

        // 1.5초간 머무름
        yield return new WaitForSeconds(1.5f);

        // 스스로 파괴
        Destroy(gameObject);
    }
}