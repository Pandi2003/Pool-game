using UnityEngine;

public class GameModeUI : MonoBehaviour
{
    public GameObject modePanel;
    public GameModeManager gameModeManager;
    public GameObject ballSelectionPanel;

    bool panelVisible = false;

    public void TogglePanel() {
        panelVisible = !panelVisible;
        ballSelectionPanel.SetActive(false);
        modePanel.SetActive(panelVisible);
    }

    public void Set3Ball() {
        gameModeManager.ChangeMode(GameMode.ThreeBall);
        HidePanel();
    }

    public void Set6Ball() {
        gameModeManager.ChangeMode(GameMode.SixBall);
        HidePanel();
    }

    public void Set9Ball() {
        gameModeManager.ChangeMode(GameMode.NineBall);
        HidePanel();
    }

    public void Set15Ball() {
        gameModeManager.ChangeMode(GameMode.FifteenBall);
        HidePanel();
    }

    void HidePanel() {
        panelVisible = false;
        modePanel.SetActive(false);
    }
}