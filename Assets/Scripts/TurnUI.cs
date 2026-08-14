using UnityEngine;
using TMPro;

public class TurnUI : MonoBehaviour
{
    public TurnManager turnManager;
    public GameManager gameManager;
    public TMP_Text turnText;
    public TMP_Text groupText;

    void Start() {
        if (turnManager == null) turnManager = FindObjectOfType<TurnManager>();
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();

        if (turnManager != null) turnManager.OnTurnChanged += RefreshUI;
        if (gameManager.rulesManager != null) gameManager.rulesManager.OnPlayerReadyForBlack += RefreshUI;
        
        RefreshUI();
    }

    public void RefreshUI() {
        if (turnManager == null || gameManager == null || gameManager.gameModeManager == null) return;

        Player current = turnManager.GetCurrentPlayer();
        if (current == null) return;
        if (turnText != null) turnText.text = $"Turn: {current.playerName}";
        if (groupText == null) return;

        if (gameManager.gameModeManager.gameMode == GameMode.FifteenBall) {
            if (current.assignedGroup == BallIdentity.BallType.White) {
                    groupText.text = "Group: No Group";
                    groupText.color = Color.white;
                } else if (gameManager.rulesManager != null && gameManager.rulesManager.IsCurrentPlayerReadyForBlack()) {
                    groupText.text = "Group: Ready for Black";
                    groupText.color = Color.white;
                } else {
                    string groupName = (current.assignedGroup == BallIdentity.BallType.Solid) ? "Solid" : "Striped";
                    groupText.text = $"Group: {groupName}";
                    groupText.color = Color.white;
                }
            } else if (gameManager.gameModeManager.gameMode == GameMode.NineBall) {
                int lowestBall = gameManager.rulesManager.GetLowestBallNumberOnTable();
                if (lowestBall <= 9) {
                    groupText.text = $"Target: Ball {lowestBall}";
                } else {
                    groupText.text = "Target: None";
                }
                groupText.color = Color.white;
            }else {
                groupText.text = "";
            }
        }

    private void OnDestroy() {
        if (turnManager != null) turnManager.OnTurnChanged -= RefreshUI;
        if (gameManager != null && gameManager.rulesManager != null) {
            gameManager.rulesManager.OnPlayerReadyForBlack -= RefreshUI;
        }
    }
}