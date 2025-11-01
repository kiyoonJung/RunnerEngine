using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    public GameObject[] obstaclePrefabs;
    public Transform obstacleContainer;
    public float spawnInterval = 2f;
    public float spawnXPosition = 10f;

    [Header("Jellyfish & Other Obstacles Settings")] 
    public float jellyfishMinY = -3.0f;
    public float jellyfishMaxY = 5.0f;
    public float minJellyfishYDifference = 3.0f;

    [Tooltip("장애물이 생성된 후 몇 초 뒤에 파괴될지 설정")]
    public float obstacleLifetime = 10.0f;



    private float lastJellyfishY = 0f;
    private bool hasSpawnedJellyfish = false; 

    private float timer = 0;
    private Transform playerTransform;

    void Start()
    {
        lastJellyfishY = (jellyfishMinY + jellyfishMaxY) / 2;
        hasSpawnedJellyfish = false;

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
            else if (prefabToSpawn.name.Contains("Jellyfish"))
            {
                float randomY;

                if (!hasSpawnedJellyfish)
                {
                    randomY = Random.Range(jellyfishMinY, jellyfishMaxY);
                    hasSpawnedJellyfish = true; 
                }
                else
                {
                    int attempts = 0; 
                    do
                    {
                        randomY = Random.Range(jellyfishMinY, jellyfishMaxY);
                        attempts++;
                        if (attempts > 20)
                        {
                            Debug.LogWarning("해파리 Y값 차이를 만족하는 위치를 못찾음. 랜덤 위치에 생성.");
                            break;
                        }
                    }
                    while (Mathf.Abs(randomY - lastJellyfishY) < minJellyfishYDifference);
                }

                newObstacle.transform.position = new Vector3(spawnXPosition, randomY, 0);
                lastJellyfishY = randomY; 
            }
            else
            {
                
                float randomY = Random.Range(jellyfishMinY, jellyfishMaxY);
                newObstacle.transform.position = new Vector3(spawnXPosition, randomY, 0);
            }

            timer = 0;
            Destroy(newObstacle, obstacleLifetime);
        }
    }
}