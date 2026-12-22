using UnityEngine;

/// <summary>
/// AI driver that follows one lane (keep-left), brakes for anything ahead,
/// obeys the Master Canteen signal and honks at players blocking the road.
/// </summary>
[RequireComponent(typeof(Vehicle))]
public class TrafficAgent : MonoBehaviour
{
    public CityMap.Lane lane;
    public float distance;
    private Vehicle v;
    private float speed, cruise, blockedTime, honkCooldown;
    private float contactHold; // touching the player or a driven car: stop dead instead of shoving it

    private void Start()
    {
        v = GetComponent<Vehicle>();
        cruise = lane.speed * Random.Range(0.8f, 1.1f);
        if (v.kind == VehicleKind.Bus) cruise *= 0.75f;
        if (v.kind == VehicleKind.Auto) cruise = Mathf.Min(cruise, 10f);
        speed = cruise * 0.5f;
        Place();
    }

    private void FixedUpdate()
    {
        if (v.PhysicsMode || lane == null) return;
        float dt = Time.fixedDeltaTime;
        float target = cruise;
        if (contactHold > 0f)
        {
            // A kinematic car can't be pushed back, so it must not keep driving into anything it touches.
            contactHold -= dt;
            speed = 0f;
            v.kinematicSpeed = 0f;
            return;
        }

        // Anything ahead in our lane? (people, cars, the player, police)
        float look = 4f + speed * 1.3f;
        Vector3 half = new Vector3(Mathf.Max(0.35f, v.width * 0.45f), 0.45f, 0.2f);
        Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * (v.length * 0.5f + 0.35f);
        bool playerAhead = false;
        if (Physics.BoxCast(origin, half, transform.forward, out RaycastHit hit, transform.rotation, look, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
        {
            float free = hit.distance - 1.2f;
            target = Mathf.Min(target, Mathf.Max(0f, free) * 1.1f);
            playerAhead = hit.collider.GetComponentInParent<PlayerController>() != null
                          || (hit.collider.GetComponentInParent<Vehicle>()?.playerDriven ?? false);
            if (free < 0.6f) blockedTime += dt; else blockedTime = 0f;
        }
        else blockedTime = 0f;

        // Master Canteen signal.
        if (lane.stopDistance > 0)
        {
            float toLine = lane.stopDistance - distance;
            if (toLine > -0.5f && toLine < 35f)
            {
                var s = TrafficSignal.State(lane.northSouth);
                if (s == TrafficSignal.Light.Red || (s == TrafficSignal.Light.Amber && toLine > 8f))
                    target = Mathf.Min(target, Mathf.Max(0f, toLine - 0.3f) * 0.8f);
            }
        }

        honkCooldown -= dt;
        if (playerAhead && blockedTime > 1.2f && honkCooldown <= 0f)
        {
            honkCooldown = Random.Range(2.5f, 5f);
            SoundFx.Horn(transform.position, v.twoWheeler ? 1.4f : v.kind == VehicleKind.Bus ? 0.7f : 1f);
        }
        // Gridlock breaker at unsignalled junctions: creep through after a long wait (never through the player).
        if (blockedTime > 7f && !playerAhead) target = 2f;

        speed = Mathf.MoveTowards(speed, target, (target < speed ? 9f : 2.8f) * dt);
        distance += speed * dt;
        if (distance > lane.length)
        {
            Vector3 start = lane.Point(0) + Vector3.up * 1f;
            if (!Physics.CheckBox(start, new Vector3(v.width, 0.8f, v.length), Quaternion.LookRotation(lane.dir), ~0, QueryTriggerInteraction.Ignore))
                distance = 0f;
            else { distance = lane.length; speed = 0f; }
        }
        v.kinematicSpeed = speed;
        Place();
    }

    private void OnCollisionStay(Collision c) => CheckContact(c);
    private void OnCollisionEnter(Collision c) => CheckContact(c);

    private void CheckContact(Collision c)
    {
        if (v == null || v.PhysicsMode || c.contactCount == 0) return;
        var other = c.collider.GetComponentInParent<Vehicle>();
        bool driven = other != null && other.PhysicsMode;
        bool player = c.collider.GetComponentInParent<PlayerController>() != null;
        if (!driven && !player) return;
        // Only stop for things in front or beside us, not for something rear-ending us.
        Vector3 to = c.GetContact(0).point - transform.position;
        if (Vector3.Dot(to, transform.forward) > -v.length * 0.35f) contactHold = 1.2f;
    }

    private void Place()
    {
        Vector3 p = lane.Point(distance);
        Quaternion r = Quaternion.LookRotation(lane.dir);
        if (Application.isPlaying && v != null && v.rb != null && v.rb.isKinematic) { v.rb.MovePosition(p); v.rb.MoveRotation(r); }
        else transform.SetPositionAndRotation(p, r);
    }
}
