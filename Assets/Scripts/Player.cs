using UnityEngine;

[System.Serializable]
public class Player
{
    public string playerName = "Player";

    // Para 8-ball (Solid / Striped)
    public BallIdentity.BallType assignedGroup = BallIdentity.BallType.White;

    public int score = 0;
    public bool isHuman = true;

    public int consecutiveFouls = 0;
    public void ResetFouls() => consecutiveFouls = 0;
    public void AddFoul() => consecutiveFouls++;
}