using UnityEngine;

public class ArrowPhysics : MonoBehaviour
{
    [Header("Model")]
    [SerializeField] private bool flipArrow = false;   // tick if it flies tail first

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

    [Header("Realism (look only, path is unchanged)")]
    [SerializeField] private float spinSpeed = 720f;     // degrees per second
    [SerializeField] private float wobbleAngle = 5f;     // shake as it leaves the bow
    [SerializeField] private float wobbleFade = 5f;      // higher = settles sooner
    [SerializeField] private bool showTrail = true;
    [SerializeField] private float trailTime = 0.12f;
    [SerializeField] private float trailWidth = 0.03f;

    [Header("Sounds (drag clips here)")]
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private AudioClip hitSound;

    private float flightTime;
    private float arrowLength;
    private TrailRenderer trail;
    private static Material trailMaterial;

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

    // Finds the model's middle and its long side (the shaft)
    private bool TryGetShaft(out Vector3 centre, out Vector3 shaft)
    {
        centre = transform.position;
        shaft = Vector3.zero;

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            Bounds local;
            if (r is SkinnedMeshRenderer skinned) local = skinned.localBounds;
            else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter filter)
                     && filter.sharedMesh != null) local = filter.sharedMesh.bounds;
            else continue;

            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 side = Vector3.zero;
                side[axis] = local.size[axis];
                side = r.transform.TransformVector(side);

                if (side.sqrMagnitude > shaft.sqrMagnitude)
                {
                    shaft = side;
                    centre = r.transform.TransformPoint(local.center);
                }
            }
        }
        return shaft != Vector3.zero;
    }

    public float GetLength() =>
        TryGetShaft(out _, out Vector3 shaft) ? shaft.magnitude : 0f;

    // Where the point of the arrow is when aimed along this direction
    public Vector3 GetTipPosition(Vector3 direction)
    {
        return TryGetShaft(out Vector3 centre, out Vector3 shaft)
            ? centre + direction * (shaft.magnitude * 0.5f)
            : transform.position;
    }

    // Turns the model so its shaft lies exactly along the flight direction
    private void AlignToFlight(Vector3 direction)
    {
        if (!TryGetShaft(out Vector3 centre, out Vector3 shaft)) return;

        if (Vector3.Dot(shaft, direction) < 0f) shaft = -shaft;   // nearest end
        if (flipArrow) shaft = -shaft;

        Quaternion turn = Quaternion.FromToRotation(shaft, direction);
        transform.SetPositionAndRotation(
            centre + turn * (transform.position - centre),
            turn * transform.rotation);
    }

    // Where the latest arrow struck, used for hit effects
    public static Vector3 LastHitPoint { get; private set; }
    public static Vector3 LastHitNormal { get; private set; }

    // Used by TurnManager to control the camera
    public static bool ManualCamera;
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

        AlignToFlight(direction);
        Vector3 tip = GetTipPosition(direction);
        arrowLength = GetLength();

        Quaternion look = Quaternion.LookRotation(direction);
        modelRotation = Quaternion.Inverse(look) * transform.rotation;
        tipOffset = Quaternion.Inverse(look) * (tip - transform.position);
        tipPosition = tip;

        velocity = direction * speed;
        flightTime = 0f;
        if (showTrail) CreateTrail(tip);
        if (shootSound != null && PlayerData.SoundOn) AudioSource.PlayClipAtPoint(shootSound, tip);
        timer = 0f;
        state = State.Flying;

        if (followCamera)
            TakeCamera();
    }

    // A thin, fading streak behind the arrow
    private void CreateTrail(Vector3 position)
    {
        if (trailMaterial == null)
            trailMaterial = new Material(Shader.Find("Sprites/Default"));

        var holder = new GameObject("Trail");
        holder.transform.position = position;
        holder.transform.SetParent(transform, true);

        trail = holder.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = trailTime;
        trail.startWidth = trailWidth;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 1f, 1f, 0.5f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);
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
        flightTime += dt;

        // Flex from the string fades out, while the shaft keeps spinning
        float wobble = wobbleAngle * Mathf.Exp(-flightTime * wobbleFade)
                       * Mathf.Sin(flightTime * 70f);

        PlaceArrow(Quaternion.LookRotation(velocity)
                   * Quaternion.Euler(0f, wobble, 0f)
                   * Quaternion.AngleAxis(flightTime * spinSpeed, Vector3.forward));
    }

    private bool FindHit(Vector3 step, out RaycastHit closest)
    {
        closest = default;
        float best = float.MaxValue;

        // A capsule as long as the arrow, so point, shaft and tail all count
        Vector3 tail = tipPosition - step.normalized * arrowLength;
        RaycastHit[] hits = Physics.CapsuleCastAll(tail, tipPosition, hitRadius,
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
        // Stop where it touched (no jumping forward if the shaft or tail hit)
        tipPosition += direction * (hit.distance + penetration);

        // Follow the target if it moves, without parenting (avoids scale skew)
        stuckTo = hit.collider.transform;
        // Keep the spin angle it had, so it doesn't snap on impact
        stuckWorldRotation = Quaternion.LookRotation(direction)
            * Quaternion.AngleAxis(flightTime * spinSpeed, Vector3.forward);

        if (trail != null) trail.emitting = false;
        if (hitSound != null && PlayerData.SoundOn) AudioSource.PlayClipAtPoint(hitSound, hit.point);
        stuckLocalPoint = stuckTo.InverseTransformPoint(tipPosition);
        stuckLocalRotation = Quaternion.Inverse(stuckTo.rotation) * stuckWorldRotation;
        PlaceArrow(stuckWorldRotation);

        // Push movable objects
        if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
            hit.rigidbody.AddForceAtPosition(velocity * 0.1f, hit.point, ForceMode.Impulse);

        // Optional: add OnArrowHit(float speed) on a target for damage or score
        LastHitPoint = hit.point;
        LastHitNormal = hit.normal;
        hit.collider.SendMessageUpwards("OnArrowHit", impactSpeed,
            SendMessageOptions.DontRequireReceiver);

        // The arrow stays until the scene reloads for the next round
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