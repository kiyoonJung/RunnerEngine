using UnityEngine;

using TMPro;



public class CurrentScene : MonoBehaviour

{

    // Start is called once before the first execution of Update after the MonoBehaviour is created

    void Start()

    {

        GetComponent<TextMeshProUGUI>().text = "Score \n " + Score.score.ToString();

    }



    // Update is called once per frame

    void Update()

    {



    }

}