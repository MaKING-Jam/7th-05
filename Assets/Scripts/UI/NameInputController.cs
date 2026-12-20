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

    [Header("Scene Settings")]
    [SerializeField] private string gameSceneName = "GameScene";


    // 화면 시작 시 초기화
    private void Start()
    {
        // 오류 메시지 초기화
        if (errorMessage != null)
        {
            errorMessage.text = "";
        }

        // 이름 입력창에 포커스 설정
        if (nameInput != null)
        {
            nameInput.ActivateInputField();
        }
    }

    // 게임 시작 버튼
    public void StartGame()
    {
        // InputField 연결 확인
        if (nameInput == null)
        {
            Debug.LogError(
                "NameInputController: Name Input이 연결되지 않았습니다."
            );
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

        // 영어와 숫자만 허용
        if (!Regex.IsMatch(playerName, @"^[a-zA-Z0-9]+$"))
        {
            ShowError("영어와 숫자만 입력할 수 있습니다.");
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
            Debug.LogError(
                "NameInputController: 게임 Scene 이름이 설정되지 않았습니다."
            );
            return;
        }

        // 게임 Scene으로 이동
        Debug.Log("GameScene으로 이동합니다.");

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
