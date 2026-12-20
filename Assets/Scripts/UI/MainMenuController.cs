using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu Panel")]
    [SerializeField] private GameObject mainPanel;

    [Header("Tutorial Panels")]
    [SerializeField] private GameObject tutorialPanel1;
    [SerializeField] private GameObject tutorialPanel2;

    [Header("Scene Settings")]
    [SerializeField] private string nameInputSceneName = "NameInputScene";


    // 게임 실행 시 최초 화면 설정
    private void Start()
    {
        // Inspector 연결 상태 확인
        if (mainPanel == null ||
            tutorialPanel1 == null ||
            tutorialPanel2 == null)
        {
            Debug.LogError(
                "MainMenuController: Panel이 연결되지 않았습니다. Inspector를 확인하세요."
            );
            return;
        }

        // 최초에는 메인 화면만 표시
        mainPanel.SetActive(true);
        tutorialPanel1.SetActive(false);
        tutorialPanel2.SetActive(false);

        // [김유나] 이름 입력 화면에서 [이전]으로 돌아오면 조작법 2부터 (NameInputController.BackToTutorial2 가 저장)
        if (PlayerPrefs.GetInt("ReturnToTutorial2", 0) == 1)
        {
            PlayerPrefs.DeleteKey("ReturnToTutorial2");
            ShowTutorial2();
        }

        Debug.Log("메인 화면 초기화 완료");
    }


    // 메인 화면 → 조작법 1
    public void OpenTutorial()
    {
        Debug.Log("메인 화면 → 조작법 1");

        mainPanel.SetActive(false);
        tutorialPanel1.SetActive(true);
        tutorialPanel2.SetActive(false);
    }


    // 조작법 1 → 조작법 2
    public void ShowTutorial2()
    {
        Debug.Log("조작법 1 → 조작법 2");

        mainPanel.SetActive(false);
        tutorialPanel1.SetActive(false);
        tutorialPanel2.SetActive(true);
    }


    // 조작법 2 → 조작법 1
    public void ShowTutorial1()
    {
        Debug.Log("조작법 2 → 조작법 1");

        mainPanel.SetActive(false);
        tutorialPanel1.SetActive(true);
        tutorialPanel2.SetActive(false);
    }


    // 조작법 2 → 이름 입력 Scene
    public void OpenNameInputScene()
    {
        Debug.Log("이름 입력 Scene으로 이동");

        if (string.IsNullOrEmpty(nameInputSceneName))
        {
            Debug.LogError("이름 입력 Scene 이름이 설정되지 않았습니다.");
            return;
        }

        SceneManager.LoadScene(nameInputSceneName);
    }


    // [김유나] 게임 종료 버튼 (StopButton 이 연결돼 있는데 함수가 없었음). 웹에선 탭을 못 닫으니 아무것도 안 함
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
        Application.Quit();
#endif
    }


    // 메인 화면으로 돌아가기
    public void ReturnToMainMenu()
    {
        Debug.Log("메인 화면으로 돌아가기");

        mainPanel.SetActive(true);
        tutorialPanel1.SetActive(false);
        tutorialPanel2.SetActive(false);
    }
}
