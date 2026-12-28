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

    [Header("Spawn Settings")]
    [SerializeField] private float spawnDelay = 0.5f;

    private GameObject currentArrow;
    private Rigidbody currentRb;

    private Coroutine spawnCoroutine;
    private bool mouseHeld;

    private void Start()
    {
        // The reference arrow is only a position guide, so hide it
        if (arrowReference != null)
            arrowReference.gameObject.SetActive(false);
    }

    // Read by TrajectoryLine
    public GameObject CurrentArrow => currentArrow;
    public Vector3 ShootDirection { get; private set; }

    private void LateUpdate()
    {
        // The final aim of this frame: the dots and the shot both use it
        if (bowTransform != null)
            ShootDirection = (-bowTransform.right).normalized;
    }
    public float ArrowSpeed => arrowSpeed;

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            mouseHeld = true;

            if (currentArrow == null && spawnCoroutine == null)
                spawnCoroutine = StartCoroutine(SpawnArrow());
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            mouseHeld = false;

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            ReleaseArrow();
        }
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

        // ArrowPhysics on the prefab handles flight, hits and camera
        if (currentArrow.TryGetComponent(out ArrowPhysics arrow))
            arrow.Launch(shootDirection, arrowSpeed, transform.root);
        else
            Debug.LogWarning("Add ArrowPhysics to the arrow prefab!");

        currentArrow = null;
        currentRb = null;
    }
}