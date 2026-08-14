using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BallPlacementUI : MonoBehaviour
{
    public GameManager gameManager;

    public Transform content;
    public GameObject buttonPrefab;

    private bool isGenerating = false;

    void OnEnable() {
        GenerateButtons();
    }

    public void TogglePanel() {
        gameObject.SetActive(!gameObject.activeSelf);

        if (gameObject.activeSelf) {
            GenerateButtons();
        }
    }

    public void GenerateButtons() {
        if (isGenerating) return;
        isGenerating = true;

        foreach (Transform child in content) {
            Destroy(child.gameObject);
        }

        // Bola blanca
        CreateButton("White", gameManager.whiteBall.GetComponent<BallIdentity>());

        // Resto de bolas
        foreach (BallIdentity ball in gameManager.gameModeManager.allBalls) {
            if (ball == null) continue;
            if (!ball.gameObject.activeSelf || ball.state == BallIdentity.BallState.Pocketed) continue;

            CreateButton("Ball " + ball.number, ball);
        }
        isGenerating = false;
    }

    void CreateButton(string label, BallIdentity ball) {
        GameObject btnObj = Instantiate(buttonPrefab, content);
        btnObj.SetActive(true);

        TMP_Text txt = btnObj.GetComponentInChildren<TMP_Text>();
        txt.text = label;
        txt.enabled = true;

        Image img = btnObj.GetComponent<Image>();
        img.enabled = true;

        Button btn = btnObj.GetComponent<Button>();
        btn.enabled = true;
        btn.interactable = true;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => { gameManager.StartBallPlacement(ball); });
    }
}