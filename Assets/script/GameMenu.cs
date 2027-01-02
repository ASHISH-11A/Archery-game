using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Buttons (leave empty if not used)")]
    [SerializeField] private Button menuButton;     // empty = finds "MButton"
    [SerializeField] private Button playButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button[] retryButtons = new Button[0];
    [SerializeField] private Button[] homeButtons = new Button[0];
    [SerializeField] private Button[] settingsButtons = new Button[0];
    [SerializeField] private Button closeSettingsButton;
    [SerializeField] private Button[] quitButtons = new Button[0];

    [Header("Settings")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private BowmasterAnimationController playerAim;

    [Header("Game Over")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private Health enemyHealth;
    [SerializeField] private float gameOverDelay = 2f;
    [SerializeField] private TMPro.TMP_Text resultText;   // empty = panel's "Title"

    private static bool skipMainMenu;    // stays true after Retry
    private static bool paused;

    // TurnManager waits for this
    public static bool Started { get; private set; } = true;

    // Clears old values each time you press Play in the Editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        skipMainMenu = false;
        paused = false;
        Started = true;
    }
    private float overTimer;

    private void Awake()
    {
        FindOwnPlayButton();
        ConnectMenuButton();
        Add(playButton, Play);
        Add(pauseButton, Pause);
        Add(resumeButton, Resume);
        Add(closeSettingsButton, CloseSettings);
        foreach (Button b in retryButtons) Add(b, Retry);
        foreach (Button b in homeButtons) Add(b, Home);
        foreach (Button b in settingsButtons) Add(b, OpenSettings);
        foreach (Button b in quitButtons) Add(b, Quit);

        float sensitivity = PlayerPrefs.GetFloat("sensitivity", 0.15f);
        float volume = PlayerPrefs.GetFloat("volume", 1f);
        SetupSlider(sensitivitySlider, 0.05f, 0.5f, sensitivity, SetSensitivity);
        SetupSlider(volumeSlider, 0f, 1f, volume, SetVolume);
        SetSensitivity(sensitivity);
        SetVolume(volume);

        Show(settingsPanel, false);
        Show(pausePanel, false);
        Show(gameOverPanel, false);

        if (mainMenuPanel == null)
        {
            Transform panel = transform.Find("MainMenuPanel");
            if (panel != null) mainMenuPanel = panel.gameObject;
            else BuildPlayScreen();
        }

        // A separate HomeScreen scene replaces the home panel in this scene
        bool showMenu = mainMenuPanel != null && !skipMainMenu && !HasHomeScene;
        Started = !showMenu;
        Show(mainMenuPanel, showMenu);
        Show(pauseButton, !showMenu);
        SetPaused(showMenu);
    }

    // Makes the M button open the menu, even if fields were left empty
    private void ConnectMenuButton()
    {
        if (menuButton == null)
        {
            GameObject found = GameObject.Find("MButton");
            if (found != null) menuButton = found.GetComponent<Button>();
        }

        if (pausePanel == null)
        {
            Transform panel = transform.Find("PausePanel");
            if (panel != null) pausePanel = panel.gameObject;
        }

        if (menuButton == null)
            Debug.LogWarning("GameMenu: drag your M button into Menu Button.", this);
        if (pausePanel == null)
            Debug.LogWarning("GameMenu: drag your menu panel into Pause Panel.", this);
        if (FindAnyObjectByType<EventSystem>() == null)
            Debug.LogWarning("GameMenu: add UI > Event System, or buttons cannot be tapped.", this);

        Add(menuButton, Pause);
    }

    private void Update()
    {
        // Android back button (Escape on a keyboard)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
            else if (pausePanel != null && pausePanel.activeSelf) Resume();
            else if (!paused) Pause();
        }

        bool over = (playerHealth != null && playerHealth.IsDead) ||
                    (enemyHealth != null && enemyHealth.IsDead);
        if (over && gameOverPanel != null && !gameOverPanel.activeSelf)
        {
            overTimer += Time.deltaTime;
            if (overTimer >= gameOverDelay)
            {
                ShowResult();
                Show(gameOverPanel, true);
                Show(pauseButton, false);
                SetPaused(true);
            }
        }
    }

    // Uses the PLAY button already on your menu canvas
    private void FindOwnPlayButton()
    {
        if (playButton == null)
        {
            foreach (Button button in FindObjectsByType<Button>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                bool byName = button.name.ToLower().Replace("player", "").Contains("play");
                bool byText = label != null && label.text.Trim().ToUpper() == "PLAY";

                if (byName || byText) { playButton = button; break; }
            }
        }

        if (playButton != null && mainMenuPanel == null)
        {
            // The home screen is the object directly under the canvas
            Transform panel = playButton.transform;
            while (panel.parent != null && panel.parent.GetComponent<Canvas>() == null)
                panel = panel.parent;
            mainMenuPanel = panel.gameObject;
        }
    }

    // A simple home screen, used when none has been assigned
    private void BuildPlayScreen()
    {
        var canvasObject = new GameObject("PlayScreen", typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);

        var shade = new GameObject("Shade", typeof(Image));
        shade.transform.SetParent(canvasObject.transform, false);
        var shadeRect = (RectTransform)shade.transform;
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
        shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        var button = new GameObject("PlayButton", typeof(Image), typeof(Button));
        button.transform.SetParent(shade.transform, false);
        ((RectTransform)button.transform).sizeDelta = new Vector2(500, 160);
        button.GetComponent<Image>().color = new Color(0.1f, 0.55f, 0.2f);

        var text = new GameObject("Text", typeof(TMPro.TextMeshProUGUI));
        text.transform.SetParent(button.transform, false);
        var label = text.GetComponent<TMPro.TextMeshProUGUI>();
        label.text = "PLAY";
        label.fontSize = 72;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.raycastTarget = false;
        ((RectTransform)text.transform).sizeDelta = new Vector2(500, 160);

        mainMenuPanel = canvasObject;
        button.GetComponent<Button>().onClick.AddListener(Play);

        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    private void ShowResult()
    {
        if (resultText == null)
        {
            foreach (var label in gameOverPanel.GetComponentsInChildren<TMPro.TMP_Text>(true))
                if (label.name == "Title") resultText = label;
        }
        if (resultText == null) return;

        bool lost = playerHealth != null && playerHealth.IsDead;
        resultText.text = lost ? "YOU LOSE" : "YOU WIN!";
        resultText.color = lost ? Color.red : Color.green;
    }

    // Used by the bow scripts: true if this touch must not draw the bow
    public static bool BlocksInput()
    {
        if (paused) return true;
        if (EventSystem.current == null || Pointer.current == null) return false;

        var data = new PointerEventData(EventSystem.current)
        { position = Pointer.current.position.ReadValue() };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);

        foreach (RaycastResult hit in hits)
        {
            Selectable control = hit.gameObject.GetComponentInParent<Selectable>();
            if (control != null && control.interactable) return true;
        }
        return false;
    }

    public void Play()
    {
        Show(mainMenuPanel, false);
        Show(pauseButton, true);
        SetPaused(false);
        Started = true;
    }

    public void Pause()
    {
        if (pausePanel == null)
        {
            Debug.LogWarning("GameMenu: no Pause Panel. Run Tools > Build Battle UI.", this);
            return;   // don't freeze the game with no way to continue
        }

        Show(pausePanel, true);
        Show(pauseButton, false);
        SetPaused(true);
    }

    public void Resume()
    {
        Show(pausePanel, false);
        Show(pauseButton, true);
        SetPaused(false);
    }

    public void Retry() => Reload(true);

    private static bool HasHomeScene => Application.CanStreamedLevelBeLoaded("HomeScreen");

    public void Home()
    {
        BattleUI.ResetScores();

        if (HasHomeScene)
        {
            SetPaused(false);
            SceneManager.LoadScene("HomeScreen");
        }
        else Reload(false);
    }

    // P button: freeze or continue without opening a menu
    public void TogglePause()
    {
        if (IsOpen(mainMenuPanel) || IsOpen(pausePanel) || IsOpen(gameOverPanel)) return;
        SetPaused(!paused);
    }

    private static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;
    public void OpenSettings() => Show(settingsPanel, true);

    public void CloseSettings()
    {
        Show(settingsPanel, false);
        PlayerPrefs.Save();
    }

    public void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("sensitivity", value);
        if (playerAim != null) playerAim.Sensitivity = value;
    }

    public void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("volume", value);
        AudioListener.volume = value;
    }

    private void Reload(bool skipMenu)
    {
        skipMainMenu = skipMenu;
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        paused = false;
        Time.timeScale = 1f;
    }

    private static void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = value ? 0f : 1f;
    }

    private static void Add(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void SetupSlider(Slider slider, float min, float max, float value,
                                    UnityEngine.Events.UnityAction<float> action)
    {
        if (slider == null) return;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(action);
    }

    private static void Show(GameObject panel, bool visible)
    {
        if (panel != null) panel.SetActive(visible);
    }

    private static void Show(Button button, bool visible)
    {
        if (button != null) button.gameObject.SetActive(visible);
    }
}