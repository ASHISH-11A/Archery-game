
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BowmasterArrowSpawner : MonoBehaviour
{
    [Header("Arrow Settings")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;

    [Header("Rotation Settings")]
    [SerializeField] private Vector3 arrowRotationOffset;

    [Header("Bow Settings")]
    [SerializeField] private Transform bowTransform;
    [SerializeField] private float arrowSpeed = 20f;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnDelay = 0.5f;

    private GameObject currentArrow;
    private Rigidbody currentRb;

    private Coroutine spawnCoroutine;
    private bool mouseHeld;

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

        if (arrowPrefab == null || arrowSpawnPoint == null ||
            bowTransform == null)
        {
            Debug.LogWarning("Assign all Arrow and Bow references!");
            spawnCoroutine = null;
            yield break;
        }

        // Calculate shooting direction
        Vector3 shootDirection = -bowTransform.right;

        // Calculate arrow rotation at spawn time
        Quaternion aimRotation =
            Quaternion.LookRotation(shootDirection);

        Quaternion finalRotation =
            aimRotation * Quaternion.Euler(arrowRotationOffset);

        // Spawn arrow with correct rotation
        currentArrow = Instantiate(
            arrowPrefab,
            arrowSpawnPoint.position,
            finalRotation
        );

        // Parent arrow to hand
        currentArrow.transform.SetParent(arrowSpawnPoint, true);

        currentRb = currentArrow.GetComponent<Rigidbody>();

        if (currentRb != null)
        {
            currentRb.isKinematic = true;
            currentRb.useGravity = false;
        }

        Debug.Log("Arrow spawned with correct rotation!");

        spawnCoroutine = null;
    }

    private void ReleaseArrow()
    {
        if (currentArrow == null)
            return;

        // Get shooting direction
        Vector3 shootDirection = -bowTransform.right;
        shootDirection.Normalize();

        // Detach from hand
        currentArrow.transform.SetParent(null, true);

        // Keep the same rotation it had while held
        currentArrow.transform.rotation =
            Quaternion.LookRotation(shootDirection) *
            Quaternion.Euler(arrowRotationOffset);

        currentRb = currentArrow.GetComponent<Rigidbody>();

        if (currentRb != null)
        {
            currentRb.isKinematic = false;
            currentRb.useGravity = false;

            currentRb.linearVelocity = shootDirection * arrowSpeed;
            currentRb.angularVelocity = Vector3.zero;
        }

        currentArrow = null;
        currentRb = null;

        Debug.Log("Arrow released and moving!");
    }
}
