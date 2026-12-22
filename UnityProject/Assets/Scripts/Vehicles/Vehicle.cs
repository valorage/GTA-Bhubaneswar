using System.Collections.Generic;
using UnityEngine;
#if UNITY_6000_0_OR_NEWER
using PhysicMaterial = UnityEngine.PhysicsMaterial;
using PhysicMaterialCombine = UnityEngine.PhysicsMaterialCombine;
#endif

public enum VehicleKind { Hatchback, Sedan, Taxi, Auto, Scooter, Motorbike, Bus, PoliceJeep }

/// <summary>
/// Any vehicle in the world. Two modes:
///  - kinematic: moved along a lane by TrafficAgent, or parked;
///  - physics: driven with throttle/steer by the player or a police driver (arcade handling).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Vehicle : MonoBehaviour
{
    public VehicleKind kind;
    public string displayName;
    public float maxSpeed = 22f, accel = 7f, brakeDecel = 16f, turnRate = 85f, grip = 22f;
    public float length = 4f, width = 1.7f, height = 1.5f;
    public bool twoWheeler;
    public Transform body;
    public readonly List<Transform> wheels = new List<Transform>();
    public Vector3 seatLocal;
    public HumanoidRig rider;          // visible driver/rider (null when empty)
    public Transform driverBust;       // simplified driver for cars

    public float throttle, steer;
    public bool handbrake;
    public bool playerDriven;
    public bool police;
    public float kinematicSpeed;
    public Rigidbody rb;
    private float wheelSpin;
    private float steerSmoothed;
    private Vector3 contactNormal;
    private float contactTime = -10f;
    private static PhysicMaterial slick;

    public bool PhysicsMode => !rb.isKinematic;
    public float Speed => PhysicsMode ? Vector3.Dot(rb.velocity, transform.forward) : kinematicSpeed;
    public bool HasDriver => rider != null || driverBust != null || playerDriven;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Configure(float mass, Vector3 colliderSize, Vector3 colliderCenter)
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.isKinematic = true;
        if (slick == null) slick = new PhysicMaterial("Slick") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicMaterialCombine.Minimum, bounciness = 0.05f };
        var col = gameObject.AddComponent<BoxCollider>();
        col.size = colliderSize; col.center = colliderCenter; col.sharedMaterial = slick;
    }

    public void SetPhysics(bool on)
    {
        if (on == PhysicsMode) return;
        rb.isKinematic = !on;
        if (on) rb.velocity = transform.forward * kinematicSpeed;
        var agent = GetComponent<TrafficAgent>();
        if (agent != null && on) agent.enabled = false;
    }

    private void FixedUpdate()
    {
        if (!PhysicsMode) return;
        float dt = Time.fixedDeltaTime;
        Vector3 v = rb.velocity;
        Vector3 fwd = transform.forward, right = transform.right;
        float fwdSpeed = Vector3.Dot(v, fwd);
        float latSpeed = Vector3.Dot(v, right);

        // Ease the steering in and out instead of snapping it from the raw key state.
        steerSmoothed = Mathf.MoveTowards(steerSmoothed, steer, (Mathf.Abs(steer) > Mathf.Abs(steerSmoothed) ? 3.5f : 6f) * dt);

        float target = throttle >= 0 ? throttle * maxSpeed : throttle * maxSpeed * 0.35f;
        float rate;
        if (handbrake) { target = 0; rate = brakeDecel * 1.2f; }
        else if (Mathf.Abs(throttle) < 0.05f) rate = 3f;                      // coasting
        else if (fwdSpeed * target < -0.1f) rate = brakeDecel;                // braking against motion
        else rate = Mathf.Abs(target) > Mathf.Abs(fwdSpeed) ? accel * AccelCurve(fwdSpeed) : 4f;
        fwdSpeed = Mathf.MoveTowards(fwdSpeed, target, rate * dt);
        latSpeed = Mathf.MoveTowards(latSpeed, 0f, (handbrake ? grip * 0.25f : grip) * dt);

        Vector3 nv = fwd * fwdSpeed + right * latSpeed;
        // Touching a wall: slide along it instead of being pushed back into it every step
        // (that fight is what made the car jitter, stick and then lurch).
        if (Time.time - contactTime < 0.12f)
        {
            Vector3 n = Vector3.ProjectOnPlane(contactNormal, Vector3.up).normalized;
            float into = Vector3.Dot(nv, -n);
            if (into > 0f) nv += n * into;
        }
        nv.y = Mathf.Min(v.y, 0.5f);
        rb.velocity = nv;
        rb.angularVelocity = Vector3.zero;

        float speedFactor = Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 3f) * Mathf.Sign(fwdSpeed);
        float highSpeedDamp = 1f - 0.45f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / maxSpeed);
        float yaw = steerSmoothed * turnRate * speedFactor * highSpeedDamp * (handbrake ? 1.4f : 1f) * dt;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0, yaw, 0));

        // Fell through or got launched: put it back on the road through the rigidbody (no teleport pop).
        Vector3 p = rb.position;
        if (p.y < -0.5f || p.y > 3f)
        {
            p.y = 0.05f;
            rb.position = p;
            rb.velocity = new Vector3(nv.x, 0f, nv.z);
        }
    }

    /// <summary>Strong pull away from rest, tapering near top speed, so speed builds smoothly.</summary>
    private float AccelCurve(float fwdSpeed) => Mathf.Lerp(1.25f, 0.55f, Mathf.Clamp01(Mathf.Abs(fwdSpeed) / maxSpeed));

    private void OnCollisionStay(Collision c)
    {
        if (!PhysicsMode || c.contactCount == 0) return;
        // Only static scenery or other heavy things count as walls for sliding.
        if (c.rigidbody != null && !c.rigidbody.isKinematic) return;
        contactNormal = c.GetContact(0).normal;
        contactTime = Time.time;
    }

    private void Update()
    {
        float speed = Speed;
        wheelSpin += speed / 0.3f * Mathf.Rad2Deg * Time.deltaTime;
        foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(wheelSpin, 0, 90);
        if (twoWheeler && body != null)
        {
            float lean = PhysicsMode ? -steerSmoothed * Mathf.Clamp01(Mathf.Abs(speed) / 8f) * 18f : 0f;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(0, 0, lean), 6f * Time.deltaTime);
        }
    }

    private void OnCollisionEnter(Collision c)
    {
        if (PhysicsMode && c.contactCount > 0) { contactNormal = c.GetContact(0).normal; contactTime = Time.time; }
        if (!playerDriven) return;
        float impact = c.relativeVelocity.magnitude;
        var target = c.collider.GetComponentInParent<MissionTarget>();
        if (target != null) { target.Hit(); return; }
        var ped = c.collider.GetComponentInParent<Pedestrian>();
        if (ped != null && impact > 3f)
        {
            ped.HitBy(transform.position, true);
            return;
        }
        var cop = c.collider.GetComponentInParent<PoliceOfficer>();
        if (cop != null && impact > 3f) { cop.KnockDown(transform.position); WantedSystem.Instance?.ReportCrime(2, "You ran over a police officer"); return; }
        var other = c.collider.GetComponentInParent<Vehicle>();
        if (other != null && other.police && impact > 6f) WantedSystem.Instance?.ReportCrime(1, "You rammed a police vehicle");
        if (other != null) Hud.Instance?.Shake(Mathf.Clamp01(impact / 20f));
    }

    /// <summary>World position beside the vehicle for getting out (driver side = right in India).</summary>
    public Vector3 ExitPoint()
    {
        Vector3 side = transform.right * (width / 2 + 0.7f);
        Vector3 p = transform.position + side;
        if (Physics.CheckSphere(p + Vector3.up * 0.9f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) p = transform.position - side;
        p.y = 0.05f;
        return p;
    }

    public Vector3 SeatWorld => transform.TransformPoint(seatLocal);
}
