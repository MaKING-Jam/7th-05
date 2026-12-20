using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu Panel")]
    [SerializeField] private GameObject mainPanel;

    [Header("Tutorial Panels")]
    [SerializeField] private GameObject tutorialPanel0;
    [SerializeField] private GameObject tutorialPanel1;
    [SerializeField] private GameObject tutorialPanel2;

    [Header("Scene Settings")]
    [SerializeField] private string nameInputSceneName = "NameInputScene";


    // 게임 실행 시 최초 화면 설정
    private void Start()
    {
        // Inspector 연결 상태 확인
        if (mainPanel == null ||
            tutorialPanel0 == null ||
            tutorialPanel1 == null ||
            tutorialPanel2 == null)
        {
            Debug.LogError(
                "MainMenuController: Panel이 연결되지 않았습니다. Inspector를 확인하세요."
            );
            return;
        }

        // 최초에는 메인 화면만 표시
        ShowOnlyPanel(mainPanel);

        Debug.Log("메인 화면 초기화 완료");
    }


    // 지정한 패널 하나만 활성화
    private void ShowOnlyPanel(GameObject targetPanel)
    {
        mainPanel.SetActive(targetPanel == mainPanel);

        tutorialPanel0.SetActive(targetPanel == tutorialPanel0);
        tutorialPanel1.SetActive(targetPanel == tutorialPanel1);
        tutorialPanel2.SetActive(targetPanel == tutorialPanel2);
    }


    // 메인 화면 → 게임 목표 설명
    public void OpenTutorial()
    {
        Debug.Log("메인 화면 → 게임 목표 설명");

        ShowOnlyPanel(tutorialPanel0);
    }


    // 게임 목표 설명 → 메인 화면
    public void ReturnToMainMenu()
    {
        Debug.Log("게임 목표 설명 → 메인 화면");

        ShowOnlyPanel(mainPanel);
    }


    // 게임 목표 설명 → 조작법 1
    public void ShowTutorial1()
    {
        Debug.Log("게임 목표 설명 → 조작법 1");

        ShowOnlyPanel(tutorialPanel1);
    }


    // 조작법 1 → 게임 목표 설명
    public void ShowTutorial0()
    {
        Debug.Log("조작법 1 → 게임 목표 설명");

        ShowOnlyPanel(tutorialPanel0);
    }


    // 조작법 1 → 조작법 2
    public void ShowTutorial2()
    {
        Debug.Log("조작법 1 → 조작법 2");

        ShowOnlyPanel(tutorialPanel2);
    }


    // 조작법 2 → 조작법 1
    public void ReturnToTutorial1()
    {
        Debug.Log("조작법 2 → 조작법 1");

        ShowOnlyPanel(tutorialPanel1);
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
}
