using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private GameObject mainPanel;

    [Header("Tutorial Panels")]
    [SerializeField] private GameObject tutorialPanel1;
    [SerializeField] private GameObject tutorialPanel2;

    [Header("Scene Names")]
    [SerializeField] private string nameInputSceneName = "NameInputScene";


    private void Start()
    {
        bool returnToTutorial2 =
            PlayerPrefs.GetInt("ReturnToTutorial2", 0) == 1;

        PlayerPrefs.DeleteKey("ReturnToTutorial2");

        mainPanel.SetActive(!returnToTutorial2);
        tutorialPanel1.SetActive(false);
        tutorialPanel2.SetActive(returnToTutorial2);
    }


    // 메인 화면 → 조작법 1
    public void OpenTutorial()
    {
        mainPanel.SetActive(false);
        tutorialPanel1.SetActive(true);
    }


    // 조작법 1 → 조작법 2
    public void ShowTutorial2()
    {
        tutorialPanel1.SetActive(false);
        tutorialPanel2.SetActive(true);
    }


    // 조작법 2 → 조작법 1
    public void ShowTutorial1()
    {
        tutorialPanel2.SetActive(false);
        tutorialPanel1.SetActive(true);
    }


    // 조작법 2 → 이름 입력 Scene
    public void OpenNameInputScene()
    {
        SceneManager.LoadScene(nameInputSceneName);
    }
}
