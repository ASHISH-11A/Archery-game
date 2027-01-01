using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Updates the battle HUD. The fields are filled by Tools > Build Battle UI
public class BattleUI : MonoBehaviour
{
    public RectTransform blueSmallBar, redSmallBar, blueBigBar, redBigBar;
    public TMP_Text blueHealthText, redHealthText;
    public TMP_Text roundText, timeText, blueScoreText, redScoreText, comboText;
    public Button menuButton, pauseButton;

    private static int blueScore, redScore;   // kept between rounds
    private Health player, enemy;
    private BowmasterArrowSpawner spawner;
    private float time, healthAtShot;
    private int combo;
    private bool waitingForResult, roundScored;
    private ArrowPhysics shotArrow;

    public static void ResetScores() => blueScore = redScore = 0;

    private void Start()
    {
        player = FindHealth("Player");
        enemy = FindHealth("Enemy");

        spawner = FindAnyObjectByType<BowmasterArrowSpawner>();
        if (spawner != null) spawner.Shot += OnShot;

        GameMenu menu = FindAnyObjectByType<GameMenu>();
        if (menu == null)
            Debug.LogWarning("BattleUI: no GameMenu in the scene, so M cannot open a menu. " +
                             "Run Tools > Build Battle UI.", this);
        else if (pauseButton != null)
            pauseButton.onClick.AddListener(menu.TogglePause);

        if (timeText == null || roundText == null || blueScoreText == null ||
            redScoreText == null || comboText == null)
            Debug.LogWarning("BattleUI: some text fields are empty. " +
                             "Run Tools > Build Battle UI again.", this);

        SetText(comboText, "");
        ShowRound(blueScore + redScore + 1);
    }

    private void OnDestroy()
    {
        if (spawner != null) spawner.Shot -= OnShot;
    }

    private static Health FindHealth(string tag)
    {
        GameObject found = GameObject.FindWithTag(tag);
        return found != null ? found.GetComponentInChildren<Health>() : null;
    }

    // Remember the enemy's health when the player shoots
    private void OnShot(ArrowPhysics arrow)
    {
        if (enemy == null) return;

        shotArrow = arrow;
        healthAtShot = enemy.CurrentHealth;
        waitingForResult = true;
    }

    // Runs once the arrow has stuck somewhere or disappeared
    private void CheckShot()
    {
        if (!waitingForResult) return;
        if (shotArrow != null && !shotArrow.HasLanded) return;

        waitingForResult = false;
        combo = enemy.CurrentHealth < healthAtShot ? combo + 1 : 0;
        SetText(comboText, combo > 1 ? "COMBO x" + combo : "");
    }

    private void Update()
    {
        if (player == null || enemy == null) return;

        SetHealth(player, blueSmallBar, blueBigBar, blueHealthText);
        SetHealth(enemy, redSmallBar, redBigBar, redHealthText);

        CheckShot();

        if (!roundScored && (player.IsDead || enemy.IsDead))
        {
            roundScored = true;
            if (enemy.IsDead) blueScore++;
            else redScore++;
            ShowRound(blueScore + redScore);
        }

        if (!roundScored) time += Time.deltaTime;
        SetText(timeText, $"{(int)time / 60:00}:{(int)time % 60:00}");
    }

    private void ShowRound(int round)
    {
        SetText(roundText, $"ROUND {round:00}");
        SetText(blueScoreText, blueScore.ToString());
        SetText(redScoreText, redScore.ToString());
    }

    private static void SetHealth(Health health, RectTransform small,
                                  RectTransform big, TMP_Text label)
    {
        float amount = Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
        if (small != null) small.anchorMax = new Vector2(amount, 1f);
        if (big != null) big.anchorMax = new Vector2(amount, 1f);
        SetText(label, $"{health.CurrentHealth:0} / {health.MaxHealth:0}");
    }

    private static void SetText(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }
}