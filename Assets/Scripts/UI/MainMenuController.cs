using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private GameObject mainPanel;

    [Header("Tutorial Panels")]
    [SerializeField] private GameObject tutorialPanel1;
    [SerializeField] private GameObject tutorialPanel2;

    [Header("Name Panel")]
    [SerializeField] private GameObject namePanel;
    [SerializeField] private TMP_InputField nameInput;

    [Header("Game Scene")]
    [SerializeField] private string gameSceneName = "GameScene";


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


    // 조작법 2 → 이름 입력 화면
    public void OpenNamePanel()
    {
        tutorialPanel2.SetActive(false);
        namePanel.SetActive(true);
    }


    // 이름 입력 화면 → 조작법 2
    public void BackToTutorial2()
    {
        namePanel.SetActive(false);
        tutorialPanel2.SetActive(true);
    }


    // 이름 입력 → 실제 게임 시작
    public void StartGame()
    {
        string playerName = nameInput.text.Trim();

        if (string.IsNullOrEmpty(playerName))
        {
            Debug.LogWarning("이름을 입력해 주세요.");
            nameInput.ActivateInputField();
            return;
        }

        PlayerPrefs.SetString("PlayerName", playerName);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameSceneName);
    }
}
