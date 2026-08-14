using UnityEngine;
using UnityEngine.EventSystems;

public class CueController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cue;
    public Transform whiteBall;
    public Camera playerCamera;
    public GameModeManager gameModeManager;

    [Header("Configuración")]
    public float cueDistance = 0.8f;
    public float maxPower = 5f;
    public float powerSensitivity = 0.5f;
    public float minPower = 0.001f;
    public bool isAiming = true;
    public float maxPullBack = 0.5f;
    public float aimSmoothing = 1.0f;
    private Vector3 smoothedAimDirection;

    [Header("Confirmación de tiro")]
    public GameObject confirmationPanel;
    public float holdTimeToConfirm = 0.5f;
    private bool isConfirming = false;
    private float timeAtMaxPower = 0f;
    private bool wasAtMaxPower = false;

    [Header("UI")]
    public PowerBarUI powerBarUI;

    private float currentPower = 0f;
    private bool isCharging = false;
    private Vector3 aimDirection;

    void Start() {
        if (playerCamera == null) playerCamera = Camera.main;
        
        Collider cueCollider = cue.GetComponent<Collider>();
        if (cueCollider != null && gameModeManager != null) {
            foreach (BallIdentity ball in gameModeManager.allBalls) {
                if (ball == null) continue;

                // Ignorar todas excepto la blanca
                if (ball.type != BallIdentity.BallType.White) {
                    Collider ballCollider = ball.GetComponent<Collider>();
                    if (ballCollider != null) {
                        Physics.IgnoreCollision(cueCollider, ballCollider, true);
                    }
                }
            }
        }
    }

    void Update() {
        if (!cue.gameObject.activeSelf) return;
        if (!isAiming) return;

        if (!isCharging && !isConfirming) HandleAiming();
        HandleInput();
    }

    void HandleAiming() {
        Plane plane = new Plane(Vector3.up, whiteBall.position);
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Vector3 rawAimDirection = aimDirection;

        if (plane.Raycast(ray, out float distance)) {
            Vector3 hitPoint = ray.GetPoint(distance);
            rawAimDirection = (hitPoint - whiteBall.position).normalized;
            rawAimDirection.y = 0;
        } else {
            if (rawAimDirection == Vector3.zero) rawAimDirection = Vector3.forward;
        }

        // Suavizado de la dirección
        if (smoothedAimDirection == Vector3.zero) {
            smoothedAimDirection = rawAimDirection;
        } else {
            smoothedAimDirection = Vector3.Lerp(smoothedAimDirection, rawAimDirection, aimSmoothing);
        }
        smoothedAimDirection.Normalize();
        aimDirection = smoothedAimDirection;
        cue.position = whiteBall.position - aimDirection * cueDistance;

        Vector3 dirToBall = (whiteBall.position - cue.position).normalized;
        cue.rotation = Quaternion.LookRotation(dirToBall, Vector3.up);
        cue.Rotate(-90, 0, 0);
    }

    void HandleInput() {
        // Ignorar clicks sobre UI
        if (EventSystem.current.IsPointerOverGameObject()) {
            if (isCharging) {
                isCharging = false;
                currentPower = 0f;
                if (powerBarUI != null) powerBarUI.HideBar();
            }
            return;
        }

        if (Input.GetMouseButtonDown(0)) {
            StartCharging();
        }

        if (isCharging && Input.GetMouseButton(0)) {
            ChargeShot();
        }

        if (isCharging && Input.GetMouseButtonUp(0)) {
            StopCharging();
            FindObjectOfType<GameManager>().SaveState();
            Shoot();
        }
    }

    void StartCharging(){
        isCharging = true;
        isConfirming = false;
        wasAtMaxPower = false;
        timeAtMaxPower = 0f;
        currentPower = 0f;

        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (powerBarUI != null) powerBarUI.UpdatePower(0f);
    }

    void ChargeShot() {
        if (isConfirming) return;

        currentPower += Time.deltaTime * maxPower * powerSensitivity;
        currentPower = Mathf.Clamp(currentPower, 0f, maxPower);

        float pullBack = (currentPower / maxPower) * maxPullBack;
        cue.position = whiteBall.position - aimDirection * (cueDistance + pullBack);

        float normalizedPower = currentPower / maxPower;
        if (powerBarUI != null) powerBarUI.UpdatePower(normalizedPower);

        // Detectar si alcanzamos la potencia máxima
        if (currentPower >= maxPower - 0.01f) {
            if (!wasAtMaxPower) {
                wasAtMaxPower = true;
                timeAtMaxPower = 0f;
            } else {
                timeAtMaxPower += Time.deltaTime;
                if (timeAtMaxPower >= holdTimeToConfirm && !isConfirming) {
                    // Mostrar panel de confirmación
                    isConfirming = true;
                    if (confirmationPanel != null) confirmationPanel.SetActive(true);
                    // Congelar la posición del taco en el máximo retroceso
                    cue.position = whiteBall.position - aimDirection * (cueDistance + maxPullBack);
                }
            }
        } else {
            wasAtMaxPower = false;
            timeAtMaxPower = 0f;
        }
    }

    void StopCharging() {
        isCharging = false;
        if (!isConfirming) {
            if (powerBarUI != null) powerBarUI.HideBar();
            FindObjectOfType<GameManager>().SaveState();
            Shoot();
        }
    }

    void Shoot() {
        if (isConfirming) return;

        float finalPower = Mathf.Max(currentPower, minPower);
        Rigidbody rb = whiteBall.GetComponent<Rigidbody>();
        if (rb != null) rb.AddForce(aimDirection * finalPower, ForceMode.Impulse);

        isAiming = false;
        cue.gameObject.SetActive(false);

        if (powerBarUI != null) powerBarUI.HideBar();
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        isConfirming = false;

        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null) gm.StartShot();
    }

    public void ResetAiming() {
        cue.gameObject.SetActive(true);
        isAiming = true;
        isCharging = false;
        isConfirming = false;
        wasAtMaxPower = false;
        timeAtMaxPower = 0f;
        currentPower = 0f;
        if (confirmationPanel != null) confirmationPanel.SetActive(false);

        aimDirection = playerCamera.transform.forward;
        aimDirection.y = 0;
        if (aimDirection == Vector3.zero) aimDirection = Vector3.forward;

        smoothedAimDirection = aimDirection;
        cue.position = whiteBall.position - aimDirection * cueDistance;
        Vector3 dirToBall = (whiteBall.position - cue.position).normalized;
        cue.rotation = Quaternion.LookRotation(dirToBall, Vector3.up);
        cue.Rotate(-90, 0, 0);

        isCharging = false;
        currentPower = 0f;
        if (powerBarUI != null) powerBarUI.HideBar();
    }

    public void ConfirmShot() {
        if (!isConfirming) return;
        
        isConfirming = false;
        if (confirmationPanel != null) confirmationPanel.SetActive(false);

        FindObjectOfType<GameManager>().SaveState();
        Shoot();
    }

    public void CancelShot() {
        if (!isConfirming) return;
        
        isConfirming = false;
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        
        ResetAiming();
    }
}