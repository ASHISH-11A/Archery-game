
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BowMovement : MonoBehaviour
{
    [Header("Bow Object")]
    [SerializeField] private Transform bowObject;

    [Header("Target Position")]
    [SerializeField] private Vector3 targetPosition;

    [Header("Movement Speeds")]
    [SerializeField] private float moveToTargetSpeed = 8f;
    [SerializeField] private float returnSpeed = 4f;

    [Header("Return Delay")]
    [SerializeField] private float returnDelay = 0.5f;

    private Vector3 originalPosition;

    private Coroutine returnCoroutine;

    private void Start()
    {
        if (bowObject == null)
            bowObject = transform;

        originalPosition = bowObject.localPosition;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        // LEFT MOUSE BUTTON PRESSED
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (returnCoroutine != null)
            {
                StopCoroutine(returnCoroutine);
                returnCoroutine = null;
            }

            StartCoroutine(MoveBow(targetPosition, moveToTargetSpeed));

            Debug.Log("Bow moving to target position");
        }

        // LEFT MOUSE BUTTON RELEASED
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (returnCoroutine != null)
                StopCoroutine(returnCoroutine);

            returnCoroutine = StartCoroutine(ReturnBowAfterDelay());
        }
    }

    private IEnumerator ReturnBowAfterDelay()
    {
        // Wait after mouse release
        yield return new WaitForSeconds(returnDelay);

        Debug.Log("Bow returning to original position");

        // Return to original position
        yield return StartCoroutine(
            MoveBow(originalPosition, returnSpeed)
        );

        returnCoroutine = null;
    }

    private IEnumerator MoveBow(Vector3 destination, float speed)
    {
        while (Vector3.Distance(
            bowObject.localPosition, destination) > 0.001f)
        {
            bowObject.localPosition = Vector3.MoveTowards(
                bowObject.localPosition,
                destination,
                speed * Time.deltaTime
            );

            yield return null;
        }

        bowObject.localPosition = destination;
    }
}
