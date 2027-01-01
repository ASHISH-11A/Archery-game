using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Add to any empty object. The ruler is created automatically
[DefaultExecutionOrder(110)]
public class AngleScale : MonoBehaviour
{
    [SerializeField] private BowmasterArrowSpawner spawner;   // empty = found

    [Header("Range (match your aim Min and Max Angle)")]
    [SerializeField] private float minAngle = -35f;
    [SerializeField] private float maxAngle = 45f;
    [SerializeField] private bool invert = false;
    [SerializeField] private bool alwaysShow = false;         // off = only while drawing

    [Header("Look")]
    [SerializeField] private float height = 800f;
    [SerializeField] private float verticalPosition = 0f;     // from screen centre
    [SerializeField] private int tickCount = 35;
    [SerializeField] private Color tickColor = Color.white;
    [SerializeField] private Color markerColor = new Color(1f, 0.85f, 0.1f);

    private GameObject root;
    private RectTransform marker;
    private TMP_Text label;

    private void Start()
    {
        if (spawner == null) spawner = FindAnyObjectByType<BowmasterArrowSpawner>();

        var canvasObject = new GameObject("AngleCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;                              // below the menus
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);

        // Dark strip on the left edge
        RectTransform strip = Box(canvasObject.transform, new Vector2(0f, 0.5f),
            new Vector2(0f, verticalPosition), new Vector2(72f, height),
            new Color(0f, 0f, 0f, 0.25f));
        root = canvasObject;

        for (int i = 0; i <= tickCount; i++)
        {
            bool longTick = i % 5 == 0;
            Box(strip, Vector2.zero, new Vector2(0f, height * i / tickCount),
                new Vector2(longTick ? 72f : 30f, longTick ? 7f : 5f), tickColor);
        }

        // Yellow tag with a point on its left side
        marker = Box(strip, Vector2.zero, Vector2.zero, new Vector2(105f, 50f), markerColor);
        marker.anchoredPosition = new Vector2(68f, 0f);

        RectTransform point = Box(marker, new Vector2(0f, 0.5f), Vector2.zero,
                                  new Vector2(35f, 35f), markerColor);
        point.pivot = new Vector2(0.5f, 0.5f);
        point.anchoredPosition = Vector2.zero;
        point.localRotation = Quaternion.Euler(0f, 0f, 45f);

        var textObject = new GameObject("Angle", typeof(RectTransform), typeof(TextMeshProUGUI));
        var textRect = (RectTransform)textObject.transform;
        textRect.SetParent(marker, false);
        textRect.sizeDelta = new Vector2(105f, 50f);
        label = textObject.GetComponent<TextMeshProUGUI>();
        label.fontSize = 36f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.black;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private void LateUpdate()
    {
        bool visible = spawner != null && (alwaysShow || spawner.CurrentArrow != null);
        root.SetActive(visible);
        if (!visible) return;

        float angle = invert ? -spawner.AimAngle : spawner.AimAngle;
        float t = Mathf.InverseLerp(minAngle, maxAngle, angle);

        marker.anchoredPosition = new Vector2(68f, t * height);
        label.text = $"{Mathf.RoundToInt(angle)}°";
    }

    private static RectTransform Box(Transform parent, Vector2 anchor, Vector2 position,
                                     Vector2 size, Color color)
    {
        var go = new GameObject("Part", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }
}
