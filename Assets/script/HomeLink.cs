using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Adds itself to the game scene when a "Home" scene exists. Nothing to set up
public class HomeLink : MonoBehaviour
{
    private const string HomeScene = "Home";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == HomeScene ||
            FindAnyObjectByType<BowmasterArrowSpawner>() == null) return;

        if (!Application.CanStreamedLevelBeLoaded(HomeScene))
        {
            Debug.LogError("HomeLink: add the Home scene to File > Build Profiles > Scene List.");
            return;
        }
        new GameObject("HomeLink").AddComponent<HomeLink>();
    }

    private void Start()
    {
        Button[] buttons = FindObjectsByType<Button>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            if (Is(button, "home"))
            {
                // Replaces whatever the button did before
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(GoHome);
            }
            else if (Is(button, "play"))
            {
                HidePlayScreen(button);
            }
        }
    }

    // Matches the button's name or its text
    private static bool Is(Button button, string word)
    {
        string objectName = button.name.ToLower().Replace("player", "");
        var label = button.GetComponentInChildren<TMP_Text>(true);
        var oldLabel = button.GetComponentInChildren<Text>(true);

        return objectName.Contains(word) ||
               (label != null && label.text.Trim().ToLower() == word) ||
               (oldLabel != null && oldLabel.text.Trim().ToLower() == word);
    }

    private static void HidePlayScreen(Button play)
    {
        // The screen is the object directly under the canvas
        Transform panel = play.transform;
        while (panel.parent != null && panel.parent.GetComponent<Canvas>() == null)
            panel = panel.parent;

        // Never hide the pause menu, even if it has a button called Play
        foreach (Button other in panel.GetComponentsInChildren<Button>(true))
            if (Is(other, "resume") || Is(other, "home") || Is(other, "retry")) return;

        panel.gameObject.SetActive(false);

        // Unfreeze the game if that screen had paused it
        GameMenu menu = FindAnyObjectByType<GameMenu>();
        if (menu == null) Time.timeScale = 1f;
        else if (!GameMenu.Started) menu.Play();
    }

    private static void GoHome()
    {
        Time.timeScale = 1f;
        BattleUI.ResetScores();
        SceneManager.LoadScene(HomeScene);
    }
}
