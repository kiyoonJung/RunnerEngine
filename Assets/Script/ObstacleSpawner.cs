using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    public GameObject[] obstaclePrefabs;
    public Transform obstacleContainer; 
    public float spawnInterval = 2f;
    public float spawnXPosition = 10f;
    public float minY = -2.0f;
    public float maxY = 3.4f;
    public float maxPipeYDifference = 2.5f;
    
    [Tooltip("장애물이 생성된 후 몇 초 뒤에 파괴될지 설정")]
    public float obstacleLifetime = 10.0f; 

    private float lastPipeY = 0f; 
    private bool wasLastSpawnPipe = false; 
    private float timer = 0;
    private Transform playerTransform;

    void Start()
    {
        lastPipeY = (minY + maxY) / 2;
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
                wasLastSpawnPipe = false; 
            }
            else if (prefabToSpawn.name.Contains("Pipe")) 
            {
                float randomY;
                if (wasLastSpawnPipe)
                {
                    float newMinY = Mathf.Max(minY, lastPipeY - maxPipeYDifference);
                    float newMaxY = Mathf.Min(maxY, lastPipeY + maxPipeYDifference);
                    randomY = Random.Range(newMinY, newMaxY);
                }
                else 
                {
                    randomY = Random.Range(minY, maxY);
                }
                newObstacle.transform.position = new Vector3(spawnXPosition, randomY, 0);
                lastPipeY = randomY;
                wasLastSpawnPipe = true;
            }
            else 
            {
                float randomY = Random.Range(minY, maxY);
                newObstacle.transform.position = new Vector3(spawnXPosition, randomY, 0);
                wasLastSpawnPipe = false; 
            }

            timer = 0;
            
           
            Destroy(newObstacle, obstacleLifetime);
        }
    }
}