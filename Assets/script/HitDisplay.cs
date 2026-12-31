using UnityEngine;

// Creates itself the first time it is used
public class HitDisplay : MonoBehaviour
{
    private static HitDisplay instance;
    private string message;
    private Color color;
    private float hideTime, size, height;
    private GUIStyle style;

    public static void Show(string text, Color textColor, float duration,
                            float textSize, float textHeight)
    {
        if (instance == null)
            instance = new GameObject("HitDisplay").AddComponent<HitDisplay>();

        instance.message = text;
        instance.color = textColor;
        instance.hideTime = Time.time + duration;
        instance.size = textSize;
        instance.height = textHeight;
    }

    private void OnGUI()
    {
        if (Time.time > hideTime) return;

        if (style == null)
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };

        style.fontSize = Mathf.RoundToInt(Mathf.Min(Screen.height, Screen.width * 1.6f) * size);
        style.normal.textColor = color;
        GUI.Label(new Rect(0, Screen.height * height, Screen.width, style.fontSize * 2),
                  message, style);
    }
}