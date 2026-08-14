using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public const string SELECTED_MODE = "SelectedMode";
    public const string IS_PRACTICE = "IsPractice";

    public void OnPracticeMode() {
        PlayerPrefs.SetInt(IS_PRACTICE, 1);
        PlayerPrefs.SetInt(SELECTED_MODE, (int)GameMode.FifteenBall);
        LoadGameScene();
    }

    public void On8BallMode() {
        PlayerPrefs.SetInt(IS_PRACTICE, 0);
        PlayerPrefs.SetInt(SELECTED_MODE, (int)GameMode.FifteenBall);
        LoadGameScene();
    }

    public void On9BallMode() {
        PlayerPrefs.SetInt(IS_PRACTICE, 0);
        PlayerPrefs.SetInt(SELECTED_MODE, (int)GameMode.NineBall);
        LoadGameScene();
    }

    private void LoadGameScene() {
        SceneManager.LoadScene("GameplayScene");
    }

    public void QuitGame() {
        Application.Quit();
    }
}