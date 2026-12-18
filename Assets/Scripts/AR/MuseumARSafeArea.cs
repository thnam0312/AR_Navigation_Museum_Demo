// Keeps mobile interface panels inside the device's usable screen area

using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class MuseumARSafeArea : MonoBehaviour
{
    private Rect applied;
    private RectTransform panel;

    // Cache the panel and apply the current safe area
    private void OnEnable()
    {
        panel = (RectTransform)transform;
        applied = default;
        Apply();
    }

    // Check for safe area changes each frame
    private void Update()
    {
        Apply();
    }

    // Convert the screen safe area into panel anchors and apply changes
    private void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect screen = Screen.safeArea;
        Vector2 size = new Vector2(Screen.width, Screen.height);
        Rect normalized = new Rect(screen.position / size, screen.size / size);
        if (normalized == applied)
            return;

        applied = normalized;
        panel.anchorMin = normalized.min;
        panel.anchorMax = normalized.max;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }
}
