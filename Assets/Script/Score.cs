using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;



public class Score : MonoBehaviour
{
    public static int score = 0;
    public static int bestScore = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    void Awake()
    {
        bestScore = PlayerPrefs.GetInt("BestScore", 0);
    }

    void Start()
    {
        score = 0;
    }



    // Update is called once per frame

    void Update()
    {
        GetComponent<TextMeshProUGUI>().text = score.ToString() + "m";
    }

}