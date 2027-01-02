using UnityEngine;

// Bends the player's aim so the arrow travels to the chosen object.
// Aiming up or down shoots above or below it.
// Turns the player before the spawner reads the bow direction
[DefaultExecutionOrder(80)]
public class EnemyAim : MonoBehaviour
{
    [SerializeField] private Transform enemy;

    [Header("Object to aim at")]
    [SerializeField] private Transform aimTarget;    // empty = middle of the enemy

    [Header("Rotate Player")]
    [SerializeField] private Transform player;          // object to rotate
    [SerializeField] private Transform lookTarget;      // empty = faces the aim target
    [SerializeField] private float turnSpeed = 360f;    // degrees per second
    [SerializeField] private float facingOffset = 0f;   // fixes a sideways model

    [Header("Your aim range in degrees")]
    [SerializeField] private float lowestAim = -35f;    // lowest shot
    [SerializeField] private float highestAim = 45f;    // highest shot

    [Header("How far above and below the object (units)")]
    [SerializeField] private float upRange = 2f;
    [SerializeField] private float downRange = 1.5f;

    private void LateUpdate()
    {
        Transform target = lookTarget != null ? lookTarget
                         : aimTarget != null ? aimTarget : enemy;
        if (player == null || target == null) return;

        // RandomWalk does the turning when it is on the player
        if (player.GetComponentInParent<RandomWalk>() != null ||
            player.GetComponentInParent<IdleFacing>() != null) return;

        // Ignore height, so the player never leans forward or back
        Vector3 toTarget = Vector3.ProjectOnPlane(
            target.position - player.position, Vector3.up);
        if (toTarget.sqrMagnitude < 0.01f) return;

        float yaw = Quaternion.LookRotation(toTarget).eulerAngles.y + facingOffset;
        float current = player.eulerAngles.y;
        float next = Mathf.MoveTowardsAngle(current, yaw, turnSpeed * Time.deltaTime);

        // Turn around the visible body, so an off-centre pivot can't move it
        var body = player.GetComponentInChildren<SkinnedMeshRenderer>();
        Vector3 centre = body != null ? body.bounds.center : player.position;
        player.RotateAround(centre, Vector3.up, Mathf.DeltaAngle(current, next));
    }

    private Vector3 lastTarget;
    private float nextWarning;

    // Red ball in the Scene view = where the arrow is being aimed
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (lastTarget != Vector3.zero)
            Gizmos.DrawSphere(lastTarget, 0.15f);
    }

    private void Warn(string message)
    {
        if (Time.time < nextWarning) return;
        nextWarning = Time.time + 2f;
        Debug.LogWarning(message, this);
    }

    [Header("Help")]
    [SerializeField] private bool helpHeight = false;   // off = you control up and down

    public Vector3 Correct(Vector3 start, Vector3 aim, float speed, ArrowPhysics arrow)
    {
        Vector3 target;
        if (aimTarget != null)
            target = aimTarget.position;
        else if (enemy != null && TryGetBody(out Bounds body))
            target = body.center;
        else
        {
            Warn("EnemyAim: assign Aim Target, or an Enemy with hit boxes.");
            return aim;
        }

        float aimAngle = Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f)) * Mathf.Rad2Deg;

        // Level aim hits the object; up or down goes above or below it
        if (aimAngle >= 0f)
            target.y += upRange * Mathf.InverseLerp(0f, highestAim, aimAngle);
        else
            target.y -= downRange * Mathf.InverseLerp(0f, lowestAim, aimAngle);

        lastTarget = target;

        if (!helpHeight)
        {
            // Turn left/right to the target, but keep the bow's own up/down angle
            Vector3 heading = Vector3.ProjectOnPlane(target - start, Vector3.up);
            if (heading.sqrMagnitude < 0.01f) return aim;

            float pitch = Mathf.Asin(Mathf.Clamp(aim.y, -1f, 1f));
            return heading.normalized * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
        }

        Vector3 flat = Vector3.ProjectOnPlane(target - start, Vector3.up);
        float distance = flat.magnitude;
        if (distance < 0.1f) return aim;

        flat /= distance;
        Vector3 side = Vector3.Cross(Vector3.up, flat);

        float yaw = 0f;
        Vector3 direction = aim;

        // Repeat so that sideways wind is also cancelled
        for (int pass = 0; pass < 3; pass++)
        {
            Vector3 heading = Quaternion.AngleAxis(yaw, Vector3.up) * flat;
            Vector3 axis = Vector3.Cross(heading, Vector3.up);
            float low = -80f, high = 45f;

            for (int i = 0; i < 18; i++)
            {
                float pitch = (low + high) * 0.5f;
                direction = Quaternion.AngleAxis(pitch, axis) * heading;

                bool reached = Simulate(start, direction * speed, flat, distance,
                                        arrow, out Vector3 end);

                if (!reached || end.y < target.y) low = pitch;
                else high = pitch;
            }

            if (Simulate(start, direction * speed, flat, distance, arrow, out Vector3 result))
            {
                float error = Vector3.Dot(result - target, side);
                yaw -= Mathf.Atan2(error, distance) * Mathf.Rad2Deg;

                if (pass == 2 && result.y < target.y - 0.3f)
                    Warn("EnemyAim: target out of reach. Raise Arrow Speed.");
            }
            else if (pass == 2)
            {
                Warn("EnemyAim: arrow cannot reach that far. Raise Arrow Speed.");
            }
        }
        return direction;
    }

    // Where is the arrow when it has covered the distance to the enemy?
    private bool Simulate(Vector3 position, Vector3 velocity, Vector3 flat,
                          float distance, ArrowPhysics arrow, out Vector3 end)
    {
        Vector3 start = position;
        const float dt = 0.01f;

        for (int i = 0; i < 500; i++)
        {
            velocity += arrow.GetAcceleration(velocity) * dt;
            position += velocity * dt;

            if (Vector3.Dot(position - start, flat) >= distance)
            {
                end = position;
                return true;
            }
        }
        end = position;
        return false;
    }

    private bool TryGetBody(out Bounds body)
    {
        body = default;
        bool found = false;

        foreach (Hitbox box in enemy.GetComponentsInChildren<Hitbox>())
        {
            Collider c = box.GetComponent<Collider>();
            if (!c.enabled) continue;   // dead enemy

            if (!found) { body = c.bounds; found = true; }
            else body.Encapsulate(c.bounds);
        }
        return found;
    }
}