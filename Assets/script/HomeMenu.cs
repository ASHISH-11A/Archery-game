// Place in Assets/Scripts/ (NOT inside an Editor folder)
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HomeMenu : MonoBehaviour
{
    public string gameSceneName = "Game";
    public GameObject settingsPanel, profilePanel, noticePanel;
    public Toggle sfxToggle, musicToggle, hapticToggle;
    public Text nameLabel, goldLabel, statsLabel, rankLabel;
    public InputField nameInput;
    public RectTransform playButton, safeArea;
    public AudioClip musicClip, clickClip;   // optional: drop in your own audio

    AudioSource sfx, music;
    bool sfxOn, hapticOn;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 1f);
        sfx = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        if (!clickClip) clickClip = Tone("click", .07f, t => Mathf.Sin(t * 2 * Mathf.PI * 660) * (1 - t / .07f) * .4f);
        // placeholder ambient chord; whole cycles in 4s so it loops cleanly
        if (!musicClip) musicClip = Tone("ambient", 4f, t =>
            (Mathf.Sin(t * 2 * Mathf.PI * 220) + Mathf.Sin(t * 2 * Mathf.PI * 277) + Mathf.Sin(t * 2 * Mathf.PI * 330))
            * .03f * (.75f + .25f * Mathf.Sin(t * Mathf.PI / 2)));
        music.clip = musicClip;
        music.loop = true;

        sfxOn = PlayerPrefs.GetInt("sfx", 1) == 1;
        hapticOn = PlayerPrefs.GetInt("haptic", 1) == 1;
        bool musicOn = PlayerPrefs.GetInt("music", 1) == 1;
        sfxToggle.SetIsOnWithoutNotify(sfxOn);
        hapticToggle.SetIsOnWithoutNotify(hapticOn);
        musicToggle.SetIsOnWithoutNotify(musicOn);
        if (musicOn) music.Play();

        string playerName = PlayerPrefs.GetString("name", "Hawkeye");
        nameLabel.text = playerName;
        nameInput.SetTextWithoutNotify(playerName);
        goldLabel.text = PlayerData.Coins.ToString("N0");
        if (rankLabel) rankLabel.text = "Lv. " + PlayerData.Level + " • " + PlayerData.Rank;
        ApplySafeArea();
    }

    void Update()
    {
        if (playButton)
            playButton.localScale = Vector3.one * (1f + .015f * Mathf.Sin(Time.unscaledTime * 3f));
    }

    public void Play()
    {
        Feedback();
        Time.timeScale = 1f;

        if (gameSceneName != gameObject.scene.name &&
            Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.Log("PLAY: loading " + gameSceneName);
            SceneManager.LoadScene(gameSceneName);
            return;
        }

        // Saved name is wrong: open the first other scene in the build list
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(
                SceneUtility.GetScenePathByBuildIndex(i));

            if (sceneName == gameObject.scene.name ||
                sceneName == "Home" || sceneName == "HomeScreen") continue;

            Debug.Log("PLAY: '" + gameSceneName + "' not found, loading " + sceneName);
            SceneManager.LoadScene(i);
            return;
        }

        Debug.LogError("PLAY: no game scene in the list. Open File > Build Profiles " +
                       "and add your game scene to the Scene List.");
        Show(noticePanel);
    }

    public void OpenSettings() { Feedback(); Show(settingsPanel); }

    public void OpenProfile()
    {
        Feedback();
        statsLabel.text = "Level " + PlayerData.Level + "  •  " + PlayerData.Rank +
            "\nCoins: " + PlayerData.Coins.ToString("N0") +
            "\nWins: " + PlayerData.Wins + "   Losses: " + PlayerData.Losses;
        Show(profilePanel);
    }

    public void CloseAll() { Feedback(); Show(null); }

    public void Rename(string value)
    {
        value = value.Trim();
        if (value.Length == 0) value = nameLabel.text;
        nameLabel.text = value;
        nameInput.SetTextWithoutNotify(value);
        Save("name", value);
    }

    public void SetSfx(bool on) { sfxOn = on; Save("sfx", on); Feedback(); }

    public void SetHaptic(bool on) { hapticOn = on; Save("haptic", on); Feedback(); }

    public void SetMusic(bool on)
    {
        Save("music", on);
        if (on) music.Play(); else music.Stop();
        Feedback();
    }

    void Show(GameObject panel)
    {
        foreach (var p in new[] { settingsPanel, profilePanel, noticePanel }) p.SetActive(p == panel);
    }

    void Feedback()
    {
        if (sfxOn) sfx.PlayOneShot(clickClip);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        if (hapticOn) Handheld.Vibrate();
#endif
    }

    static void Save(string key, bool value) { PlayerPrefs.SetInt(key, value ? 1 : 0); PlayerPrefs.Save(); }
    static void Save(string key, string value) { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); }

    void ApplySafeArea()
    {
        Rect area = Screen.safeArea;
        safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
    }

    static AudioClip Tone(string clipName, float seconds, System.Func<float, float> wave)
    {
        const int rate = 22050;
        var data = new float[(int)(rate * seconds)];
        for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
        var clip = AudioClip.Create(clipName, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}