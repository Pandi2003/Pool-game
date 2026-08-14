using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    [Header("Cámaras")]
    public GameObject topCamera;
    public GameObject fpCamera;

    [Header("Controles")]
    public KeyCode switchKey = KeyCode.C;

    private bool usingTopCamera = true;

    void Start() {
        SetTopCamera();
    }

    void Update() {
        if (Input.GetKeyDown(switchKey)) {
            usingTopCamera = !usingTopCamera;

            if (usingTopCamera) {
                SetTopCamera();
            } else {
                SetFPCamera();
            }
        }
    }

    void SetTopCamera() {
        topCamera.SetActive(true);
        fpCamera.SetActive(false);
    }

    void SetFPCamera() {
        topCamera.SetActive(false);
        fpCamera.SetActive(true);
    }
}