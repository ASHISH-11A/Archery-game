using UnityEngine;

public class ArrowPhysics : MonoBehaviour
{
    [Header("Flight Physics")]
    [SerializeField] private float gravity = 9.81f;
    [SerializeField] private float airDrag = 0.005f;
    [SerializeField] private Vector3 wind = Vector3.zero;
    [SerializeField] private float maxFlightTime = 8f;

    [Header("Hit Settings")]
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float hitRadius = 0.03f;
    [SerializeField] private float penetration = 0.15f;
    [SerializeField] private float quiverAngle = 4f;
    [SerializeField] private float quiverTime = 0.5f;
    [SerializeField] private float stuckLifetime = 10f;   // 0 = stay forever

    [Header("Camera Follow")]
    [SerializeField] private float cameraDistance = 3f;
    [SerializeField] private float cameraHeight = 0.8f;
    [SerializeField] private float cameraBlendTime = 0.25f;
    [SerializeField] private float holdAfterHit = 1.5f;

    // Shared by all arrows so only the newest one controls the camera
    private static ArrowPhysics cameraOwner;
    private static Vector3 homePosition;
    private static Quaternion homeRotation;

    private enum State { Held, Flying, Stuck }
    private State state = State.Held;

    private Vector3 velocity;
    private Vector3 tipPosition;
    private Vector3 tipOffset;          // pivot to tip, in launch space
    private Quaternion modelRotation;   // keeps your model's own axis correction
    private Transform ignoreRoot;
    private float timer;

    private Camera cam;
    private Vector3 blendStartPosition;
    private Quaternion blendStartRotation;
    private float blend;

    private Transform stuckTo;
    private Vector3 stuckLocalPoint;
    private Quaternion stuckLocalRotation;
    private Quaternion stuckWorldRotation;

    // Used by both the arrow and the dotted path preview
    public float HitRadius => hitRadius;
    public LayerMask HitLayers => hitLayers;

    public Vector3 GetAcceleration(Vector3 currentVelocity)
    {
        Vector3 airVelocity = currentVelocity - wind;
        return Vector3.down * gravity
             - airVelocity * (airVelocity.magnitude * airDrag);
    }

    // Tip of the visible model, even if the pivot is off-centre
    public Vector3 GetTipPosition(Vector3 direction)
    {
        Bounds total = default;
        bool found = false;

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            // Ignore trails and particles, which would distort the size
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;

            if (!found) { total = r.bounds; found = true; }
            else total.Encapsulate(r.bounds);
        }

        if (!found) return transform.position;

        float halfLength = Mathf.Abs(direction.x) * total.extents.x
                         + Mathf.Abs(direction.y) * total.extents.y
                         + Mathf.Abs(direction.z) * total.extents.z;

        return total.center + direction * halfLength;
    }

    public static bool ManualCamera;                 // set by TurnManager
    public static void ReleaseCamera() => cameraOwner = null;
    public bool HasLanded => state == State.Stuck;

    public void Launch(Vector3 direction, float speed, Transform shooter,
                       bool followCamera = true)
    {
        direction.Normalize();
        ignoreRoot = shooter;
        transform.SetParent(null, true);

        // This script moves the arrow, so switch Unity physics off
        if (TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
        }
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        Vector3 tip = GetTipPosition(direction);

        Quaternion look = Quaternion.LookRotation(direction);
        modelRotation = Quaternion.Inverse(look) * transform.rotation;
        tipOffset = Quaternion.Inverse(look) * (tip - transform.position);
        tipPosition = tip;

        velocity = direction * speed;
        timer = 0f;
        state = State.Flying;

        if (followCamera)
            TakeCamera();
    }

    private void Update()
    {
        if (state != State.Flying) return;

        // Small steps give a smooth, accurate curve
        float remaining = Time.deltaTime;
        while (remaining > 0f && state == State.Flying)
        {
            float dt = Mathf.Min(remaining, 0.01f);
            Simulate(dt);
            remaining -= dt;
        }

        timer += Time.deltaTime;
        if (state == State.Flying && timer > maxFlightTime)
            Destroy(gameObject);
    }

    private void Simulate(float dt)
    {
        velocity += GetAcceleration(velocity) * dt;

        Vector3 step = velocity * dt;

        if (FindHit(step, out RaycastHit hit))
        {
            Stick(hit);
            return;
        }

        tipPosition += step;
        PlaceArrow(Quaternion.LookRotation(velocity));
    }

    private bool FindHit(Vector3 step, out RaycastHit closest)
    {
        closest = default;
        float best = float.MaxValue;

        RaycastHit[] hits = Physics.SphereCastAll(tipPosition, hitRadius,
            step.normalized, step.magnitude, hitLayers, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit h in hits)
        {
            if (h.distance <= 0f) continue;   // already overlapping at start
            if (ignoreRoot != null && h.transform.IsChildOf(ignoreRoot)) continue;
            if (h.distance < best)
            {
                best = h.distance;
                closest = h;
            }
        }
        return best < float.MaxValue;
    }

    private void PlaceArrow(Quaternion look)
    {
        transform.SetPositionAndRotation(
            tipPosition - look * tipOffset,
            look * modelRotation);
    }

    private void Stick(RaycastHit hit)
    {
        state = State.Stuck;
        timer = 0f;

        Vector3 direction = velocity.normalized;
        float impactSpeed = velocity.magnitude;
        tipPosition = hit.point + direction * penetration;

        // Follow the target if it moves, without parenting (avoids scale skew)
        stuckTo = hit.collider.transform;
        stuckWorldRotation = Quaternion.LookRotation(direction);
        stuckLocalPoint = stuckTo.InverseTransformPoint(tipPosition);
        stuckLocalRotation = Quaternion.Inverse(stuckTo.rotation) * stuckWorldRotation;
        PlaceArrow(stuckWorldRotation);

        // Push movable objects
        if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
            hit.rigidbody.AddForceAtPosition(velocity * 0.1f, hit.point, ForceMode.Impulse);

        // Optional: add OnArrowHit(float speed) on a target for damage or score
        hit.collider.SendMessageUpwards("OnArrowHit", impactSpeed,
            SendMessageOptions.DontRequireReceiver);

        if (stuckLifetime > 0f)
            Destroy(gameObject, Mathf.Max(stuckLifetime, holdAfterHit + 0.1f));
    }

    private void LateUpdate()
    {
        if (state == State.Stuck)
        {
            timer += Time.deltaTime;

            if (stuckTo != null)
            {
                tipPosition = stuckTo.TransformPoint(stuckLocalPoint);
                stuckWorldRotation = stuckTo.rotation * stuckLocalRotation;
            }

            // Quiver around the stuck tip, fading out
            float fade = Mathf.Clamp01(1f - timer / quiverTime);
            float angle = Mathf.Sin(timer * 60f) * quiverAngle * fade;
            PlaceArrow(stuckWorldRotation * Quaternion.Euler(angle, 0f, 0f));
        }

        UpdateCamera();
    }

    private void TakeCamera()
    {
        cam = Camera.main;
        if (cam == null) return;

        if (cameraOwner == null)
        {
            homePosition = cam.transform.position;
            homeRotation = cam.transform.rotation;
        }
        cameraOwner = this;
        blendStartPosition = cam.transform.position;
        blendStartRotation = cam.transform.rotation;
        blend = 0f;
    }

    private void UpdateCamera()
    {
        if (cameraOwner != this || cam == null) return;

        if (state == State.Stuck && timer >= holdAfterHit)
        {
            ReturnCamera();
            return;
        }

        // Stay behind the arrow while it flies, freeze after the hit
        if (state == State.Flying)
            blend = Mathf.Clamp01(blend + Time.deltaTime / Mathf.Max(cameraBlendTime, 0.01f));

        Vector3 forward = velocity.normalized;
        Vector3 position = tipPosition - forward * cameraDistance + Vector3.up * cameraHeight;
        Quaternion rotation = Quaternion.LookRotation(tipPosition - position);

        cam.transform.SetPositionAndRotation(
            Vector3.Lerp(blendStartPosition, position, blend),
            Quaternion.Slerp(blendStartRotation, rotation, blend));
    }

    private void ReturnCamera()
    {
        if (cameraOwner != this) return;
        if (cam != null && !ManualCamera)
            cam.transform.SetPositionAndRotation(homePosition, homeRotation);
        cameraOwner = null;
    }

    private void OnDestroy()
    {
        ReturnCamera();
    }
}