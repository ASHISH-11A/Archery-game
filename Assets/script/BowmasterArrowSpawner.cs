using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

// Runs after the bow has rotated, but before TrajectoryLine
[DefaultExecutionOrder(90)]
public class BowmasterArrowSpawner : MonoBehaviour
{
    [Header("Arrow Settings")]
    [SerializeField] private GameObject arrowPrefab;

    [Tooltip("Arrow placed in the scene exactly where the spawned arrow should appear")]
    [SerializeField] private Transform arrowReference;

    [Header("Bow Settings")]
    [SerializeField] private Transform bowTransform;
    [SerializeField] private float arrowSpeed = 20f;
    [Header("Left / Right Aim")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private bool aimAtEnemy = true;
    [SerializeField] private float sideOffset = 0f;   // + right, - left (degrees)
    private Renderer enemyBody;

    [SerializeField] private float aimOffset = 0f;   // degrees added to the bow's angle
    [SerializeField] private EnemyAim enemyAim;

    [Header("Hold Time Limits (seconds)")]
    [SerializeField] private float maxHoldTime = 3f;   // held longer = no shot (0 = no limit)
    [SerializeField] private float minHoldTime = 0f;   // released sooner = no shot

    private float pressTime;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnDelay = 0.5f;

    private GameObject currentArrow;
    private Rigidbody currentRb;

    private Coroutine spawnCoroutine;
    private bool mouseHeld;

    private void Start()
    {
        // Connect EnemyAim even if the Inspector field was left empty
        if (enemyAim == null)
            enemyAim = FindAnyObjectByType<EnemyAim>();
        if (enemyAim == null)
            Debug.LogWarning("No EnemyAim in the scene: arrows will not aim at the object.");

        // The reference arrow is only a position guide, so hide it
        if (arrowReference != null)
            arrowReference.gameObject.SetActive(false);
    }

    // Read by TrajectoryLine
    public GameObject CurrentArrow => currentArrow;
    public Vector3 ShootDirection { get; private set; }

    // Replaces the left/right part of the aim and keeps the up/down angle
    private Vector3 TurnToEnemy(Vector3 aim, Vector3 from)
    {
        if (enemyBody == null)
        {
            GameObject enemy = GameObject.FindWithTag(enemyTag);
            if (enemy != null)
                enemyBody = enemy.GetComponentInChildren<SkinnedMeshRenderer>();
            if (enemyBody == null) return aim;
        }

        Vector3 flat = Vector3.ProjectOnPlane(enemyBody.bounds.center - from, Vector3.up);
        if (flat.sqrMagnitude < 0.01f) return aim;

        Vector3 heading = Quaternion.AngleAxis(sideOffset, Vector3.up) * flat.normalized;
        float pitch = Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f));
        return heading * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
    }

    private void LateUpdate()
    {
        // The final aim of this frame: the dots and the shot both use it
        if (bowTransform == null) return;

        Vector3 aim = BowAim();

        if (enemyAim != null && currentArrow != null &&
            currentArrow.TryGetComponent(out ArrowPhysics arrow))
        {
            Vector3 start = arrow.GetTipPosition(aim);
            aim = enemyAim.Correct(start, aim, arrowSpeed, arrow);
        }

        if (aimAtEnemy && currentArrow != null &&
            currentArrow.TryGetComponent(out ArrowPhysics held))
        {
            aim = TurnToEnemy(aim, held.GetTipPosition(Vector3.zero));  // arrow's middle
        }

        ShootDirection = aim;
    }
    public float ArrowSpeed => arrowSpeed;
    // How far the bow is tilted up (+) or down (-), in degrees
    public float AimAngle => bowTransform == null ? 0f
        : Mathf.Asin(Mathf.Clamp(BowAim().y, -1f, 1f)) * Mathf.Rad2Deg;

    // The bow's direction, tilted by Aim Offset
    private Vector3 BowAim()
    {
        Vector3 direction = (-bowTransform.right).normalized;
        Vector3 axis = Vector3.Cross(direction, Vector3.up);
        return axis.sqrMagnitude < 0.001f
            ? direction
            : Quaternion.AngleAxis(aimOffset, axis.normalized) * direction;
    }
    public event System.Action<ArrowPhysics> Shot;

    private void Update()
    {
        if (Pointer.current == null)
            return;

        if (Pointer.current.press.wasPressedThisFrame && TurnManager.PlayerCanShoot && !GameMenu.BlocksInput())
        {
            mouseHeld = true;
            pressTime = Time.time;

            if (currentArrow == null && spawnCoroutine == null)
                spawnCoroutine = StartCoroutine(SpawnArrow());
        }

        if (Pointer.current.press.wasReleasedThisFrame)
        {
            mouseHeld = false;

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            float holdTime = Time.time - pressTime;
            bool tooLong = maxHoldTime > 0f && holdTime > maxHoldTime;

            if (tooLong || holdTime < minHoldTime)
                CancelArrow();
            else
                ReleaseArrow();
        }
    }

    // Removes the drawn arrow without shooting it
    private void CancelArrow()
    {
        if (currentArrow != null)
            Destroy(currentArrow);

        currentArrow = null;
        currentRb = null;
    }

    private IEnumerator SpawnArrow()
    {
        yield return new WaitForSeconds(spawnDelay);

        if (!mouseHeld)
        {
            spawnCoroutine = null;
            yield break;
        }

        if (arrowPrefab == null || arrowReference == null || bowTransform == null)
        {
            Debug.LogWarning("Assign all Arrow and Bow references!");
            spawnCoroutine = null;
            yield break;
        }

        // Spawn under the same parent as the reference arrow
        currentArrow = Instantiate(arrowPrefab, arrowReference.parent);

        // Copy position, rotation and size so it overlaps exactly
        currentArrow.transform.localPosition = arrowReference.localPosition;
        currentArrow.transform.localRotation = arrowReference.localRotation;
        currentArrow.transform.localScale = arrowReference.localScale;
        currentArrow.SetActive(true);

        currentRb = currentArrow.GetComponent<Rigidbody>();

        if (currentRb != null)
        {
            currentRb.isKinematic = true;
            currentRb.useGravity = false;
            // Interpolation can make a held arrow lag behind the hand
            currentRb.interpolation = RigidbodyInterpolation.None;
        }

        spawnCoroutine = null;
    }

    private void ReleaseArrow()
    {
        if (currentArrow == null)
            return;

        // Fire exactly where the dots were last drawn
        Vector3 shootDirection = ShootDirection != Vector3.zero
            ? ShootDirection
            : (-bowTransform.right).normalized;

        // Point the held arrow along the corrected direction
        Vector3 rawAim = (-bowTransform.right).normalized;
        currentArrow.transform.rotation =
            Quaternion.FromToRotation(rawAim, shootDirection) *
            currentArrow.transform.rotation;

        // ArrowPhysics on the prefab handles flight, hits and camera
        if (currentArrow.TryGetComponent(out ArrowPhysics arrow))
        {
            arrow.Launch(shootDirection, arrowSpeed, transform.root);
            Shot?.Invoke(arrow);
        }
        else
        {
            Debug.LogWarning("Add ArrowPhysics to the arrow prefab!");
        }

        currentArrow = null;
        currentRb = null;
    }
}