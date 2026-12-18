using UnityEngine;

/// <summary>Moves the snatcher's bike along his escape route, dodging traffic and speeding up when chased.</summary>
public class SnatcherRider : MonoBehaviour
{
    public Vector3[] route;
    public bool running;
    private int seg;
    private float along, speed = 12f, offset, targetOffset, dodgeTimer;
    private Vehicle v;

    private void Start() => v = GetComponent<Vehicle>();

    private void FixedUpdate()
    {
        if (!running || route == null || route.Length < 2) { if (v != null) v.kinematicSpeed = 0; return; }
        Vector3 a = route[seg], b = route[(seg + 1) % route.Length];
        Vector3 dir = (b - a).normalized;
        float len = Vector3.Distance(a, b);
        float toCorner = len - along;
        float chasing = PlayerController.Instance != null ? Vector3.Distance(PlayerController.Instance.Position, transform.position) : 99f;
        float want = chasing < 30f ? 15.5f : 12.5f;
        if (toCorner < 10f) want = Mathf.Min(want, 7.5f);
        speed = Mathf.MoveTowards(speed, want, 6f * Time.fixedDeltaTime);

        // Dodge anything in the way by switching sides of the road.
        dodgeTimer -= Time.fixedDeltaTime;
        Vector3 right = Vector3.Cross(Vector3.up, dir);
        if (dodgeTimer <= 0f && Physics.BoxCast(transform.position + Vector3.up * 0.9f + dir * 1.3f, new Vector3(0.4f, 0.4f, 0.2f), dir, out RaycastHit hit, Quaternion.LookRotation(dir), 7f, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform))
        {
            targetOffset = offset > 0.5f ? -2.6f : 2.6f;
            dodgeTimer = 2f;
        }
        else if (dodgeTimer <= 0f) targetOffset = 0f;
        offset = Mathf.MoveTowards(offset, targetOffset, 4f * Time.fixedDeltaTime);

        along += speed * Time.fixedDeltaTime;
        if (along >= len) { along -= len; seg = (seg + 1) % route.Length; }
        Vector3 pos = a + dir * Mathf.Min(along, len) + right * offset;
        v.kinematicSpeed = speed;
        v.rb.MovePosition(pos);
        v.rb.MoveRotation(Quaternion.Slerp(v.rb.rotation, Quaternion.LookRotation(dir), 8f * Time.fixedDeltaTime));
    }
}
