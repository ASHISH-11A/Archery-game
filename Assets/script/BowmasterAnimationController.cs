
using UnityEngine;
using UnityEngine.InputSystem;

public class BowmasterAnimationController : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("Object to Rotate")]
    [SerializeField] private Transform aimObject;

    [Header("Aiming Settings")]
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float minAngle = -35f;
    [SerializeField] private float maxAngle = 45f;
    [SerializeField] private float smoothness = 12f;

    [Header("Animator Settings")]
    [SerializeField] private string layerName = "upperbody";
    [SerializeField] private string finalStateName = "New State";

    private bool isAiming = false;
    private bool waitingForFinalState = false;

    private float currentAngle;
    private float targetAngle;

    private int aimHash;
    private int fireHash;
    private int layerIndex;
    private int finalStateHash;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
        {
            Debug.LogError("Animator not assigned!");
            enabled = false;
            return;
        }

        aimHash = Animator.StringToHash("aim");
        fireHash = Animator.StringToHash("fire");
        finalStateHash = Animator.StringToHash(finalStateName);

        layerIndex = animator.GetLayerIndex(layerName);

        if (layerIndex == -1)
        {
            Debug.LogError("Animator layer not found: " + layerName);
            enabled = false;
            return;
        }

        animator.SetBool(aimHash, false);
        animator.SetBool(fireHash, false);

        if (aimObject != null)
        {
            currentAngle = aimObject.localEulerAngles.x;

            if (currentAngle > 180f)
                currentAngle -= 360f;

            targetAngle = currentAngle;
        }
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        // LEFT CLICK PRESSED
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (!isAiming && !waitingForFinalState)
            {
                StartAiming();
            }
        }

        // MOUSE MOVEMENT WHILE HOLDING
        if (isAiming && Mouse.current.leftButton.isPressed)
        {
            UpdateAiming();
        }

        // LEFT CLICK RELEASED
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (isAiming)
            {
                StartFiring();
            }
        }

        CheckFinalAnimationState();
    }

    private void LateUpdate()
    {
        RotateAimObject();
    }

    // START AIMING
    private void StartAiming()
    {
        isAiming = true;

        animator.SetBool(aimHash, true);
        animator.SetBool(fireHash, false);

        Debug.Log("AIM ON");
    }

    // MOUSE UP AND DOWN
    private void UpdateAiming()
    {
        float mouseY = Mouse.current.delta.ReadValue().y;

        targetAngle -= mouseY * sensitivity;

        targetAngle = Mathf.Clamp(
            targetAngle,
            minAngle,
            maxAngle
        );
    }

    // ROTATE SELECTED OBJECT
    private void RotateAimObject()
    {
        if (aimObject == null)
            return;

        currentAngle = Mathf.Lerp(
            currentAngle,
            targetAngle,
            smoothness * Time.deltaTime
        );

        Vector3 rotation = aimObject.localEulerAngles;

        rotation.z = currentAngle;

        aimObject.localEulerAngles = rotation;
    }

    // START FIRING
    private void StartFiring()
    {
        isAiming = false;
        waitingForFinalState = true;

        animator.SetBool(fireHash, true);

        Debug.Log("FIRE ON");
    }

    // CHECK FINAL ANIMATION STATE
    private void CheckFinalAnimationState()
    {
        if (!waitingForFinalState)
            return;

        AnimatorStateInfo currentState =
            animator.GetCurrentAnimatorStateInfo(layerIndex);

        bool reachedFinalState =
            currentState.shortNameHash == finalStateHash;

        if (animator.IsInTransition(layerIndex))
        {
            AnimatorStateInfo nextState =
                animator.GetNextAnimatorStateInfo(layerIndex);

            if (nextState.shortNameHash == finalStateHash)
                reachedFinalState = true;
        }

        if (reachedFinalState)
        {
            FinishFiring();
        }
    }

    // RESET BOOLS
    private void FinishFiring()
    {
        waitingForFinalState = false;

        animator.SetBool(aimHash, false);
        animator.SetBool(fireHash, false);

        Debug.Log("AIM OFF");
        Debug.Log("FIRE OFF");
    }
}
