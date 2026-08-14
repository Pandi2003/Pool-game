using UnityEngine;

public class BallIdentity : MonoBehaviour
{
    public enum BallType {
        White,      // Blanca (0)
        Solid,      // Lisa (1-7)
        Striped,    // Rayada (9-15)
        Black       // Negra (8)
    }

    public BallType type;
    [Range(0, 15)] public int number;
    public enum BallState { OnTable, Pocketed }
    public BallState state = BallState.OnTable;

    private float lastHitTime = 0f;
    private float hitCooldown = 0.05f;
    private float startTime;
    private bool hasReportedHit = false;

    void Start() {
        startTime = Time.time;
    }

    void OnCollisionEnter(Collision collision) {
        // Ignorar colisiones durante los primeros 0.5 segundos
        if (Time.time < startTime + 0.5f) return;

        GameManager gm = FindObjectOfType<GameManager>();
        if (gm == null) return;

        if (gm != null && gm.rulesManager != null && collision.collider.CompareTag("Cushion")) {
            gm.rulesManager.RegisterCushionHit();
        }

        BallIdentity otherBall = collision.gameObject.GetComponent<BallIdentity>();
        if (otherBall != null && Time.time > lastHitTime + hitCooldown) {
            lastHitTime = Time.time;
            gm.PlaySound(gm.ballHitSound, 0.5f, 0f);
        }

        // Reglas para la primera bola golpeada
        if (gm.rulesManager != null && gm.rulesManager.IsShotActive) {
            if (this.type == BallType.White && !hasReportedHit) {
                hasReportedHit = true;
                gm.rulesManager.OnFirstHit(otherBall);
            } else if (otherBall != null && otherBall.type == BallType.White && !otherBall.hasReportedHit) {
                otherBall.hasReportedHit = true;
                gm.rulesManager.OnFirstHit(this);
            }
        }
    }

    public void ResetHitReport() {
        hasReportedHit = false;
    }
}