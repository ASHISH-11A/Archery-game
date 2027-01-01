using UnityEngine;
using System.Collections;

// Put this on the top object of the player and of the enemy.
// It handles walking and keeps the character facing its opponent.
[DefaultExecutionOrder(85)]
public class RandomWalk : MonoBehaviour
{
    [Header("Opponent")]
    [SerializeField] private string opponentTag = "Enemy";   // use "Player" on the enemy
    [SerializeField] private float turnSpeed = 540f;
    [SerializeField] private float facingOffset = 0f;        // fixes a sideways model

    [Header("Plane")]
    [SerializeField] private Renderer walkArea;              // drag your plane here
    [SerializeField] private float heightOffset = 0f;        // raise or lower the feet
    [SerializeField] private float edgeMargin = 1f;

    [Header("Walking")]
    [SerializeField] private AnimationClip walkAnimation;    // tick Loop Time
    [SerializeField, Range(0.1f, 3f)] private float walkAnimationSpeed = 1f;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float minWalk = 2f;
    [SerializeField] private float minOpponentGap = 8f;

    private Transform opponent;
    private Health health;
    private bool walking;
    private Vector3 walkPosition, destination;

    private void Start()
    {
        health = GetComponentInChildren<Health>();

        GameObject other = GameObject.FindWithTag(opponentTag);
        if (other != null && other != gameObject)
            opponent = other.transform;
        else
            Debug.LogWarning($"{name}: set Opponent Tag to the other character's tag", this);
    }

    // Nearest point on top of the plane
    private Vector3 OnPlane(Vector3 point)
    {
        Bounds area = walkArea.bounds;
        point.x = Mathf.Clamp(point.x, area.min.x + edgeMargin, area.max.x - edgeMargin);
        point.z = Mathf.Clamp(point.z, area.min.z + edgeMargin, area.max.z - edgeMargin);
        point.y = area.max.y + heightOffset;
        return point;
    }

    public IEnumerator Walk()
    {
        if (walkArea == null || opponent == null)
        {
            Debug.LogWarning($"{name}: assign Walk Area and Opponent Tag", this);
            yield break;
        }

        if (!TryGetPoint(out destination)) yield break;

        walkPosition = OnPlane(transform.position);
        walking = true;
        if (health != null) health.PlayLoop(walkAnimation, walkAnimationSpeed);

        yield return new WaitUntil(() => !walking);

        if (health != null) health.StopAnimation();
        yield return new WaitForSeconds(180f / Mathf.Max(turnSpeed, 1f)); // turn back
    }

    // LateUpdate runs after the Animator, so animations can't undo this
    private void LateUpdate()
    {
        if (health != null && health.IsDead) return;

        if (walking)
        {
            walkPosition = Vector3.MoveTowards(
                walkPosition, destination, walkSpeed * Time.deltaTime);
            transform.position = walkPosition;
            Face(destination);

            if (Vector3.Distance(walkPosition, destination) < 0.05f)
                walking = false;
        }
        else if (opponent != null)
        {
            Face(opponent.position);
        }
    }

    private bool TryGetPoint(out Vector3 point)
    {
        Bounds area = walkArea.bounds;

        for (int i = 0; i < 100; i++)
        {
            point = OnPlane(new Vector3(
                Random.Range(area.min.x, area.max.x), 0f,
                Random.Range(area.min.z, area.max.z)));

            Vector3 gap = point - opponent.position;
            gap.y = 0f;

            if (gap.magnitude >= minOpponentGap &&
                Vector3.Distance(point, transform.position) >= minWalk)
                return true;
        }

        point = transform.position;
        Debug.LogWarning($"{name}: no free spot. Lower Min Opponent Gap or use a bigger plane.", this);
        return false;
    }

    private void Face(Vector3 position)
    {
        Vector3 direction = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
        if (direction.sqrMagnitude < 0.001f) return;

        float yaw = Quaternion.LookRotation(direction).eulerAngles.y + facingOffset;
        float current = transform.eulerAngles.y;
        float next = Mathf.MoveTowardsAngle(current, yaw, turnSpeed * Time.deltaTime);

        var body = GetComponentInChildren<SkinnedMeshRenderer>();
        Vector3 centre = body != null ? body.bounds.center : transform.position;
        transform.RotateAround(centre, Vector3.up, Mathf.DeltaAngle(current, next));
    }
}