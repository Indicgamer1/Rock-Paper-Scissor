using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{

    public void LoadSinglePlayer()
    {
        SceneManager.LoadScene("SinglePlayerScene");
    }

    public void LoadMultiplayer()
    {
        SceneManager.LoadScene("MultiplayerScene");
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Game Quit!");
    }
}