using UnityEngine;

public class BallAutoDamp : MonoBehaviour
{
    Rigidbody rb;

    public float dampThreshold = 1.2f;
    public float dampFactor = 0.985f;

    void Start() {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate() {
        if (rb.isKinematic) return;
        if (rb.velocity.magnitude < dampThreshold) {
            rb.velocity *= dampFactor;
            rb.angularVelocity *= dampFactor;
        }
    }
}