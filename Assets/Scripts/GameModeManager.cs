using System.Collections.Generic;
using UnityEngine;

public class GameModeManager : MonoBehaviour
{
    public GameManager gameManager;

    [Header("Modo de juego")]
    public GameMode gameMode = GameMode.FifteenBall;

    [Header("Rack")]
    public Transform rackOrigin;
    public Vector3 ballRotation = new Vector3(0, 0, 0);

    [Header("Bolas")]
    public BallIdentity[] allBalls;
    private Dictionary<int, Vector3> initialPositions = new Dictionary<int, Vector3>();

    [Header("Configuración")]
    public float spacing = 0.058f;
    public float rackBackOffset = 0.2f;

    void Start() {
        SetupGameMode();
    }

    public void ChangeMode(GameMode newMode) {
        if (gameManager != null) {
            gameManager.RestartGame();
        }
        gameMode = newMode;
        SetupGameMode();
    }

    public void SetupGameMode() {
        List<int> numbersNeeded = GetNumbersForMode();

        foreach (BallIdentity ball in allBalls) {
            bool active = numbersNeeded.Contains(ball.number);
            ball.gameObject.SetActive(active);
            if (active) {
                Rigidbody rb = ball.GetComponent<Rigidbody>();
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
            }
        }
        ArrangeBalls(numbersNeeded);
    }

    void ArrangeBalls(List<int> numbers) {
        List<int> ordered = GenerateRackOrder(numbers);
        List<Vector3> positions = GenerateRackPositions(ordered.Count);
        initialPositions.Clear();

        for (int i = 0; i < ordered.Count; i++) {
            BallIdentity ball = GetBallByNumber(ordered[i]);
            if (ball == null) continue;

            Rigidbody rb = ball.GetComponent<Rigidbody>();

            // Desactivar física temporalmente
            rb.isKinematic = true;

            ball.transform.position = positions[i];
            ball.transform.rotation = Quaternion.Euler(ballRotation);
            initialPositions[ball.number] = positions[i];

            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Reactivar física
            rb.isKinematic = false;
            rb.Sleep();
        }
    }

    public BallIdentity GetBallByNumber(int number) {
        foreach (BallIdentity ball in allBalls) {
            if (ball.number == number) {
                return ball;
            }
        }
        return null;
    }

    List<int> GetNumbersForMode() {
        switch (gameMode) {
            case GameMode.NineBall:
                return new List<int>() { 1,2,3,4,5,6,7,8,9 };
            case GameMode.SixBall:
                return new List<int>() { 1,2,3,4,5,6 };
            case GameMode.ThreeBall:
                return new List<int>() { 1,2,3 };
            default: // FifteenBall
                List<int> balls = new List<int>();
                for (int i = 1; i <= 15; i++) {
                    balls.Add(i);
                }
                return balls;
        }
    }

    List<Vector3> GenerateRackPositions(int count) {
        if (gameMode == GameMode.NineBall) {
            return GenerateDiamondPositions();
        }
        return GenerateTrianglePositions(count);
    }

    List<Vector3> GenerateDiamondPositions() {
        List<Vector3> positions = new List<Vector3>();
        Vector3 start = rackOrigin.position - rackOrigin.forward * rackBackOffset;

        float y = 0.08f;
        Vector3 f = rackOrigin.forward;
        Vector3 r = rackOrigin.right;

        // Fila 1
        positions.Add(start);

        // Fila 2
        positions.Add(start + f * spacing * 0.866f - r * spacing * 0.5f);
        positions.Add(start + f * spacing * 0.866f + r * spacing * 0.5f);

        // Fila 3
        positions.Add(start + f * spacing * 2f * 0.866f - r * spacing);
        positions.Add(start + f * spacing * 2f * 0.866f);
        positions.Add(start + f * spacing * 2f * 0.866f + r * spacing);

        // Fila 4
        positions.Add(start + f * spacing * 3f * 0.866f - r * spacing * 0.5f);
        positions.Add(start + f * spacing * 3f * 0.866f + r * spacing * 0.5f);

        // Fila 5
        positions.Add(start + f * spacing * 4f * 0.866f);

        for (int i = 0; i < positions.Count; i++) {
            Vector3 p = positions[i];
            p.y = y;
            positions[i] = p;
        }
        return positions;
    }

    List<Vector3> GenerateTrianglePositions(int count) {
        List<Vector3> positions = new List<Vector3>();
        Vector3 start = rackOrigin.position - rackOrigin.forward * rackBackOffset;
        float ballY = 0.08f;

        int index = 0;
        for (int row = 0; index < count; row++) {
            for (int col = 0; col <= row && index < count; col++) {
                Vector3 pos = start + rackOrigin.forward * row * spacing * 0.866f + rackOrigin.right * (col - row * 0.5f) * spacing;
                pos.y = ballY;
                positions.Add(pos);
                index++;
            }
        }
        return positions;
    }

    List<int> GenerateRackOrder(List<int> numbers) {
        // Orden para 9-ball: bola1 delante, bola9 centro, resto aleatorio
        if (gameMode == GameMode.NineBall) {
            List<int> order = new List<int>(new int[9]);
            order[0] = 1;
            order[4] = 9;

            List<int> others = new List<int>(numbers);
            others.Remove(1);
            others.Remove(9);
            Shuffle(others);

            int idx = 0;
            for (int i = 0; i < 9; i++) {
                if (i == 0 || i == 4) continue;
                order[i] = others[idx++];
            }
            return order;
        }

        // Para 8-ball (15 bolas): negra en el centro, una lisa y una rayada en las esquinas, resto aleatorio
        if (gameMode == GameMode.FifteenBall) {
            List<int> result = new List<int>(new int[15]);
            for (int i = 0; i < 15; i++) result[i] = -1;

            List<int> solids = numbers.FindAll(n => n >= 1 && n <= 7);
            List<int> stripes = numbers.FindAll(n => n >= 9 && n <= 15);

            Shuffle(solids);
            Shuffle(stripes);

            result[4] = 8;

            // Esquinas
            result[10] = solids[0];
            result[14] = stripes[0];
            solids.RemoveAt(0);
            stripes.RemoveAt(0);

            List<int> remaining = new List<int>();
            remaining.AddRange(solids);
            remaining.AddRange(stripes);
            Shuffle(remaining);

            int remainingIndex = 0;
            for (int i = 0; i < 15; i++) {
                if (result[i] != -1) continue;
                result[i] = remaining[remainingIndex++];
            }
            return result;
        }

        // Orden aleatorio simple para el resto
        List<int> randomOrder = new List<int>(numbers);
        Shuffle(randomOrder);
        return randomOrder;
    }

    void Shuffle<T>(List<T> list) {
        for (int i = 0; i < list.Count; i++) {
            int rnd = Random.Range(i, list.Count);
            T temp = list[i];
            list[i] = list[rnd];
            list[rnd] = temp;
        }
    }

    public Vector3 GetInitialBallPosition(int ballNumber) {
        return initialPositions.ContainsKey(ballNumber) ? initialPositions[ballNumber] : Vector3.zero;
    }
}