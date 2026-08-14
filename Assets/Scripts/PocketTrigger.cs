using UnityEngine;

public class PocketTrigger : MonoBehaviour
{
    [Header("Configuración")]
    public GameManager gameManager;

    void Start() {
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
    }

    void OnTriggerEnter(Collider other) {
        if (!other.CompareTag("Ball")) return;

        BallIdentity ballIdentity = other.GetComponent<BallIdentity>();
        if (ballIdentity == null) {
            Debug.LogError($"La bola {other.name} no tiene el componente BallIdentity. No se puede procesar.");
            return;
        }

        // Notificar al GameManager con la identidad completa
        if (gameManager != null) {
            gameManager.OnBallPocketed(ballIdentity, other.gameObject);
        } else {
            Debug.LogWarning("GameManager no asignado. La bola se desactiva.");
        }
    }
}