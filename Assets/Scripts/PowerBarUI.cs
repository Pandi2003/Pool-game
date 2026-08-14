using UnityEngine;
using UnityEngine.UI;

public class PowerBarUI : MonoBehaviour
{
    [Header("Segmentos")]
    public Image[] segments;

    [Header("Configuración")]
    [Range(0f, 1f)]
    public float inactiveAlpha = 0.15f;
    public bool visible = false;

    private Color[] originalColors;

    void Awake() {
        originalColors = new Color[segments.Length];
        for (int i = 0; i < segments.Length; i++) {
            originalColors[i] = new Color(
                segments[i].color.r,
                segments[i].color.g,
                segments[i].color.b,
                1f
            );
        }
        SetAllInactive();
    }

    public void UpdatePower(float normalizedPower) {
        visible = true;
        int activeSegments = Mathf.Clamp(Mathf.CeilToInt(normalizedPower * segments.Length), 0, segments.Length);
        for (int i = 0; i < segments.Length; i++) {
            int indexFromTop = (segments.Length - 1) - i;
            Color c = originalColors[i];
            if (indexFromTop < activeSegments) {
                c.a = 1f;
                segments[i].color = c;
            } else {
                c.a = inactiveAlpha;
                segments[i].color = c;
            }
        }
    }

    void OnEnable() {
        SetAllInactive();
    }

    public void HideBar() {
        visible = false;
        SetAllInactive();
    }

    void SetAllInactive() {
        for (int i = 0; i < segments.Length; i++) {
            Color c = originalColors[i];
            c.a = inactiveAlpha;
            segments[i].color = c;
            segments[i].transform.localScale = Vector3.one;
        }
    }
}