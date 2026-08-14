using UnityEngine;

public class AimPrediction : MonoBehaviour
{
    [Header("Referencias")]
    public Transform whiteBall;
    public Transform cue;
    private GameManager gameManager;
    private GameRulesManager rulesManager;
    private TurnManager turnManager;

    [Header("Líneas")]
    public LineRenderer mainLine;
    public LineRenderer secondaryLine;
    public LineRenderer hitBallLine;
    public Color validColor = Color.white;
    public Color foulColor = Color.red;

    [Header("Configuración")]
    public float maxDistance = 10f;
    public float ballRadius = 0.028f;
    public float secondaryLength = 1.5f;

    void Awake() {
        gameManager = FindObjectOfType<GameManager>();
        rulesManager = FindObjectOfType<GameRulesManager>();
        turnManager = FindObjectOfType<TurnManager>();
    }

    void Update() {
        if (gameManager != null && gameManager.isPlacingBall) {
            mainLine.enabled = false;
            secondaryLine.enabled = false;
            hitBallLine.enabled = false;
            return;
        }

        bool cueActive = cue.gameObject.activeSelf;
        bool isShotActive = gameManager != null && gameManager.rulesManager != null && gameManager.rulesManager.IsShotActive;
        mainLine.enabled = cueActive && !isShotActive;
        secondaryLine.enabled = cueActive && !isShotActive;
        hitBallLine.enabled = cueActive && !isShotActive;
        if (!cueActive || isShotActive) return;

        DrawPrediction();
    }

    void DrawPrediction() {
        // Dirección del taco
        Vector3 direction = -cue.up;

        RaycastHit hit;

        bool hasHit = Physics.SphereCast(
            whiteBall.position,
            ballRadius,
            direction,
            out hit,
            maxDistance
        );

        bool isFoul = false;
        if (hasHit && gameManager != null && !gameManager.isPracticeMode) {
            BallIdentity hitBall = hit.collider.GetComponent<BallIdentity>();
            if (hitBall != null) {
                isFoul = IsShotFoul(hitBall);
            }
        }

        Color lineColor = isFoul ? foulColor : validColor;
        mainLine.startColor = lineColor;
        mainLine.endColor = lineColor;
        secondaryLine.startColor = lineColor;
        secondaryLine.endColor = lineColor;

        if (hasHit) {
            // Línea principal
            mainLine.positionCount = 2;
            mainLine.SetPosition(0, whiteBall.position);
            mainLine.SetPosition(1, hit.point);

            // Línea residual blanca
            Vector3 whiteResidual = Vector3.Reflect(direction, hit.normal);

            secondaryLine.positionCount = 2;
            secondaryLine.SetPosition(0, hit.point);
            secondaryLine.SetPosition(1, hit.point + whiteResidual * secondaryLength);

            // Línea de la bola golpeada
            Rigidbody hitRb = hit.collider.GetComponent<Rigidbody>();

            if (hitRb != null) {
                hitBallLine.positionCount = 2;

                // Dirección de salida de la bola golpeada: desde el centro hacia el punto de impacto
                Vector3 hitBallDirection = (hitRb.position - hit.point).normalized;
                hitBallLine.SetPosition(0, hitRb.position);
                hitBallLine.SetPosition(1, hitRb.position + hitBallDirection * secondaryLength);

                // Color
                BallIdentity identity = hitRb.GetComponent<BallIdentity>();
                if (identity != null) {
                    Renderer r = hitRb.GetComponent<Renderer>();
                    if (r != null && r.materials.Length > 0) {
                        Color c;
                        if (identity.type == BallIdentity.BallType.Solid && r.materials.Length >= 2) {
                            c = r.materials[0].color;
                        } else if (identity.type == BallIdentity.BallType.Striped && r.materials.Length >= 2) {
                            c = r.materials[1].color;
                        } else {
                            c = r.materials[0].color;
                        }
                        hitBallLine.startColor = c;
                        hitBallLine.endColor = c;
                    }
                }
            } else {
                hitBallLine.positionCount = 0;
            }
        } else {
            // Si no golpea nada
            mainLine.positionCount = 2;
            mainLine.SetPosition(0, whiteBall.position);
            mainLine.SetPosition(1, whiteBall.position + direction * maxDistance);
            secondaryLine.positionCount = 0;
            hitBallLine.positionCount = 0;
        }
    }

    private bool IsShotFoul(BallIdentity hitBall) {
        if (gameManager == null || gameManager.isPracticeMode) return false;

        // 9-ball
        if (gameManager.gameModeManager.gameMode == GameMode.NineBall) {
            int lowest = GetLowestBallNumberOnTable();
            return hitBall.number != lowest;
        }

        // 8-ball
        if (gameManager.gameModeManager.gameMode == GameMode.FifteenBall) {
            Player current = turnManager.GetCurrentPlayer();
            // Si no tiene grupo asignado: no puede golpear la negra
            if (current.assignedGroup == BallIdentity.BallType.White) {
                return hitBall.type == BallIdentity.BallType.Black;
            }
            // Si tiene grupo: golpear bola de otro grupo (incluida la negra) es falta, excepto si ya limpió su grupo y golpea la negra
            if (hitBall.type == BallIdentity.BallType.Black) {
                return !rulesManager.AreAllGroupBallsPocketed(current.assignedGroup);
            }
            return hitBall.type != current.assignedGroup;
        }
        return false;
    }

    private int GetLowestBallNumberOnTable() {
        int lowest = 10;
        foreach (BallIdentity ball in gameManager.gameModeManager.allBalls) {
            if (ball == null) continue;
            if (ball.state == BallIdentity.BallState.Pocketed) continue;
            if (ball.type == BallIdentity.BallType.White) continue;
            if (ball.number < lowest) lowest = ball.number;
        }
        return lowest;
    }
}