using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [Header("Referencias")]
    public CueController cueController;
    public Transform whiteBall;
    public GameModeManager gameModeManager;
    public AimPrediction aimPrediction;
    public GameObject cueRoot;
    public BallPlacementUI ballPlacementUI;
    public GameRulesManager rulesManager;
    public TurnManager turnManager;
    public TurnUI turnUI;

    [Header("Thresholds")]
    public float stopVelocityThreshold = 0.15f;
    public float stopAngularThreshold = 1.0f;

    [Header("Auto Stop")]
    public float maxShotTime = 4.0f;
    public bool forceStopBalls = true;
    private bool waitingForStop = false;
    
    [Header("Posiciones")]
    public Vector3 whiteBallStartPosition = new Vector3(0, 0.08f, -0.05f);
    private bool allowCheckStopped = true;
    private bool isFinishingPlacement = false;

    [Header("Ball In Hand")]
    public bool isPlacingBall = false;
    public GameObject ballSelectionPanel;
    private BallIdentity selectedBall;
    private Coroutine reactivateCoroutine;

    [Header("Limites de la mesa")]
    public float tableMinX = -1.1f;
    public float tableMaxX = 1.1f;
    public float tableMinZ = -2.1f;
    public float tableMaxZ = 2.1f;
    public float tableHeight = 0.08f;

    [Header("Puntuación")]
    public int currentScore = 0;
    public int targetScore = 7;
    private bool isGameOver = false;
    public bool IsGameOver => isGameOver;
    private Coroutine checkStopCoroutine;

    [Header("Historial")]
    public int maxUndoStates = 20;
    private List<TableState> history = new List<TableState>();

    [Header("Cámara")]
    public FPCameraFollow fpCamera;
    private Camera cam;

    [Header("Modo de juego")]
    public bool isPracticeMode = true;

    [Header("Sonidos")]
    public AudioClip ballHitSound;
    public AudioClip pocketSound;
    private AudioSource audioSource;

    [Header("UI")]
    public GameObject modeSelectionButton;
    public GameObject undoButton;
    public GameObject placeBallButton;
    public GameObject playerPanel;
    public GameObject winPanel;
    public TMP_Text winText;
    public Button menuButton;
    public Button restartButton;
    public GameObject pauseMenuPanel;
    public KeyCode pauseKey = KeyCode.Escape;
    private bool isPaused = false;
    public GameObject foulMessagePanel;
    public TMP_Text foulMessageText;
    public float foulMessageDuration = 2.0f;
    public FoulIndicatorUI foulIndicator;

    [System.Serializable]
    public class BallState {
        public BallIdentity ball;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public bool active;
    }

    [System.Serializable]
    public class TableState {
        public List<BallState> balls = new List<BallState>();
    }

    void Awake() {
        // Leer configuración del menú
        if (PlayerPrefs.HasKey(MainMenuManager.IS_PRACTICE)) {
            isPracticeMode = PlayerPrefs.GetInt(MainMenuManager.IS_PRACTICE) == 1;
            int modeIndex = PlayerPrefs.GetInt(MainMenuManager.SELECTED_MODE, (int)GameMode.FifteenBall);
            gameModeManager.gameMode = (GameMode)modeIndex;
            PlayerPrefs.DeleteKey(MainMenuManager.IS_PRACTICE);
            PlayerPrefs.DeleteKey(MainMenuManager.SELECTED_MODE);
        } else {
            isPracticeMode = true;
            gameModeManager.gameMode = GameMode.FifteenBall;
        }
        gameModeManager.SetupGameMode();
        if (turnManager != null) turnManager.ResetTurns();
        if (rulesManager != null) rulesManager.ResetRulesState();

        // Desactivar botones de práctica si no es modo práctica y el de turnos si es práctica
        if (!isPracticeMode) {
            if (modeSelectionButton != null) modeSelectionButton.SetActive(false);
            if (undoButton != null) undoButton.SetActive(false);
            if (placeBallButton != null) placeBallButton.SetActive(false);
            if (menuButton != null) menuButton.onClick.AddListener(() => {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenuScene");
            });
            if (restartButton != null) restartButton.onClick.AddListener(() => {
                RestartMatch();
            });
        } else {
            if (playerPanel != null) playerPanel.SetActive(false);
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void Start() {
        cam = (Camera.main != null) ? Camera.main : fpCamera.GetComponent<Camera>();
        SaveState();
        if (cueController == null) cueController = FindObjectOfType<CueController>();
        if (whiteBall == null) {
            foreach (BallIdentity ball in gameModeManager.allBalls) {
                if (ball.type == BallIdentity.BallType.White) {
                    whiteBall = ball.transform;
                    break;
                }
            }
        }
        if (turnManager != null) {
            turnManager.OnTurnChanged += OnTurnChanged;
            OnTurnChanged();
        }
    }

    public void OnTurnChanged() {
        if (foulIndicator == null) return;
        int idx = turnManager.CurrentPlayerIndex;
        Player current = turnManager.GetCurrentPlayer();
        foulIndicator.SetPlayerFouls(idx, current.consecutiveFouls);
    }

    void Update() {
        if (Input.GetKeyDown(pauseKey) && !isGameOver && !isPlacingBall && winPanel != null && !winPanel.activeSelf) {
            TogglePauseMenu();
        }
        if (isGameOver) return;
        if (isPlacingBall) HandleBallPlacement();
        if (!isPlacingBall && allowCheckStopped && !isFinishingPlacement && cueController != null && !cueController.isAiming && !waitingForStop) {
            waitingForStop = true;
            checkStopCoroutine = StartCoroutine(CheckBallsStopped());
        }
    }

    System.Collections.IEnumerator CheckBallsStopped() {
        if (!allowCheckStopped) {
            waitingForStop = false;
            checkStopCoroutine = null;
            yield break;
        }
        float timer = 0f;
        while (true) {
            if (isPlacingBall) {
                waitingForStop = false;
                checkStopCoroutine = null;
                yield break;
            }
            timer += 0.1f;
            bool allStopped = true;
            foreach (BallIdentity ball in gameModeManager.allBalls) {
                if (ball == null || !ball.gameObject.activeSelf) continue;
                Rigidbody rb = ball.GetComponent<Rigidbody>();
                if (rb.velocity.magnitude > stopVelocityThreshold ||
                    rb.angularVelocity.magnitude > stopAngularThreshold) {
                    allStopped = false;
                }
            }

            if (allStopped) {
                yield return new WaitForSeconds(0.2f);
                allStopped = true;
                foreach (BallIdentity ball in gameModeManager.allBalls) {
                    if (ball == null || !ball.gameObject.activeSelf) continue;
                    Rigidbody rb = ball.GetComponent<Rigidbody>();
                    if (rb.velocity.magnitude > stopVelocityThreshold ||
                        rb.angularVelocity.magnitude > stopAngularThreshold) {
                        allStopped = false;
                    }
                }
                if (allStopped) {
                    StopAllBalls();
                    cueController.ResetAiming();
                    waitingForStop = false;
                    EndShot();
                    checkStopCoroutine = null;
                    yield break;
                }
            }

            if (timer >= maxShotTime) {
                if (forceStopBalls) StopAllBalls();
                cueController.ResetAiming();
                waitingForStop = false;
                checkStopCoroutine = null;
                yield break;
            }
            checkStopCoroutine = null;
            yield return new WaitForSeconds(0.1f);
        }
    }

    void StopAllBalls() {
        foreach (BallIdentity ball in gameModeManager.allBalls) {
            if (ball == null || !ball.gameObject.activeSelf) continue;
            ball.GetComponent<Rigidbody>().velocity = Vector3.zero;
            ball.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
            ball.GetComponent<Rigidbody>().Sleep();
        }
    }

    private void ReactivateWhiteBallNextFrame() {
        StartCoroutine(ReactivateWhiteBallCoroutine());
    }

    private System.Collections.IEnumerator ReactivateWhiteBallCoroutine() {
        Vector3 savedPos = whiteBall.position;
        
        Rigidbody whiteRb = whiteBall.GetComponent<Rigidbody>();
        whiteRb.isKinematic = true;
        
        Collider col = whiteBall.GetComponent<Collider>();
        col.enabled = false;
        
        yield return new WaitForSeconds(0.05f);
        
        // Restaurar posición
        whiteRb.position = savedPos;
        whiteRb.velocity = Vector3.zero;
        whiteRb.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        
        yield return null;
        
        col.enabled = true;
        whiteRb.isKinematic = false;
        whiteRb.Sleep();
    }

    public void RestartGame() {
        ResetTableState();
        currentScore = 0;
        history.Clear();
        if (!isPracticeMode && turnManager != null) turnManager.ResetTurns();
        if (rulesManager != null) rulesManager.ResetRulesState();
    }

    public void OnBallPocketed(BallIdentity identity, GameObject ballObject) {
        if (isPlacingBall) return;
        PlaySound(pocketSound, 1.0f, 0.2f);

        // Aplicar reglas si no es práctica
        bool respawnBall = false;
        if (rulesManager != null && !isPracticeMode) {
            respawnBall = rulesManager.OnBallPocketed(identity);
        }

        if (respawnBall) return;

        switch (identity.type) {
            case BallIdentity.BallType.White:
                ballObject.transform.position = whiteBallStartPosition;
                ballObject.GetComponent<Rigidbody>().velocity = Vector3.zero;
                ballObject.SetActive(true);
                break;
            case BallIdentity.BallType.Black:
                ballObject.SetActive(false);
                identity.state = BallIdentity.BallState.Pocketed;
                RefreshBallSelectionUI();
                break;
            case BallIdentity.BallType.Solid:
            case BallIdentity.BallType.Striped:
                ballObject.SetActive(false);
                identity.state = BallIdentity.BallState.Pocketed;
                currentScore++;
                RefreshBallSelectionUI();

                int remainingBalls = 0;
                foreach (BallIdentity ball in gameModeManager.allBalls) {
                    if (ball == null) continue;
                    if (ball.state == BallIdentity.BallState.Pocketed) continue;
                    remainingBalls++;
                }
                if (remainingBalls == 0) {
                    if (isPracticeMode) RespawnAllBalls();
                }
                break;
        }
        if (turnUI != null) turnUI.RefreshUI();
    }

    public void RespawnAllBalls() {
        if (rulesManager != null) rulesManager.ResetRulesState();
        if (turnManager != null) turnManager.ResetGroups();
        StopAllBalls();
        gameModeManager.SetupGameMode();

        if (whiteBall != null) {
            whiteBall.position = whiteBallStartPosition;
            Rigidbody rb = whiteBall.GetComponent<Rigidbody>();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }

        history.Clear();
        SaveState();
        currentScore = 0;
        RefreshBallSelectionUI();
        cueController.ResetAiming();
        if (fpCamera != null) fpCamera.SetGameplayMode();
        waitingForStop = false;
    }

    public void EndGame(string winnerName = "") {
        if (isPracticeMode) {
            RespawnAllBalls();
            return;
        }

        if (string.IsNullOrEmpty(winnerName) && turnManager != null) {
            winnerName = turnManager.GetCurrentPlayer().playerName;
        } else if (string.IsNullOrEmpty(winnerName)) {
            winnerName = "Jugador";
        }
        ShowVictory(winnerName);
    }

    public void ResetTableState() {
        StopAllBalls();
        if (whiteBall != null) {
            Rigidbody rb = whiteBall.GetComponent<Rigidbody>();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
            whiteBall.position = whiteBallStartPosition;
            whiteBall.rotation = Quaternion.identity;
        }
        if (cueController != null) cueController.ResetAiming();
        waitingForStop = false;
    }

    public void SaveState() {
        TableState state = new TableState();
        foreach (BallIdentity ball in gameModeManager.allBalls) {
            if (ball == null) continue;
            BallState bs = new BallState();
            bs.ball = ball;
            bs.position = ball.transform.position;
            bs.rotation = ball.transform.rotation;

            Rigidbody rb = ball.GetComponent<Rigidbody>();
            bs.velocity = rb.velocity;
            bs.angularVelocity = rb.angularVelocity;

            bs.active = ball.gameObject.activeSelf;
            state.balls.Add(bs);
        }
        BallState whiteState = new BallState();
        whiteState.ball = whiteBall.GetComponent<BallIdentity>();
        whiteState.position = whiteBall.position;
        whiteState.rotation = whiteBall.rotation;

        Rigidbody whiteRb = whiteBall.GetComponent<Rigidbody>();
        whiteState.velocity = whiteRb.velocity;
        whiteState.angularVelocity = whiteRb.angularVelocity;
        whiteState.active = true;
        state.balls.Add(whiteState);

        history.Add(state);
        if (history.Count > maxUndoStates) history.RemoveAt(0);
    }

    public void UndoLastShot() {
        if (history.Count == 0) return;
        TableState state = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        foreach (BallState bs in state.balls) {
            if (bs.ball == null) continue;
            bs.ball.gameObject.SetActive(bs.active);
            bs.ball.transform.position = bs.position;
            bs.ball.transform.rotation = bs.rotation;
            Rigidbody rb = bs.ball.GetComponent<Rigidbody>();
            rb.velocity = bs.velocity;
            rb.angularVelocity = bs.angularVelocity;
            rb.Sleep();
            bs.ball.state = bs.active ? BallIdentity.BallState.OnTable : BallIdentity.BallState.Pocketed;
        }
        cueController.ResetAiming();
        RefreshBallSelectionUI();
    }

    private void RefreshBallSelectionUI() {
        if (ballPlacementUI == null) ballPlacementUI = FindObjectOfType<BallPlacementUI>(true);
        if (ballPlacementUI != null && ballPlacementUI.gameObject.activeInHierarchy) ballPlacementUI.GenerateButtons();
    }

    public void StartBallPlacement(BallIdentity ball) {
        if (ball == null) return;
        if (rulesManager != null) rulesManager.ResetShotState();
        if (isPlacingBall || isFinishingPlacement) return;
        // Detener corrutinas de reactivación
        if (reactivateCoroutine != null) {
            StopCoroutine(reactivateCoroutine);
            reactivateCoroutine = null;
            EndShot();
        }
        if (checkStopCoroutine != null) {
            StopCoroutine(checkStopCoroutine);
            waitingForStop = false;
            checkStopCoroutine = null;
        }

        SaveState();
        selectedBall = ball;
        isPlacingBall = true;
        if (fpCamera != null) fpCamera.SetPlacementTarget(ball.transform);
        cueRoot.SetActive(false);

        // Parar físicas
        foreach (BallIdentity b in gameModeManager.allBalls) {
            if (b == null || !b.gameObject.activeSelf) continue;
            Rigidbody rb = b.GetComponent<Rigidbody>();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
        if (whiteBall != null) {
            Rigidbody whiteRb = whiteBall.GetComponent<Rigidbody>();
            whiteRb.velocity = Vector3.zero;
            whiteRb.angularVelocity = Vector3.zero;
            whiteRb.isKinematic = true;
            whiteRb.Sleep();
        }
    }

    void HandleBallPlacement() {
        if (selectedBall == null) return;

        cam = (Camera.main != null) ? Camera.main : fpCamera.GetComponent<Camera>();
        Plane tablePlane = new Plane(Vector3.up, Vector3.up * tableHeight);
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (tablePlane.Raycast(ray, out float distance)) {
            Vector3 point = ray.GetPoint(distance);
            point.x = Mathf.Clamp(point.x, tableMinX, tableMaxX);
            point.z = Mathf.Clamp(point.z, tableMinZ, tableMaxZ);
            point.y = tableHeight;
            selectedBall.transform.position = point;
            Physics.SyncTransforms();
        }
        if (EventSystem.current.IsPointerOverGameObject()) return;
        if (Input.GetMouseButtonDown(0)) {
            FinishBallPlacement();
            if (ballSelectionPanel != null) ballSelectionPanel.SetActive(false);
        }
    }

    void FinishBallPlacement() {
        isFinishingPlacement = true;
        allowCheckStopped = false;
        
        // Reactivar todas las bolas excepto la blanca
        foreach (BallIdentity b in gameModeManager.allBalls) {
            if (b == null || !b.gameObject.activeSelf) continue;
            if (b.transform == whiteBall) continue;
            Rigidbody rb = b.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }
        
        // Reactivar blanca y taco
        reactivateCoroutine = StartCoroutine(ReactivateWhiteBallAndEnableCue());
    }

    private System.Collections.IEnumerator ReactivateWhiteBallAndEnableCue() {
        Collider col = whiteBall.GetComponent<Collider>();
        col.enabled = false;
        yield return new WaitForSecondsRealtime(0.05f);
        
        // Sincronizar el rigidbody
        Rigidbody whiteRb = whiteBall.GetComponent<Rigidbody>();
        whiteRb.isKinematic = true;
        whiteRb.position = whiteBall.position;
        whiteRb.velocity = Vector3.zero;
        whiteRb.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        yield return null;
        
        col.enabled = true;
        whiteRb.isKinematic = false;
        whiteRb.Sleep();
        yield return null;
        
        // Reactivar el taco
        cueRoot.SetActive(true);
        cueController.ResetAiming();
        if (fpCamera != null) fpCamera.SetGameplayMode();

        allowCheckStopped = true;
        isPlacingBall = false;
        isFinishingPlacement = false;
        reactivateCoroutine = null;

        if (rulesManager != null && rulesManager.IsShotActive) {
            rulesManager.ResetShotState();
        }
    }

    public void GiveBallInHand() {
        BallIdentity whiteIdentity = whiteBall.GetComponent<BallIdentity>();
        if (whiteIdentity != null) StartBallPlacement(whiteIdentity);
    }

    public void StartShot() {
        allowCheckStopped = true;
        if (rulesManager != null) rulesManager.StartShot();
    }

    public void EndShot() {
        allowCheckStopped = false;
        if (rulesManager != null) rulesManager.EndShot();
    }

    public void PlaySound(AudioClip clip, float volume = 1.0f, float delay = 0.0f) {
        StartCoroutine(PlaySoundDelayed(clip, volume, delay));
    }

    private System.Collections.IEnumerator PlaySoundDelayed(AudioClip clip, float volume, float delay) {
        if (clip == null || audioSource == null) yield break;
        yield return new WaitForSeconds(delay);
        audioSource.PlayOneShot(clip, volume);
    }

    public void ShowVictory(string winnerName) {
        isGameOver = true;
        if (winPanel != null) {
            winText.text = $"{winnerName} Wins!";
            winPanel.SetActive(true);
        }
        Time.timeScale = 0f;
        if (cueController != null) cueController.enabled = false;
        if (checkStopCoroutine != null) StopCoroutine(checkStopCoroutine);
    }

    public void RestartMatch() {
        StopAllCoroutines();
        if (rulesManager != null) rulesManager.StopAllCoroutines();
        if (turnManager != null) turnManager.StopAllCoroutines();
        if (aimPrediction != null) aimPrediction.StopAllCoroutines();
        
        if (isPaused) TogglePauseMenu();
        isGameOver = false;
        Time.timeScale = 1f;
        if (winPanel != null) winPanel.SetActive(false);
        
        if (cueRoot != null) cueRoot.SetActive(true);
        if (cueController != null) {
            cueController.enabled = true;
            cueController.ResetAiming();
        }
        
        RespawnAllBalls();
        foreach (Player p in turnManager.players) p.ResetFouls();

        // Reset ball placement
        isPlacingBall = false;
        selectedBall = null;
        if (ballSelectionPanel != null) ballSelectionPanel.SetActive(false);
        
        whiteBall.position = whiteBallStartPosition;
        Rigidbody rb = whiteBall.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();
        
        // Reset coorutines
        if (rulesManager != null) rulesManager.ResetRulesState();
        if (turnManager != null) {
            turnManager.ResetTurns();
            turnManager.ResetGroups();
            if (turnUI != null) turnUI.RefreshUI();
        }
        cueController.ResetAiming();
        if (fpCamera != null) fpCamera.SetGameplayMode();
        
        waitingForStop = false;
    }

    private void TogglePauseMenu() {
        isPaused = !isPaused;
        pauseMenuPanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;
        if (cueController != null) cueController.enabled = !isPaused;
    }

    public void ResumeGame() {
        if (isPaused) TogglePauseMenu();
    }

    public void ExitToMainMenu() {
        Time.timeScale = 1f;
        isPaused = false;
        isGameOver = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenuScene");
    }

    public void RespawnBall(int ballNumber) {
        BallIdentity ball = gameModeManager.GetBallByNumber(ballNumber);
        if (ball == null) return;

        // Obtener posición inicial
        Vector3 startPos = gameModeManager.GetInitialBallPosition(ballNumber);
        if (startPos == Vector3.zero) {
            Debug.LogWarning($"No se encontró posición inicial para la bola {ballNumber}");
            return;
        }

        // Reactivar y recolocar la bola
        ball.gameObject.SetActive(true);
        ball.enabled = true;
        ball.transform.position = startPos;
        ball.state = BallIdentity.BallState.OnTable;

        Rigidbody rb = ball.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();
    }

    public void ShowFoulMessage(string foulType, string playerName, System.Action onComplete = null) {
        if (foulMessagePanel == null || foulMessageText == null) {
            onComplete?.Invoke();
            return;
        }
        if (foulMessagePanel.activeSelf) return;
        foulMessageText.text = $"Foul! {foulType}\nTurn for {playerName}\nBall in Hand";
        foulMessagePanel.SetActive(true);
        
        Time.timeScale = 0f;
        DisableGameplayControls();
        StartCoroutine(HideFoulMessageAfterDelay(onComplete));
    }

    private System.Collections.IEnumerator HideFoulMessageAfterDelay(System.Action onComplete) {
        yield return new WaitForSecondsRealtime(foulMessageDuration);
        if (foulMessagePanel != null) foulMessagePanel.SetActive(false);
        Time.timeScale = 1f;
        yield return null; // Esperar un frame para evitar conflictos con otras lógicas de juego
        EnableGameplayControls();
        onComplete?.Invoke();
    }

    private void DisableGameplayControls() {
        if (cueController != null) cueController.enabled = false;
        if (aimPrediction != null) aimPrediction.enabled = false;
        if (cueRoot != null) cueRoot.SetActive(false);
    }

    private void EnableGameplayControls() {
        if (cueController != null) cueController.enabled = true;
        if (aimPrediction != null) aimPrediction.enabled = true;
        if (cueRoot != null) cueRoot.SetActive(true);
    }
}