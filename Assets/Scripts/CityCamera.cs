using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1000)]
public class CityCamera : MonoBehaviour
{
    public Transform target;

    public float smooth = 15f;
    public float distanceMultiplier = 1.5f;
    public float heightMultiplier = 0.65f;

    public int cameraMode = 0;

    public string[] cameraNames = {
        "CHASE CAMERA",
        "WIDE CAMERA",
        "HOOD CAMERA",
        "FRONT CAMERA",
        "TOP CAMERA", "COCKPIT CAMERA"
    };

    private float carSize = 1f;
    private Vector3 localCenter;
    private Camera cam;
    private int lastMode = -1;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (target == null) return;

        Renderer[] renderers =
            target.GetComponentsInChildren<Renderer>();

        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;

            foreach (Renderer r in renderers)
                bounds.Encapsulate(r.bounds);

            carSize = Mathf.Max(
                bounds.size.x, bounds.size.z);

            carSize = Mathf.Max(carSize, 0.1f);

            localCenter =
                target.InverseTransformPoint(bounds.center);
        }

        if (cam != null)
        {
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1000f;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Keyboard k = Keyboard.current;

        if (k != null)
        {
            if (k.cKey.wasPressedThisFrame)
                cameraMode = (cameraMode + 1) % 6;

            if (k.digit1Key.wasPressedThisFrame) cameraMode = 0;
            if (k.digit2Key.wasPressedThisFrame) cameraMode = 1;
            if (k.digit3Key.wasPressedThisFrame) cameraMode = 2;
            if (k.digit4Key.wasPressedThisFrame) cameraMode = 3;
            if (k.digit5Key.wasPressedThisFrame) cameraMode = 4;
            if (k.digit6Key.wasPressedThisFrame) cameraMode = 5;
        }

        cameraMode = Mathf.Clamp(cameraMode, 0, 5);

        Vector3 center =
            target.TransformPoint(localCenter);

        Vector3 forward = target.forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 up = Vector3.up;

        Vector3 position;
        Vector3 look;

        switch (cameraMode)
        {
            case 5:
                position = center - forward * carSize * .12f + up * carSize * .23f;
                look = position + forward * 20f;
                break;
            // Camera toan canh
            case 1:
                position = center
                    - forward * carSize * 2.5f
                    + up * carSize * 1.1f;

                look = center;
                break;

            // Camera nap capo
            case 2:
                position = center
                    + forward * carSize * 0.35f
                    + up * carSize * 0.3f;

                look = position + forward * 20f;
                break;

            // Camera nhin dau xe
            case 3:
                position = center
                    + forward * carSize * 1.5f
                    + up * carSize * 0.5f;

                look = center;
                break;

            // Camera tren cao
            case 4:
                position = center
                    + up * carSize * 4f
                    - forward * carSize * 0.1f;

                look = center;
                break;

            // Camera bam sat duoi xe
            default:
                position = center
                    - forward * carSize * Mathf.Max(distanceMultiplier, 1.85f)
                    + up * carSize * Mathf.Max(heightMultiplier, .85f);

                look = center
                    + forward * carSize * 0.2f;
                break;
        }

        float t = 1f - Mathf.Exp(
            -smooth * Time.unscaledDeltaTime);

        if (lastMode != cameraMode)
        {
            transform.position = position;
            lastMode = cameraMode;
        }
        else
        {
            transform.position = Vector3.Lerp(
                transform.position, position, t);
        }

        Vector3 anchor = center + Vector3.up * carSize * 0.15f;
        Vector3 ray = transform.position - anchor;
        if (cameraMode != 5 && ray.sqrMagnitude > 0.001f)
        {
            float distance = ray.magnitude;
            foreach (var hit in Physics.SphereCastAll(anchor, 0.08f, ray.normalized, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(target)) continue;
                distance = Mathf.Min(distance, Mathf.Max(0.03f, hit.distance - 0.1f));
            }
            transform.position = anchor + ray.normalized * distance;
        }

        Vector3 direction = look - transform.position;

        if (direction.sqrMagnitude > 0.00001f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }
}
