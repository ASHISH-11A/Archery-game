
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class AngularScaleUI : MonoBehaviour
{
    public enum RotationAxis
    {
        X,
        Y,
        Z
    }

    [Header("Spine Reference")]
    [SerializeField] private Transform spineTransform;
    [SerializeField] private RotationAxis rotationAxis = RotationAxis.X;

    [Header("UI References")]
    [SerializeField] private RectTransform indicator;
    [SerializeField] private TMP_Text angleText;

    [Header("Angle Settings")]
    [SerializeField] private float minAngle = -90f;
    [SerializeField] private float maxAngle = 90f;

    [Header("Scale Settings")]
    [SerializeField] private float pixelsPerDegree = 3f;
    [SerializeField] private bool invertAngle = false;

    private float startingRotation;
    private float currentAngle;

    private bool isAiming;

    private void Update()
    {
        if (Mouse.current == null || spineTransform == null)
            return;

        // Start tracking when left mouse is pressed
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            startingRotation = GetSpineRotation();
            isAiming = true;
        }

        // Update angle while left mouse is held
        if (Mouse.current.leftButton.isPressed && isAiming)
        {
            UpdateAngle();
        }

        // Stop tracking when left mouse is released
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isAiming = false;
        }
    }

    private float GetSpineRotation()
    {
        Vector3 rotation = spineTransform.localEulerAngles;

        switch (rotationAxis)
        {
            case RotationAxis.X:
                return rotation.x;

            case RotationAxis.Y:
                return rotation.y;

            case RotationAxis.Z:
                return rotation.z;
        }

        return 0f;
    }

    private void UpdateAngle()
    {
        float currentRotation = GetSpineRotation();

        // Calculate rotation relative to starting position
        currentAngle = Mathf.DeltaAngle(
            startingRotation,
            currentRotation
        );

        if (invertAngle)
            currentAngle = -currentAngle;

        currentAngle = Mathf.Clamp(
            currentAngle,
            minAngle,
            maxAngle
        );

        UpdateUI();
    }

    private void UpdateUI()
    {
        // Move angular scale indicator
        if (indicator != null)
        {
            Vector2 position = indicator.anchoredPosition;

            position.y = currentAngle * pixelsPerDegree;

            indicator.anchoredPosition = position;
        }

        // Display current angle
        if (angleText != null)
        {
            angleText.text = currentAngle.ToString("0.0") + "°";
        }
    }
}
