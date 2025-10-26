using UnityEngine;
using UnityEngine.SceneManagement;

public class Home : MonoBehaviour
{
    public void goHome()
    {
        SceneManager.LoadScene("Lobby Scene");
    }
}

