using UnityEngine;
using System.Collections;

// Runs last, so nothing else in these scripts overrides the camera
[DefaultExecutionOrder(200)]
public class TurnManager : MonoBehaviour
{
    // The player scripts only accept a new press while this is true
    public static bool PlayerCanShoot = true;

    [Header("Tags")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string enemyTag = "Enemy";

    // Found automatically from the tags
    private Transform playerBody, enemyBody;
    private BowmasterArrowSpawner player;
    private EnemyArcher enemy;
    private Health playerHealth, enemyHealth;
    private Transform viewTarget;          // character the camera is holding on

    [System.Serializable]
    public class ViewSettings
    {
        [Range(0f, 1f)] public float leftRight;      // 0 = left edge, 0.5 = centre
        [Range(0f, 1f)] public float feetHeight;     // 0 = bottom of screen
        [Range(0.05f, 0.9f)] public float size;      // part of screen height filled
        [Range(0f, 45f)] public float tiltDown;
    }

    [Header("Camera Views (measured from your screenshots)")]
    [SerializeField]
    private ViewSettings playerView = new ViewSettings
    { leftRight = 0.34f, feetHeight = 0.09f, size = 0.45f, tiltDown = 8.5f };
    [SerializeField]
    private ViewSettings enemyView = new ViewSettings
    { leftRight = 0.51f, feetHeight = 0.46f, size = 0.19f, tiltDown = 15f };

    [SerializeField, Range(0.5f, 3f)] private float zoomMultiplier = 1f;   // 1 = like screenshots
    [SerializeField] private float fieldOfView = 60f;
    [SerializeField] private float characterHeight = 0f;            // 0 = measure it
    [SerializeField] private float cameraMoveTime = 1f;

    [Header("Timing")]
    [SerializeField] private float waitAfterHit = 1.5f;

    private ArrowPhysics shotArrow;
    private bool shotFired;

    private void Awake()
    {
        // Without a GameMenu there would be no PLAY screen, so add one
        if (FindAnyObjectByType<GameMenu>() == null)
            gameObject.AddComponent<GameMenu>();

        PlayerCanShoot = false;

        GameObject p = GameObject.FindWithTag(playerTag);
        GameObject e = GameObject.FindWithTag(enemyTag);

        if (p != null)
        {
            playerBody = p.transform;
            player = p.GetComponentInChildren<BowmasterArrowSpawner>();
            playerHealth = p.GetComponentInChildren<Health>();
        }
        if (e != null)
        {
            enemyBody = e.transform;
            enemy = e.GetComponentInChildren<EnemyArcher>();
            enemyHealth = e.GetComponentInChildren<Health>();
        }

        if (player == null || enemy == null ||
            playerHealth == null || enemyHealth == null)
        {
            Debug.LogError("TurnManager: check the tags. The player needs the arrow spawner " +
                           "and Health; the enemy needs EnemyArcher and Health.");
            enabled = false;
            PlayerCanShoot = true;
            return;
        }

        // Animations must not move the characters across the scene
        foreach (Animator a in p.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;
        foreach (Animator a in e.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;

        ArrowPhysics.ManualCamera = true;     // this script returns the camera
        enemy.TurnBased = true;

        player.Shot += OnShot;
        enemy.Shot += OnShot;
    }

    private void OnDestroy()
    {
        PlayerCanShoot = true;
        ArrowPhysics.ManualCamera = false;

        if (player != null) player.Shot -= OnShot;
        if (enemy != null) enemy.Shot -= OnShot;
    }

    private void OnShot(ArrowPhysics arrow)
    {
        viewTarget = null;                    // the arrow takes the camera
        shotArrow = arrow;
        shotFired = true;
        PlayerCanShoot = false;
    }

    private IEnumerator Start()
    {
        if (!enabled) yield break;

        // Nothing happens until PLAY is tapped on the home screen
        yield return new WaitUntil(() => GameMenu.Started);

        while (true)
        {
            // Player turn
            yield return MoveCamera(playerBody);
            HitDisplay.Show("YOUR TURN", Color.white, 1.2f, 0.06f, 0.12f);
            shotFired = false;
            float enemyBefore = enemyHealth.CurrentHealth;
            PlayerCanShoot = true;
            yield return WaitForShot();

            if (enemyHealth.IsDead)
            {
                yield break;
            }

            if (enemyHealth.CurrentHealth < enemyBefore)
                yield return WalkAway(enemyBody);

            // Enemy turn
            yield return MoveCamera(enemyBody);
            HitDisplay.Show("ENEMY TURN", Color.white, 1.2f, 0.06f, 0.12f);
            shotFired = false;
            float playerBefore = playerHealth.CurrentHealth;
            enemy.StartTurn();
            yield return WaitForShot();

            if (playerHealth.IsDead)
            {
                yield break;
            }

            if (playerHealth.CurrentHealth < playerBefore)
                yield return WalkAway(playerBody);
        }
    }

    // The camera watches the character while it walks
    private IEnumerator WalkAway(Transform who)
    {
        RandomWalk walker = who.GetComponentInChildren<RandomWalk>();
        if (walker == null) yield break;

        yield return MoveCamera(who);
        yield return walker.Walk();
    }

    // Waits for the shot, then for the arrow to hit or disappear
    private IEnumerator WaitForShot()
    {
        yield return new WaitUntil(() => shotFired);
        yield return new WaitUntil(() => shotArrow == null || shotArrow.HasLanded);
        yield return new WaitForSeconds(waitAfterHit);
        ArrowPhysics.ReleaseCamera();
    }

    // Camera pose that frames the character as set in ViewSettings
    private void GetView(Camera cam, Transform character,
                         out Vector3 position, out Quaternion rotation)
    {
        ViewSettings view = character == playerBody ? playerView : enemyView;
        cam.fieldOfView = fieldOfView;

        // Always look from the player's side toward the enemy
        // Use the visible models, not the pivots, which may be far away
        Vector3 forward = Vector3.ProjectOnPlane(
            GetBounds(enemyBody).center - GetBounds(playerBody).center, Vector3.up);
        rotation = Quaternion.Euler(view.tiltDown,
            Quaternion.LookRotation(forward).eulerAngles.y, 0f);

        Bounds body = GetBounds(character);
        float height = characterHeight > 0f ? characterHeight : body.size.y;
        Vector3 feet = new Vector3(body.center.x, body.min.y, body.center.z);

        float tan = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
        float distance = height / (view.size * 2f * tan) * zoomMultiplier;

        Vector3 offset = new Vector3(
            (view.leftRight - 0.5f) * 2f * distance * tan * cam.aspect,
            (view.feetHeight - 0.5f) * 2f * distance * tan,
            distance);

        position = feet - rotation * offset;
    }

    // Right-click the component title in the Inspector to use these
    [ContextMenu("Preview Player View")]
    private void PreviewPlayerView() => Preview(true);

    [ContextMenu("Preview Enemy View")]
    private void PreviewEnemyView() => Preview(false);

    private void Preview(bool showPlayer)
    {
        GameObject p = GameObject.FindWithTag(playerTag);
        GameObject e = GameObject.FindWithTag(enemyTag);
        Camera cam = Camera.main;
        if (p == null || e == null || cam == null)
        {
            Debug.LogWarning("Check the Player, Enemy and MainCamera tags.");
            return;
        }

        playerBody = p.transform;
        enemyBody = e.transform;
        GetView(cam, showPlayer ? playerBody : enemyBody,
                out Vector3 position, out Quaternion rotation);
        cam.transform.SetPositionAndRotation(position, rotation);

        Bounds body = GetBounds(showPlayer ? playerBody : enemyBody);
        Debug.Log($"Framing {(showPlayer ? p.name : e.name)}: " +
                  $"height {body.size.y:0.00}, centre {body.center}");
    }

    private Bounds GetBounds(Transform character)
    {
        Bounds total = new Bounds(character.position + Vector3.up * 0.9f,
                                  new Vector3(0.6f, 1.8f, 0.6f));
        bool found = false;

        foreach (SkinnedMeshRenderer r in
                 character.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!found) { total = r.bounds; found = true; }
            else total.Encapsulate(r.bounds);
        }
        return total;
    }

    private IEnumerator MoveCamera(Transform character)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 startPosition = cam.transform.position;
        Quaternion startRotation = cam.transform.rotation;
        GetView(cam, character, out Vector3 position, out Quaternion rotation);

        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(cameraMoveTime, 0.01f))
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, position, s),
                Quaternion.Slerp(startRotation, rotation, s));
            yield return null;
        }
        cam.transform.SetPositionAndRotation(position, rotation);
        viewTarget = character;
    }

    // Keeps tracking the character, so zoom changes show immediately
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || viewTarget == null) return;

        GetView(cam, viewTarget, out Vector3 position, out Quaternion rotation);
        cam.transform.SetPositionAndRotation(position, rotation);
    }

    // Can be connected to a UI Slider to zoom during the game
    public void SetZoom(float value) => zoomMultiplier = value;
}