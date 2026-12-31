using UnityEngine;
using System.Collections;

public class EnemyArcher : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform targetPoint;       // empty object on player's chest
    [SerializeField] private Health targetHealth;         // player's Health
    [SerializeField] private Health myHealth;             // enemy's Health

    [Header("Arrow and Bow")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowReference;    // arrow placed on enemy's bow
    [SerializeField] private Transform bowTransform;
    [SerializeField] private float arrowSpeed = 20f;

    [Header("String (optional)")]
    [SerializeField] private Transform stringObject;
    [SerializeField] private Transform stringPoint;
    [SerializeField] private Transform arrowNock;
    [SerializeField] private float stringSpeed = 8f;

    [Header("Body Aim (optional)")]
    [SerializeField] private Transform aimObject;
    [SerializeField] private float aimAngleMultiplier = 1f;   // use -1 if it tilts the wrong way
    [SerializeField] private float aimSmoothness = 8f;

    [Header("Animator (optional)")]
    [SerializeField] private Animator animator;

    [Header("Behaviour")]
    [SerializeField] private float timeBetweenShots = 2f;
    [SerializeField] private float drawTime = 1f;
    [SerializeField] private float missAmount = 0.8f;     // 0 = never misses
    [SerializeField] private bool cameraFollowsArrow = false;

    public bool TurnBased { get; set; }
    public event System.Action<ArrowPhysics> Shot;
    private bool myTurn;

    public void StartTurn() => myTurn = true;

    private GameObject currentArrow;
    private Vector3 stringStart;
    private bool drawing;
    private float aimStart, aimCurrent, aimTarget;

    private void Start()
    {
        if (targetPoint == null || arrowPrefab == null ||
            arrowReference == null || bowTransform == null)
        {
            Debug.LogWarning("EnemyArcher: assign target, arrow and bow!");
            enabled = false;
            return;
        }

        arrowReference.gameObject.SetActive(false);

        if (stringObject != null)
            stringStart = stringObject.localPosition;

        if (aimObject != null)
        {
            aimStart = Mathf.DeltaAngle(0f, aimObject.localEulerAngles.z);
            aimCurrent = aimTarget = aimStart;
        }

        StartCoroutine(ShootLoop());
    }

    private bool CanFight =>
        (myHealth == null || !myHealth.IsDead) &&
        (targetHealth == null || !targetHealth.IsDead);

    private IEnumerator ShootLoop()
    {
        while (CanFight)
        {
            if (TurnBased)
            {
                yield return new WaitUntil(() => myTurn);
                myTurn = false;
            }

            yield return new WaitForSeconds(timeBetweenShots);
            if (!CanFight) break;

            // Draw
            SetAnimation(true, false);
            SpawnArrow();
            drawing = true;

            Vector3 miss = Random.insideUnitSphere * missAmount;
            Vector3 direction = -bowTransform.right;

            for (float t = 0f; t < drawTime && CanFight; t += Time.deltaTime)
            {
                direction = Solve(targetPoint.position + miss);
                float pitch = Mathf.Asin(direction.y) * Mathf.Rad2Deg;
                aimTarget = aimStart - pitch * aimAngleMultiplier;
                yield return null;
            }

            drawing = false;

            if (!CanFight)
            {
                Destroy(currentArrow);
                break;
            }

            // Release
            SetAnimation(true, true);
            Shoot(direction);

            yield return new WaitForSeconds(0.5f);
            SetAnimation(false, false);
            aimTarget = aimStart;
        }

        SetAnimation(false, false);
    }

    private void SpawnArrow()
    {
        currentArrow = Instantiate(arrowPrefab, arrowReference.parent);
        currentArrow.transform.localPosition = arrowReference.localPosition;
        currentArrow.transform.localRotation = arrowReference.localRotation;
        currentArrow.transform.localScale = arrowReference.localScale;
        currentArrow.SetActive(true);

        if (currentArrow.TryGetComponent(out Rigidbody rb))
            rb.isKinematic = true;
    }

    private void Shoot(Vector3 direction)
    {
        if (currentArrow == null ||
            !currentArrow.TryGetComponent(out ArrowPhysics arrow)) return;

        currentArrow.transform.rotation =
            Quaternion.FromToRotation(-bowTransform.right, direction) *
            currentArrow.transform.rotation;

        arrow.Launch(direction, arrowSpeed, transform.root,
                     TurnBased || cameraFollowsArrow);
        Shot?.Invoke(arrow);
        currentArrow = null;
    }

    // Finds the angle that makes the arrow reach the target
    private Vector3 Solve(Vector3 target)
    {
        ArrowPhysics arrow = currentArrow.GetComponent<ArrowPhysics>();
        Vector3 start = arrow.GetTipPosition(-bowTransform.right);

        Vector3 flat = Vector3.ProjectOnPlane(target - start, Vector3.up);
        float distance = flat.magnitude;
        flat.Normalize();
        Vector3 axis = Vector3.Cross(flat, Vector3.up);

        float low = -80f, high = 45f;
        Vector3 direction = flat;

        for (int i = 0; i < 18; i++)
        {
            float pitch = (low + high) * 0.5f;
            direction = Quaternion.AngleAxis(pitch, axis) * flat;

            Vector3 position = start;
            Vector3 velocity = direction * arrowSpeed;
            bool reached = false;

            for (int step = 0; step < 500 && !reached; step++)
            {
                velocity += arrow.GetAcceleration(velocity) * 0.01f;
                position += velocity * 0.01f;
                reached = Vector3.Dot(position - start, flat) >= distance;
            }

            if (!reached || position.y < target.y) low = pitch;
            else high = pitch;
        }
        return direction;
    }

    private void SetAnimation(bool aim, bool fire)
    {
        if (animator == null) return;
        animator.SetBool("aim", aim);
        animator.SetBool("fire", fire);
    }

    private void LateUpdate()
    {
        if (myHealth != null && myHealth.IsDead) return;

        if (aimObject != null)
        {
            aimCurrent = Mathf.Lerp(aimCurrent, aimTarget, aimSmoothness * Time.deltaTime);
            Vector3 angles = aimObject.localEulerAngles;
            angles.z = aimCurrent;
            aimObject.localEulerAngles = angles;
        }

        if (stringObject != null && stringPoint != null && arrowNock != null)
        {
            Vector3 goal = stringStart;
            if (drawing)
            {
                Vector3 world = stringObject.position +
                                (arrowNock.position - stringPoint.position);
                goal = stringObject.parent != null
                    ? stringObject.parent.InverseTransformPoint(world)
                    : world;
            }

            stringObject.localPosition = Vector3.MoveTowards(
                stringObject.localPosition, goal, stringSpeed * Time.deltaTime);
        }
    }
}