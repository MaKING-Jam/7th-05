using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Text.RegularExpressions;

public class NameInputController : MonoBehaviour
{
    [Header("Name Input")]
    [SerializeField] private TMP_InputField nameInput;

    [Header("Error Message")]
    [SerializeField] private TMP_Text errorMessage;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameSceneName = "GameScene";


    private void Start()
    {
        // 오류 메시지 초기화
        if (errorMessage != null)
        {
            errorMessage.text = "";
        }

        // 이름 입력창에 자동으로 포커스 설정
        if (nameInput != null)
        {
            nameInput.ActivateInputField();
        }
    }


    // 이전 버튼: 조작법 2 화면으로 돌아가기
    public void BackToTutorial2()
    {
        Debug.Log("이름 입력 화면 → 조작법 2 복귀 요청");

        // MainMenuController에서 복귀 화면을 확인하도록 저장
        PlayerPrefs.SetInt("ReturnToTutorial2", 1);
        PlayerPrefs.Save();

        // MainMenu 씬으로 이동
        SceneManager.LoadScene(mainMenuSceneName);
    }


    // 게임 시작 버튼
    public void StartGame()
    {
        // InputField 연결 확인
        if (nameInput == null)
        {
            Debug.LogError("NameInputController: Name Input이 연결되지 않았습니다.");
            return;
        }

        // 입력한 이름 가져오기
        string playerName = nameInput.text.Trim();

        // 이름 입력 여부 확인
        if (string.IsNullOrEmpty(playerName))
        {
            ShowError("이름을 입력해 주세요.");
            nameInput.ActivateInputField();
            return;
        }

        // 영어 알파벳만 허용
        if (!Regex.IsMatch(playerName, @"^[a-zA-Z]+$"))
        {
            ShowError("영어만 입력할 수 있습니다.");
            nameInput.ActivateInputField();
            return;
        }

        // 플레이어 이름 저장
        PlayerPrefs.SetString("PlayerName", playerName);
        PlayerPrefs.Save();

        Debug.Log("플레이어 이름 저장 완료: " + playerName);

        // 게임 Scene 이름 확인
        if (string.IsNullOrEmpty(gameSceneName))
        {
            Debug.LogError("게임 Scene 이름이 설정되지 않았습니다.");
            return;
        }

        // 실제 게임 Scene으로 이동
        SceneManager.LoadScene(gameSceneName);
    }


    // 오류 메시지 표시
    private void ShowError(string message)
    {
        if (errorMessage != null)
        {
            errorMessage.text = message;
        }

        Debug.LogWarning(message);
    }
}
