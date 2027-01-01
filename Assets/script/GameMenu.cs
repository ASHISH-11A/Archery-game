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
    [SerializeField] private Button[] retryButtons;
    [SerializeField] private Button[] homeButtons;
    [SerializeField] private Button[] settingsButtons;
    [SerializeField] private Button closeSettingsButton;
    [SerializeField] private Button[] quitButtons;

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
            else Debug.LogWarning("GameMenu: drag your home screen into Main Menu Panel.", this);
        }

        bool showMenu = mainMenuPanel != null && !skipMainMenu;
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

    public void Home()
    {
        BattleUI.ResetScores();
        Reload(false);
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