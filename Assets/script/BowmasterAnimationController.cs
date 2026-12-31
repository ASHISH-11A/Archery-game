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

    [Header("Return Settings")]
    [SerializeField] private float returnDelay = 0.3f;

    [Header("Animator Settings")]
    [SerializeField] private string layerName = "upperbody";
    [SerializeField] private string finalStateName = "New State";

    // Changed by the settings slider
    public float Sensitivity { get => sensitivity; set => sensitivity = value; }

    private bool isAiming = false;
    private bool waitingForFinalState = false;

    private float currentAngle;
    private float targetAngle;
    private float originalAngle;
    private float returnTimer = -1f;   // -1 means no return is pending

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
            // Read the same axis (Z) that gets rotated
            originalAngle = Mathf.DeltaAngle(0f, aimObject.localEulerAngles.z);
            currentAngle = originalAngle;
            targetAngle = originalAngle;
        }
    }

    private void Update()
    {
        if (Pointer.current == null)
            return;

        // LEFT CLICK PRESSED
        if (Pointer.current.press.wasPressedThisFrame)
        {
            if (!isAiming && !waitingForFinalState && TurnManager.PlayerCanShoot && !GameMenu.BlocksInput())
            {
                StartAiming();
            }
        }

        // MOUSE MOVEMENT WHILE HOLDING
        if (isAiming && Pointer.current.press.isPressed)
        {
            UpdateAiming();
        }

        // LEFT CLICK RELEASED
        if (Pointer.current.press.wasReleasedThisFrame)
        {
            if (isAiming)
            {
                StartFiring();
            }
        }

        UpdateReturn();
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
        returnTimer = -1f;

        animator.SetBool(aimHash, true);
        animator.SetBool(fireHash, false);

        Debug.Log("AIM ON");
    }

    // MOUSE UP AND DOWN
    private void UpdateAiming()
    {
        // Scaled so a swipe feels the same on every screen size
        float mouseY = Pointer.current.delta.ReadValue().y
                       * (1080f / Screen.height);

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

    // RETURN TO ORIGINAL ANGLE AFTER RELEASE
    private void UpdateReturn()
    {
        if (returnTimer < 0f)
            return;

        returnTimer += Time.deltaTime;

        if (returnTimer >= returnDelay)
        {
            targetAngle = originalAngle;
            returnTimer = -1f;
        }
    }

    // START FIRING
    private void StartFiring()
    {
        isAiming = false;
        waitingForFinalState = true;
        returnTimer = 0f;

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