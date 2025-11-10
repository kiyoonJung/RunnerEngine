using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    public GameObject[] obstaclePrefabs;
    public Transform obstacleContainer;
    public float spawnInterval = 2f;
    public float spawnXPosition = 10f;

    [Header("General Obstacle Settings")]
    public float minY = -3.0f; 
    [Tooltip("상어 등 일반 장애물의 Y축 최대 생성 높이")]
    public float maxY = 5.0f; 

    [Tooltip("장애물이 생성된 후 몇 초 뒤에 파괴될지 설정")]
    public float obstacleLifetime = 10.0f;



    private float timer = 0;
    private Transform playerTransform;

    void Start()
    {
        
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer > spawnInterval)
        {
            int randomIndex = Random.Range(0, obstaclePrefabs.Length);
            GameObject prefabToSpawn = obstaclePrefabs[randomIndex];

            GameObject newObstacle = Instantiate(prefabToSpawn, obstacleContainer);

            if (newObstacle.GetComponent<AmbushObstacle>() != null)
            {
                if (playerTransform != null)
                {
                    newObstacle.transform.position = new Vector3(playerTransform.position.x, 0, 0);
                }
            }

            else
            {
                float randomY = Random.Range(minY, maxY);
                newObstacle.transform.position = new Vector3(spawnXPosition, randomY, 0);
            }

            timer = 0;
            Destroy(newObstacle, obstacleLifetime);
        }
    }
}