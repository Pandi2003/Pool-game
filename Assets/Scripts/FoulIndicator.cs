using UnityEngine;
using UnityEngine.UI;

public class FoulIndicatorUI : MonoBehaviour
{
    public Image[] player1Icons;
    public Image[] player2Icons;
    public Color normalColor = Color.gray;
    public Color foulColor = Color.red;

    public void SetPlayerFouls(int playerIndex, int foulCount) {
        Image[] icons = (playerIndex == 0) ? player1Icons : player2Icons;
        Image[] rivalIcons = (playerIndex == 0) ? player2Icons : player1Icons;

        for (int i = 0; i< icons.Length; i++) {
            rivalIcons[i].enabled = false;
        }
        for (int i = 0; i < icons.Length; i++) {
            icons[i].enabled = true;
            icons[i].color = (i < foulCount) ? foulColor : normalColor;
        }
    }
}