using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class TycoonCameraController : MonoBehaviour
{
    [Header("Камера")]
    [SerializeField] private Camera mainCamera;

    [Header("Перемещение")]
    [SerializeField] private float mousePanSpeed = 0.015f;
    [SerializeField] private float touchPanSpeed = 0.015f;

    [SerializeField] private Vector2 xLimits = new Vector2(-6f, 6f);
    [SerializeField] private Vector2 zLimits = new Vector2(-6f, 6f);

    [Header("Приближение")]
    [SerializeField] private float minZoomDistance = 8f;
    [SerializeField] private float maxZoomDistance = 18f;
    [SerializeField, Min(0f)] private float orthographicOverviewWidth = 0f;
    [SerializeField] private bool limitZoomOutToOverview;
    [SerializeField, Min(0f)] private float orthographicMinimumWidth = 0f;

    [Header("Границы видимой области на земле")]
    [SerializeField] private bool limitGroundView;
    [SerializeField] private Vector2 groundXLimits = new Vector2(-40f, 65f);
    [SerializeField] private Vector2 groundZLimits = new Vector2(-67f, 81f);

    [SerializeField] private float mouseZoomStep = 1.5f;
    [SerializeField] private float pinchZoomSpeed = 0.015f;

    private Vector3 zoomDirection;
    private float zoomDistance;
    private float lastAspect;
    private float authoredOverviewSize;

    private Vector2 previousMousePosition;
    private bool mouseGestureBlocked;



    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }


    private void OnDisable()
    {
        GuildUIInput.TouchGestureBlocked = false;
        EnhancedTouchSupport.Disable();
    }


    private void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera.orthographic)
        {
            // Используем заданный стартовый масштаб с учётом пропорций кадра.
            authoredOverviewSize = mainCamera.orthographicSize;
            zoomDistance = Mathf.Max(
                authoredOverviewSize,
                orthographicOverviewWidth / (2f * mainCamera.aspect)
            );
        }
        else
        {
            Vector3 cameraLocalPosition = mainCamera.transform.localPosition;
            zoomDistance = cameraLocalPosition.magnitude;
            zoomDirection = cameraLocalPosition.normalized;
        }

        zoomDistance = Mathf.Clamp(
            zoomDistance,
            minZoomDistance,
            maxZoomDistance
        );

        ApplyZoom();
    }


    private void Update()
    {
        // При изменении размера окна или ориентации экрана учитываем новую проекцию.
        if (mainCamera.orthographic && !Mathf.Approximately(mainCamera.aspect, lastAspect))
            ApplyZoom();

        if (Touch.activeTouches.Count == 0)
            HandleMouse();
        HandleTouch();
    }


    private void HandleMouse()
    {
        if (Mouse.current == null)
            return;

        Vector2 position = Mouse.current.position.ReadValue();
        bool overUI = GuildUIInput.IsOverUI(position);
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            previousMousePosition = position;
            mouseGestureBlocked = overUI;
        }

        if (Mouse.current.leftButton.isPressed)
        {
            Vector2 delta = position - previousMousePosition;
            previousMousePosition = position;
            // Жест, начавшийся на UI или вошедший в окно, не перемещает мир.
            mouseGestureBlocked |= overUI;
            if (!mouseGestureBlocked)
                Pan(delta, mousePanSpeed);
        }
        else
        {
            mouseGestureBlocked = false;
            previousMousePosition = position;
        }

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (!overUI && !mouseGestureBlocked && Mathf.Abs(scroll) > 0.01f)
        {
            zoomDistance += scroll > 0 ? -mouseZoomStep : mouseZoomStep;
            ApplyZoom();
        }
    }
    private void HandleTouch()
    {
        var touches = Touch.activeTouches;
        if (touches.Count == 0)
        {
            GuildUIInput.TouchGestureBlocked = false;
            return;
        }

        foreach (Touch touch in touches)
        {
            if (GuildUIInput.IsOverUI(touch.screenPosition) || GuildUIInput.IsOverUI(touch.startScreenPosition))
                GuildUIInput.TouchGestureBlocked = true;
        }

        if (GuildUIInput.TouchGestureBlocked)
            return;

        if (touches.Count == 1)
        {
            Touch touch = touches[0];

            Pan(touch.delta, touchPanSpeed);
        }

        if (touches.Count >= 2)
        {
            Touch touch1 = touches[0];
            Touch touch2 = touches[1];

            float currentDistance = Vector2.Distance(
                touch1.screenPosition,
                touch2.screenPosition
            );

            float previousDistance = Vector2.Distance(
                touch1.screenPosition - touch1.delta,
                touch2.screenPosition - touch2.delta
            );

            float pinchDelta =
                currentDistance - previousDistance;

            zoomDistance -=
                pinchDelta * pinchZoomSpeed;

            ApplyZoom();
        }
    }



    private void Pan(Vector2 inputDelta, float speed)
    {
        float zoomMultiplier =
            zoomDistance / minZoomDistance;

        Vector3 movement =
            (
                -transform.right * inputDelta.x
                - transform.forward * inputDelta.y
            )
            * speed
            * zoomMultiplier;

        transform.position += movement;

        ClampPan();
    }


    private void ApplyZoom()
    {
        float maximum = maxZoomDistance;
        float minimum = minZoomDistance;

        if (mainCamera.orthographic)
        {
            minimum = Mathf.Max(minimum, orthographicMinimumWidth / (2f * mainCamera.aspect));
            if (limitZoomOutToOverview)
            {
                float overview = Mathf.Max(authoredOverviewSize, orthographicOverviewWidth / (2f * mainCamera.aspect));
                maximum = Mathf.Min(maximum, overview);
            }
            if (TryGetGroundProjection(out _, out Vector2 extentPerSize))
            {
                maximum = Mathf.Min(maximum,
                    (groundXLimits.y - groundXLimits.x) / (2f * Mathf.Max(extentPerSize.x, 0.001f)),
                    (groundZLimits.y - groundZLimits.x) / (2f * Mathf.Max(extentPerSize.y, 0.001f)));
            }
        }

        maximum = Mathf.Max(0.01f, maximum);
        zoomDistance = Mathf.Clamp(zoomDistance, Mathf.Min(minimum, maximum), maximum);

        if (mainCamera.orthographic)
            mainCamera.orthographicSize = zoomDistance;
        else
            mainCamera.transform.localPosition = zoomDirection * zoomDistance;

        lastAspect = mainCamera.aspect;
        ClampPan();
    }

    // Пересекаем ортографический прямоугольник камеры с плоскостью пола.
    // Это учитывает диагональный ракурс, наклон, масштаб и соотношение сторон.
    private bool TryGetGroundProjection(out Vector2 centerOffset, out Vector2 extentPerSize)
    {
        centerOffset = Vector2.zero;
        extentPerSize = Vector2.zero;
        if (!limitGroundView || !mainCamera.orthographic)
            return false;

        Transform view = mainCamera.transform;
        Vector3 forward = view.forward;
        if (forward.y >= -0.001f)
            return false;

        Vector3 center = view.position - forward * (view.position.y / forward.y);
        Vector3 right = view.right - forward * (view.right.y / forward.y);
        Vector3 up = view.up - forward * (view.up.y / forward.y);
        centerOffset = new Vector2(center.x - transform.position.x, center.z - transform.position.z);
        extentPerSize = new Vector2(
            Mathf.Abs(right.x) * mainCamera.aspect + Mathf.Abs(up.x),
            Mathf.Abs(right.z) * mainCamera.aspect + Mathf.Abs(up.z));
        return true;
    }

    private void ClampPan()
    {
        Vector3 position = transform.position;
        position.x = Mathf.Clamp(position.x, xLimits.x, xLimits.y);
        position.z = Mathf.Clamp(position.z, zLimits.x, zLimits.y);

        if (TryGetGroundProjection(out Vector2 offset, out Vector2 extentPerSize))
        {
            Vector2 extent = extentPerSize * zoomDistance;
            position.x = ClampViewAxis(position.x, groundXLimits, offset.x, extent.x);
            position.z = ClampViewAxis(position.z, groundZLimits, offset.y, extent.y);
        }

        transform.position = position;
    }

    private static float ClampViewAxis(float position, Vector2 bounds, float offset, float extent)
    {
        float minimum = bounds.x - offset + extent;
        float maximum = bounds.y - offset - extent;
        if (minimum > maximum)
            return (minimum + maximum) * 0.5f;
        return Mathf.Clamp(position, minimum, maximum);
    }
}
