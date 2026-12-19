using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // 게임 시작 버튼을 눌렀을 때 실행
    public void StartGame()
    {
        SceneManager.LoadScene("GameScene");
    }

    // 게임 종료 버튼을 눌렀을 때 실행
    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("게임 종료");
    }
}
