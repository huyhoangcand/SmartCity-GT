using UnityEngine;
using UnityEngine.InputSystem;

public class CityCar : MonoBehaviour
{
    public float maxSpeed = 25f;
    public float acceleration = 10f;
    public float steering = 85f;
    public float coastDeceleration = 3f;
    public float brakeDeceleration = 18f;
    public float reverseSpeed = 5f;
    public float TouchThrottle, TouchSteer;
    public bool TouchBrake;
    public float SpeedKmh => rb ? rb.linearVelocity.magnitude * 3.6f : 0f;
    public string Gear => !rb || SpeedKmh < 0.5f ? "N" : Vector3.Dot(rb.linearVelocity, transform.forward) < 0 ? "R" : "D";
    private float steerInput;
    private float speed;
    private Rigidbody rb;
    private float nextCollisionRefresh;

    void Start()
    {
        maxSpeed = 60f / 3.6f; reverseSpeed = 10f / 3.6f; acceleration = 3.5f; steering = 65f; coastDeceleration = 2.5f; brakeDeceleration = 12f;
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezePositionY |
                         RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationZ;
        CityCollisionSetup.Body(gameObject);
        CityCollisionSetup.ConfigurePlayer(gameObject);
    }

    void FixedUpdate()
    {
        if (Time.time >= nextCollisionRefresh)
        {
            nextCollisionRefresh = Time.time + 2f;
            CityCollisionSetup.ConfigurePlayer(gameObject);
        }
        Keyboard k = Keyboard.current;
        

        float v = TouchThrottle;
        float h = TouchSteer;

        if (k != null && (k.wKey.isPressed || k.upArrowKey.isPressed))
            v = 1;

        if (k != null && (k.sKey.isPressed || k.downArrowKey.isPressed))
            v = -1;

        if (k != null && (k.aKey.isPressed || k.leftArrowKey.isPressed))
            h = -1;

        if (k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed))
            h = 1;

        speed = Vector3.Dot(rb.linearVelocity, rb.rotation * Vector3.forward);
        float target = v >= 0 ? v * maxSpeed : v * reverseSpeed;
        if (v * speed < 0) target = 0;
        steerInput = Mathf.MoveTowards(steerInput, h, 4f * Time.fixedDeltaTime);

        speed = Mathf.MoveTowards(
            speed, target, (v * speed < 0 ? brakeDeceleration : v == 0 ? coastDeceleration : acceleration) * Time.fixedDeltaTime);

        // Phanh xe
        if (TouchBrake || (k != null && k.spaceKey.isPressed))
            speed = Mathf.MoveTowards(
                speed, 0, brakeDeceleration * Time.fixedDeltaTime);
        speed = Mathf.Clamp(speed, -reverseSpeed, maxSpeed);

        // Quay dau xe
        float turn = steerInput * steering * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed)) *
            Mathf.Clamp01(Mathf.Abs(speed) / 3f) *
            Mathf.Sign(speed) * Time.fixedDeltaTime;

        Quaternion rotation = rb.rotation *
            Quaternion.Euler(0, turn, 0);

        rb.MoveRotation(rotation);

        Vector3 velocity = rotation * Vector3.forward * speed;
        Vector3 direction = velocity.normalized;
        if (velocity.sqrMagnitude > 0.001f)
        {
            foreach (var hit in rb.SweepTestAll(direction, velocity.magnitude * Time.fixedDeltaTime + 0.03f, QueryTriggerInteraction.Ignore))
            {
                if (!CityCollisionSetup.IsBuilding(hit.collider)) continue;
                if (Vector3.Dot(direction, hit.normal) >= -0.01f) continue;
                speed = 0f;
                velocity = Vector3.zero;
                break;
            }
        }
        rb.linearVelocity = velocity;
    }
}
