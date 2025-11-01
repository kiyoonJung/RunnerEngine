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

    void Start()
    {
        lastPipeY = (minY + maxY) / 2;
        hasSpawnedFirstPipe = false;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer > timeDiff)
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