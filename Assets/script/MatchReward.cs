using UnityEngine;
using UnityEngine.SceneManagement;

// Saved coins, level and record. Used by the home screen and the game
public static class PlayerData
{
    public const int WinCoins = 100, LoseCoins = 25;

    public static int Coins => PlayerPrefs.GetInt("coins", 0);
    public static int Wins => PlayerPrefs.GetInt("wins", 0);
    public static int Losses => PlayerPrefs.GetInt("losses", 0);
    public static int Xp => PlayerPrefs.GetInt("xp", 0);
    public static int Level => 1 + Xp / 500;
    public static string Rank => Wins >= 15 ? "Gold" : Wins >= 5 ? "Silver" : "Bronze";
    public static bool SoundOn => PlayerPrefs.GetInt("sfx", 1) == 1;

    public static int LastReward { get; private set; }

    public static void RecordMatch(bool won)
    {
        LastReward = won ? WinCoins : LoseCoins;
        PlayerPrefs.SetInt("coins", Coins + LastReward);
        PlayerPrefs.SetInt("xp", Xp + (won ? 100 : 40));
        if (won) PlayerPrefs.SetInt("wins", Wins + 1);
        else PlayerPrefs.SetInt("losses", Losses + 1);
        PlayerPrefs.Save();
    }
}

// Adds itself to the game scene. Nothing to set up
public class MatchReward : MonoBehaviour
{
    private Health player, enemy;
    private BowmasterArrowSpawner spawner;
    private bool paid;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<BowmasterArrowSpawner>() != null)
            new GameObject("MatchReward").AddComponent<MatchReward>();
    }

    private void Start()
    {
        player = Find("Player");
        enemy = Find("Enemy");
        spawner = FindAnyObjectByType<BowmasterArrowSpawner>();
        if (spawner != null) spawner.Shot += Vibrate;

        if (player == null || enemy == null)
            Debug.LogWarning("MatchReward: tag your characters Player and Enemy " +
                             "and give both Health, or no coins are paid.");
    }

    private void OnDestroy()
    {
        if (spawner != null) spawner.Shot -= Vibrate;
    }

    private static Health Find(string tag)
    {
        GameObject found = GameObject.FindWithTag(tag);
        return found != null ? found.GetComponentInChildren<Health>() : null;
    }

    // Each match pays exactly once
    private void Update()
    {
        if (paid || player == null || enemy == null) return;
        if (!player.IsDead && !enemy.IsDead) return;

        paid = true;
        PlayerData.RecordMatch(!player.IsDead);
    }

    private static void Vibrate(ArrowPhysics arrow)
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        if (PlayerPrefs.GetInt("haptic", 1) == 1) Handheld.Vibrate();
#endif
    }
}
