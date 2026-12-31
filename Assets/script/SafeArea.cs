using UnityEngine;

// Keeps UI clear of notches. Add to a full-screen panel inside the Canvas
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;

    private void Update()
    {
        Rect area = Screen.safeArea;
        if (area == applied) return;
        applied = area;

        RectTransform rect = (RectTransform)transform;
        Vector2 size = new Vector2(Screen.width, Screen.height);

        rect.anchorMin = area.position / size;
        rect.anchorMax = (area.position + area.size) / size;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
