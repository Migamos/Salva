using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ClockPointer : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField, Min(0.1f)] private float degreesPerClick = 30f;
    [SerializeField, Range(0f, 360f)] private float correctRotationDegrees;
    [SerializeField, Min(0f)] private float correctToleranceDegrees = 3f;
    [SerializeField, Tooltip("Current local Z rotation in degrees; updated while playing.")]
    private float currentRotationDegrees;

    private RectTransform pointerTransform;
    private RectTransform clockTransform;
    private Image pointerImage;
    private float previousPointerAngle;
    private float startingRotation;
    private float accumulatedClockwiseRotation;
    private bool isDragging;

    public bool IsCorrectlyPositioned =>
        Mathf.Abs(Mathf.DeltaAngle(
            correctRotationDegrees,
            pointerTransform.localEulerAngles.z)) <= correctToleranceDegrees;
    public bool IsDragging => isDragging;

    private void Awake()
    {
        pointerTransform = GetComponent<RectTransform>();
        clockTransform = pointerTransform.parent as RectTransform;
        pointerImage = GetComponent<Image>();
        pointerImage.alphaHitTestMinimumThreshold = 0.1f;
        UpdateCurrentRotation();
    }

    private void Update()
    {
        UpdateCurrentRotation();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (clockTransform == null ||
            !TryGetPointerAngle(eventData, out previousPointerAngle))
            return;

        startingRotation = pointerTransform.localEulerAngles.z;
        accumulatedClockwiseRotation = 0f;
        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !TryGetPointerAngle(eventData, out float pointerAngle))
            return;

        float dragRotation = Mathf.DeltaAngle(previousPointerAngle, pointerAngle);
        previousPointerAngle = pointerAngle;

        if (dragRotation >= 0f)
            return;

        accumulatedClockwiseRotation -= dragRotation;
        float snappedRotation =
            Mathf.Floor(accumulatedClockwiseRotation / degreesPerClick) * degreesPerClick;
        pointerTransform.localRotation =
            Quaternion.Euler(0f, 0f, startingRotation - snappedRotation);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private bool TryGetPointerAngle(PointerEventData eventData, out float pointerAngle)
    {
        pointerAngle = 0f;
        if (clockTransform == null || degreesPerClick <= 0f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                clockTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPointerPosition) ||
            localPointerPosition.sqrMagnitude < 0.0001f)
            return false;

        pointerAngle = Mathf.Atan2(
            localPointerPosition.y,
            localPointerPosition.x) * Mathf.Rad2Deg;
        return true;
    }

    private void UpdateCurrentRotation()
    {
        currentRotationDegrees = pointerTransform.localEulerAngles.z;
    }
}
