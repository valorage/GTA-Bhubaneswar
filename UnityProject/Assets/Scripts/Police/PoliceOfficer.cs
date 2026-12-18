using UnityEngine;

/// <summary>Odisha Police constable on foot: chases, shouts, arrests. Can be knocked down.</summary>
[RequireComponent(typeof(CharacterController))]
public class PoliceOfficer : MonoBehaviour
{
    public HumanoidRig rig;
    public bool guard;             // checkpoint duty: stands still until wanted
    private CharacterController cc;
    private float downTimer, shoutTimer, sidestep, stuckTimer;
    private Vector3 lastPos;
    public bool Down => rig.knockedDown;

    private static readonly string[][] Shouts =
    {
        new[] { "Ruk re! Ruk!", "Stop! Stop right there!" },
        new[] { "Dhara ta ku!", "Catch him!" },
        new[] { "Pala na! Police achhi!", "Don't run! This is the police!" },
        new[] { "Hata re, rasta chhada!", "Move, clear the way!" },
    };

    public static PoliceOfficer Create(Transform parent, Vector3 pos)
    {
        var rig = HumanoidRig.Create(parent, HumanStyle.Police(), "Police constable");
        rig.transform.position = pos;
        var cc = rig.gameObject.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.92f, 0);
        var o = rig.gameObject.AddComponent<PoliceOfficer>();
        o.rig = rig;
        return o;
    }

    private void Awake() => cc = GetComponent<CharacterController>();

    private void Update()
    {
        if (rig.knockedDown)
        {
            downTimer -= Time.deltaTime;
            if (downTimer <= 0f) { rig.GetUp(); cc.enabled = true; }
            return;
        }
        var player = PlayerController.Instance;
        int stars = WantedSystem.Instance != null ? WantedSystem.Instance.Stars : 0;
        if (player == null || (guard && stars == 0)) { rig.Animate(0); Gravity(Vector3.zero); return; }

        Vector3 target = player.Position;
        Vector3 to = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
        float dist = to.magnitude;
        Vector3 dir = to.normalized;
        float speed = dist < 1.2f ? 0f : 5.9f;

        // Simple obstacle avoidance: if a wall is ahead, sidestep for a moment.
        if (sidestep > 0f) { sidestep -= Time.deltaTime; dir = Quaternion.Euler(0, 75f * Mathf.Sign(sidestep + 0.001f), 0) * dir; }
        else if (Physics.SphereCast(transform.position + Vector3.up, 0.3f, dir, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore)
                 && hit.collider.GetComponentInParent<PlayerController>() == null && hit.collider.GetComponentInParent<Vehicle>() == null)
            sidestep = Random.value < 0.5f ? -1.2f : 1.2f;

        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        Gravity(dir * speed);
        rig.Animate(speed);

        stuckTimer = Vector3.Distance(lastPos, transform.position) < 0.5f * Time.deltaTime && speed > 0 ? stuckTimer + Time.deltaTime : 0f;
        lastPos = transform.position;
        if (stuckTimer > 3f && dist > 60f) Destroy(gameObject); // hopelessly stuck far away: a fresh unit will spawn

        shoutTimer -= Time.deltaTime;
        if (dist < 25f && shoutTimer <= 0f)
        {
            shoutTimer = Random.Range(5f, 9f);
            var line = Shouts[Random.Range(0, Shouts.Length)];
            Hud.Instance?.Subtitle("Police", line[0], line[1], 2.5f);
        }
    }

    private void Gravity(Vector3 horizontal)
    {
        if (!cc.enabled) return;
        cc.Move((horizontal + Vector3.down * 9f) * Time.deltaTime);
    }

    public bool CanArrest(PlayerController p)
    {
        if (rig.knockedDown) return false;
        float d = Vector3.Distance(transform.position, p.Position);
        if (p.InVehicle) return d < 2.8f && Mathf.Abs(p.vehicle.Speed) < 1.5f;
        return d < 1.5f;
    }

    public void KnockDown(Vector3 from)
    {
        if (rig.knockedDown) return;
        rig.KnockDown(transform.position - from);
        cc.enabled = false;
        downTimer = 5f;
    }
}
