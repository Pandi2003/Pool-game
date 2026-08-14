using UnityEngine;

public class GameRulesManager : MonoBehaviour
{
    [Header("Referencias")]
    public GameManager gameManager;
    public GameModeManager gameModeManager;
    public TurnManager turnManager;

    public bool IsShotActive { get; private set; }
    public event System.Action OnPlayerReadyForBlack;

    // Variables para las faltas
    private bool foulOccurredThisShot = false;
    private BallIdentity firstHitBall;

    // Variables para verificar el contacto con rieles
    private bool cushionHitAfterFirstContact;
    private bool firstContactOccurred;

    // Variables para controlar el flujo después de embocar una bola
    private bool shouldContinueAfterPocket = false;
    private bool turnAlreadySwitched = false;

    private void Awake() {
        if (gameManager == null) gameManager = GetComponent<GameManager>();
        if (gameModeManager == null) gameModeManager = FindObjectOfType<GameModeManager>();
        if (turnManager == null) turnManager = FindObjectOfType<TurnManager>();
    }

    public void StartShot() {
        IsShotActive = true;
        cushionHitAfterFirstContact = false;
        firstContactOccurred = false;
        foulOccurredThisShot = false;
        shouldContinueAfterPocket = false;
        turnAlreadySwitched = false;
        foreach (BallIdentity ball in gameModeManager.allBalls) {
            if (ball != null) ball.ResetHitReport();
        }
        if (gameManager.whiteBall != null) {
            gameManager.whiteBall.GetComponent<BallIdentity>().ResetHitReport();
        }
    }

    public void EndShot() {
        if (gameManager.IsGameOver) return;
        IsShotActive = false;
        if (gameManager.isPracticeMode) return;

        // Regla de 9-ball: tocar un riel después del primer contacto
        if (gameModeManager.gameMode == GameMode.NineBall) {
            if (firstContactOccurred && !cushionHitAfterFirstContact && !turnAlreadySwitched) {
                ApplyFoul("No cushion hit after first contact");
            }
        }

        if (foulOccurredThisShot && !turnAlreadySwitched && !gameManager.IsGameOver) {
            string reason = "Foul committed";
            if (gameModeManager.gameMode == GameMode.NineBall) {
                int lowest = GetLowestBallNumberOnTable();
                reason = $"Must hit the lowest ball (ball {lowest})";
            } else {
                if (firstHitBall != null && firstHitBall.type == BallIdentity.BallType.Black) {
                    reason = "Hit the black ball first";
                } else {
                    reason = "Hit a ball from the wrong group";
                }
            }
            ApplyFoul(reason);
        }

        if (!foulOccurredThisShot && !turnAlreadySwitched) {
            Player current = turnManager.GetCurrentPlayer();
            if (current.consecutiveFouls > 0) {
                current.ResetFouls();
                gameManager.OnTurnChanged();
            }
        }

        // Cambiar turno
        if (!turnAlreadySwitched && !shouldContinueAfterPocket) {
            turnManager.SwitchTurn();
        }

        // Reset flags
        turnAlreadySwitched = false;
        shouldContinueAfterPocket = false;
        firstContactOccurred = false;
        cushionHitAfterFirstContact = false;
        foulOccurredThisShot = false;
    }

    private void ApplyFoul(string foulReason) {
        Player current = turnManager.GetCurrentPlayer();
        current.AddFoul();
        gameManager.OnTurnChanged();

        turnManager.SwitchTurn();
        Player nextPlayer = turnManager.GetCurrentPlayer();

        if (current.consecutiveFouls >= 3) {
            gameManager.EndGame($"{current.playerName} loses by 3 consecutive fouls.\n{nextPlayer.playerName}");
            return;
        }
        gameManager.ShowFoulMessage(foulReason, nextPlayer.playerName, () => {
            gameManager.GiveBallInHand();
        });
        
        turnAlreadySwitched = true;
        foulOccurredThisShot = false;
    }

    public void OnFirstHit(BallIdentity hitBall) {
        if (gameManager.isPracticeMode) return;
        if (hitBall == null) return;

        firstContactOccurred = true;
        bool isValid = true;
        firstHitBall = hitBall;

        switch (gameModeManager.gameMode) {
            case GameMode.FifteenBall:
                isValid = IsEightBallFirstHitValid(hitBall);
                break;
            case GameMode.NineBall:
                isValid = IsNineBallFirstHitValid(hitBall);
                break;
        }
        if (!isValid) {
            foulOccurredThisShot = true;
        }
    }

    public bool OnBallPocketed(BallIdentity ball) {
        if (gameManager.isPracticeMode) return false;

        switch (gameModeManager.gameMode) {
            case GameMode.FifteenBall:
                HandleEightBallPocketed(ball);
                break;
            case GameMode.NineBall:
                return HandleNineBallPocketed(ball);
        }
        return false;
    }

    public void ReportCushionHit() {
        if (IsShotActive && !cushionHitAfterFirstContact)
            cushionHitAfterFirstContact = true;
    }

    public void ResetShotState() {
        IsShotActive = false;
    }

    // -------------------------------- Reglas específicas por modo --------------------------------
    // -------------------------------- 8 Ball (15 bolas)           --------------------------------

    private bool IsEightBallFirstHitValid(BallIdentity hitBall) {
        Player current = turnManager.GetCurrentPlayer();

        // Solo golpear la negra directa si es la última bola del grupo
        if (hitBall.type == BallIdentity.BallType.Black) {
            if (current.assignedGroup != BallIdentity.BallType.White && AreAllGroupBallsPocketed(current.assignedGroup)) {
                return true;
            } else {
                return false;
            }
        }

        if (current.assignedGroup == BallIdentity.BallType.White) return true;

        return hitBall.type == current.assignedGroup;
    }

    private void HandleEightBallPocketed(BallIdentity ball) {
        Player current = turnManager.GetCurrentPlayer();

        // --- Bola negra ---
        if (ball.type == BallIdentity.BallType.Black) {
            if (AreAllGroupBallsPocketed(current.assignedGroup)) {
                gameManager.EndGame(current.playerName);
            } else {
                gameManager.EndGame(current.playerName == turnManager.players[0].playerName ? turnManager.players[1].playerName : turnManager.players[0].playerName);
            }
            return;
        }

        // --- Sólida o rayada ---
        if (ball.type == BallIdentity.BallType.Solid || ball.type == BallIdentity.BallType.Striped) {
            // Primera bola que mete: asigna grupo
            if (current.assignedGroup == BallIdentity.BallType.White) {
                turnManager.AssignGroupToCurrentPlayer(ball.type);
                shouldContinueAfterPocket = true;
                return;
            }

            // Ya tiene grupo: si es su grupo, sigue jugando
            if (ball.type == current.assignedGroup) {
                shouldContinueAfterPocket = true;
                // Comprobar si ya no quedan más bolas de su grupo
                if (AreAllGroupBallsPocketed(current.assignedGroup)) {
                    OnPlayerReadyForBlack?.Invoke();
                }
                return;
            }

            // Si mete una bola del grupo contrario -> falta
            ApplyFoul("Pocketed opponent's ball");
        }
    }

    public bool AreAllGroupBallsPocketed(BallIdentity.BallType group) {
        if (group == BallIdentity.BallType.White) return false;

        foreach (BallIdentity b in gameModeManager.allBalls) {
            if (b == null) continue;
            if (b.type == group && b.state != BallIdentity.BallState.Pocketed)
                return false;
        }
        return true;
    }

    public bool IsCurrentPlayerReadyForBlack() {
        if (gameManager.isPracticeMode) return false;
        if (gameModeManager.gameMode != GameMode.FifteenBall) return false;

        Player current = turnManager.GetCurrentPlayer();
        if (current.assignedGroup == BallIdentity.BallType.White) return false;
        return AreAllGroupBallsPocketed(current.assignedGroup);
    }

    // -------------------------------- 9 Ball (9 bolas)           --------------------------------

    private bool IsNineBallFirstHitValid(BallIdentity hitBall) {
        if (hitBall == null) return false;
        int lowest = GetLowestBallNumberOnTable();
        return hitBall.number == lowest;
    }

    private bool HandleNineBallPocketed(BallIdentity ball) {
        if (ball.number == 9) {
            if (foulOccurredThisShot) {
                gameManager.RespawnBall(9);
                ApplyFoul("9-ball pocketed on a foul");
                return true;
            }
            gameManager.EndGame(turnManager.GetCurrentPlayer().playerName);
            return false;
        } else {
            // Si mete otra bola, sigue jugando
            shouldContinueAfterPocket = true;
            return false;
        }
    }

    public int GetLowestBallNumberOnTable() {
        int lowest = 10;
        foreach (BallIdentity ball in gameModeManager.allBalls) {
            if (ball == null) continue;
            if (ball.state == BallIdentity.BallState.Pocketed) continue;
            if (ball.type == BallIdentity.BallType.White) continue;
            if (ball.number < lowest) lowest = ball.number;
        }
        return lowest;
    }

    public void ResetRulesState() {
        IsShotActive = false;
        cushionHitAfterFirstContact = false;
        firstContactOccurred = false;
        foulOccurredThisShot = false;
        shouldContinueAfterPocket = false;
        turnAlreadySwitched = false;
    }

    public void RegisterCushionHit() {
        if (IsShotActive && !cushionHitAfterFirstContact) {
            cushionHitAfterFirstContact = true;
        }
    }
}