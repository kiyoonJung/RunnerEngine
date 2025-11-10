using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MakePipe : MonoBehaviour
{
    [Tooltip("생성할 파이프 프리팹")]
    public GameObject Pipe;

    [Tooltip("파이프를 담아둘 부모 오브젝트 (Hierarchy 정리용)")]
    public Transform obstacleContainer;
    
    [Tooltip("파이프가 생성되는 시간 간격 (초)")]
    public float timeDiff;
    
    [Tooltip("파이프가 생성될 X축 위치")]
    public float spawnXPosition = 5f;

    [Tooltip("파이프의 Y축 최소 생성 높이")]
    public float minY = -2.0f;
    [Tooltip("파이프의 Y축 최대 생성 높이")]
    public float maxY = 3.4f;

    [Tooltip("연속된 파이프 사이의 최대 Y값 차이")]
    public float maxPipeYDifference = 2.5f;

    [Tooltip("파이프가 생성된 후 몇 초 뒤에 파괴될지 설정")]
    public float pipeLifetime = 9.0f;

    private float timer = 0;
    private float lastPipeY = 0f; 
    private bool hasSpawnedFirstPipe = false;

    // 파이프 간격 일정을 위해 추가한 변수입니다. 원래대로 돌리려면 지우셔야해요
    private float baseTimeDiff;

    void Start()
    {
        lastPipeY = (minY + maxY) / 2;
        hasSpawnedFirstPipe = false;

        //추가한 부분입니다
        baseTimeDiff = timeDiff;
    }

    void Update()
    {
        // 파이프 간격이 멀어지는 현상을 방지하기 위해 추가한 부분입니다
        // 현재 게임 속도를 가져옵니다. (Move.cs의 static 변수 사용)
        float currentSpeed = Move.speed;
        // 속도가 빠를수록 ratio는 1보다 작아집니다.
        float speedRatio = Move.INITIAL_SPEED / currentSpeed;
        // 속도가 2배 빨라지면 adjustedTimeDiff는 절반이 됩니다.
        float adjustedTimeDiff = baseTimeDiff * speedRatio;
        // 여기까지~~

        timer += Time.deltaTime;
        if (timer > adjustedTimeDiff) // 수정했습니다 원래대로 돌리려면 djust -> timeDiff로 바꾸면 됩니다.
        {
            float randomY;

            if (!hasSpawnedFirstPipe)
            {
                randomY = Random.Range(minY, maxY);
                hasSpawnedFirstPipe = true;
            }
            else 
            {
                float newMinY = Mathf.Max(minY, lastPipeY - maxPipeYDifference);
                float newMaxY = Mathf.Min(maxY, lastPipeY + maxPipeYDifference);
                randomY = Random.Range(newMinY, newMaxY);
            }
            
            GameObject newpipe = Instantiate(Pipe, obstacleContainer);
            
            newpipe.transform.position = new Vector3(spawnXPosition, randomY, 0);

            lastPipeY = randomY;

            timer = 0;
            Destroy(newpipe, pipeLifetime);
        }
    }
}