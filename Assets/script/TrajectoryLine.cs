using UnityEngine;

// Runs late so the bow has already rotated this frame
[DefaultExecutionOrder(100)]
public class TrajectoryLine : MonoBehaviour
{
    [SerializeField] private BowmasterArrowSpawner spawner;

    [Header("Dots")]
    [SerializeField] private int dotCount = 25;
    [SerializeField] private float dotSpacing = 0.5f;
    [SerializeField] private float dotSize = 0.08f;
    [SerializeField] private Material dotMaterial;
    [SerializeField] private bool keepAfterShot = true;   // turn off after testing

    private Transform[] dots;

    private void Start()
    {
        dots = new Transform[dotCount];

        for (int i = 0; i < dotCount; i++)
        {
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "TrajectoryDot";

            // Dots must never block the arrow
            Collider col = dot.GetComponent<Collider>();
            col.enabled = false;
            Destroy(col);

            if (dotMaterial != null)
                dot.GetComponent<Renderer>().sharedMaterial = dotMaterial;

            dot.transform.SetParent(transform, true);
            dot.SetActive(false);
            dots[i] = dot.transform;
        }
    }

    private void LateUpdate()
    {
        int shown = 0;

        if (spawner != null && spawner.CurrentArrow != null &&
            spawner.CurrentArrow.TryGetComponent(out ArrowPhysics arrow))
        {
            shown = DrawPath(arrow);
        }
        else if (keepAfterShot)
        {
            return;   // leave the last path visible for comparison
        }

        for (int i = shown; i < dots.Length; i++)
            dots[i].gameObject.SetActive(false);
    }

    private int DrawPath(ArrowPhysics arrow)
    {
        Vector3 direction = spawner.ShootDirection;
        Vector3 position = arrow.GetTipPosition(direction);
        Vector3 velocity = direction * spawner.ArrowSpeed;

        const float dt = 0.01f;
        float travelled = 0f;
        float time = 0f;
        int shown = 0;

        while (shown < dots.Length && time < 5f)
        {
            velocity += arrow.GetAcceleration(velocity) * dt;
            Vector3 step = velocity * dt;

            if (HitsSomething(arrow, position, step))
                break;

            position += step;
            travelled += step.magnitude;
            time += dt;

            if (travelled >= dotSpacing)
            {
                travelled -= dotSpacing;
                dots[shown].position = position;
                dots[shown].localScale = Vector3.one * dotSize;
                dots[shown].gameObject.SetActive(true);
                shown++;
            }
        }
        return shown;
    }

    private bool HitsSomething(ArrowPhysics arrow, Vector3 from, Vector3 step)
    {
        RaycastHit[] hits = Physics.SphereCastAll(from, arrow.HitRadius,
            step.normalized, step.magnitude, arrow.HitLayers,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit h in hits)
        {
            if (h.distance > 0f && !h.transform.IsChildOf(spawner.transform.root))
                return true;
        }
        return false;
    }
}