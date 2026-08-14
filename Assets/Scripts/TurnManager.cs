using System.Collections.Generic;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [Header("Referencias")]
    public GameManager gameManager;
    public GameRulesManager rulesManager;

    [Header("Jugadores")]
    public List<Player> players = new List<Player>();
    private int currentPlayerIndex = 0;
    public int CurrentPlayerIndex => currentPlayerIndex;

    public event System.Action OnTurnChanged;

    void Awake() {
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
        if (rulesManager == null) rulesManager = FindObjectOfType<GameRulesManager>();

        // Si no hay jugadores, crea dos por defecto
        if (players.Count == 0) {
            players.Add(new Player { playerName = "Jugador 1" });
            players.Add(new Player { playerName = "Jugador 2" });
        }
    }

    public Player GetCurrentPlayer() => players[currentPlayerIndex];

    public void SwitchTurn() {
        if (gameManager != null && gameManager.IsGameOver) return;
        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        OnTurnChanged?.Invoke();
    }

    public void ResetTurns() {
        currentPlayerIndex = 0;
        OnTurnChanged?.Invoke();
    }

    // Para 8-ball: asigna grupo a un jugador cuando mete su primera bola
    public void AssignGroupToCurrentPlayer(BallIdentity.BallType group) {
        if (GetCurrentPlayer().assignedGroup == BallIdentity.BallType.White) {
            GetCurrentPlayer().assignedGroup = group;

            // Asignar el grupo contrario al otro jugador
            foreach (var p in players) {
                if (p != GetCurrentPlayer() && p.assignedGroup == BallIdentity.BallType.White) {
                    p.assignedGroup = (group == BallIdentity.BallType.Solid) ? BallIdentity.BallType.Striped : BallIdentity.BallType.Solid;
                }
            }
        }
    }

    public void ResetGroups() {
        foreach (var p in players) {
            p.assignedGroup = BallIdentity.BallType.White;
        }
    }
}