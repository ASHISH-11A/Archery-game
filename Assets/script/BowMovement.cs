using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BowMovement : MonoBehaviour
{
    [Header("Bow Object")]
    [SerializeField] private Transform bowObject;       // the part that gets pulled

    [Header("String Alignment")]
    [Tooltip("Empty child of the string, exactly where the arrow should touch it")]
    [SerializeField] private Transform stringPoint;

    [Tooltip("Empty child at the back end of the reference arrow")]
    [SerializeField] private Transform arrowNock;

    [Header("Movement Speeds")]
    [SerializeField] private float moveToTargetSpeed = 8f;
    [SerializeField] private float returnSpeed = 4f;

    [Header("Return Delay")]
    [SerializeField] private float returnDelay = 0.5f;

    private Vector3 originalPosition;
    private Coroutine moveCoroutine;

    private void Start()
    {
        if (bowObject == null)
            bowObject = transform;

        originalPosition = bowObject.localPosition;

        if (stringPoint == null || arrowNock == null)
        {
            Debug.LogWarning("Assign String Point and Arrow Nock!");
            enabled = false;
        }
        else if (arrowNock.IsChildOf(bowObject))
        {
            Debug.LogWarning("Arrow Nock must not be a child of the pulled object!");
            enabled = false;
        }
    }

    private void Update()
    {
        if (Pointer.current == null)
            return;

        if (Pointer.current.press.wasPressedThisFrame && TurnManager.PlayerCanShoot && !GameMenu.BlocksInput())
            StartMove(PullString());

        if (Pointer.current.press.wasReleasedThisFrame)
            StartMove(ReturnBow());
    }

    private void StartMove(IEnumerator routine)
    {
        // Only one movement runs at a time, so pull and return never fight
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(routine);
    }

    // Position that puts the string point exactly on the arrow's end
    private Vector3 GetPullPosition()
    {
        Vector3 world = bowObject.position +
                        (arrowNock.position - stringPoint.position);

        return bowObject.parent != null
            ? bowObject.parent.InverseTransformPoint(world)
            : world;
    }

    private IEnumerator PullString()
    {
        // Keeps following the nock while held, even if the bow rotates
        while (true)
        {
            bowObject.localPosition = Vector3.MoveTowards(
                bowObject.localPosition,
                GetPullPosition(),
                moveToTargetSpeed * Time.deltaTime);

            yield return null;
        }
    }

    private IEnumerator ReturnBow()
    {
        yield return new WaitForSeconds(returnDelay);

        while (Vector3.Distance(bowObject.localPosition, originalPosition) > 0.001f)
        {
            bowObject.localPosition = Vector3.MoveTowards(
                bowObject.localPosition,
                originalPosition,
                returnSpeed * Time.deltaTime);

            yield return null;
        }

        bowObject.localPosition = originalPosition;
        moveCoroutine = null;
    }
}