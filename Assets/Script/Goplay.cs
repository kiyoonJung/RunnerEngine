using UnityEngine;
using UnityEngine.SceneManagement;

public class Goplay : MonoBehaviour
{
    public void goplayGame()
    {
        SceneManager.LoadScene("LevelSelectScene");
    }
}