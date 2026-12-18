using UnityEngine;

/// <summary>Drives a police jeep after the player: siren, flashing lights, ramming, boxing in, deploying constables.</summary>
[RequireComponent(typeof(Vehicle))]
public class PoliceDriver : MonoBehaviour
{
    private Vehicle v;
    private float stuck, reverseTimer, flash, boxTimer;
    private bool deployed;
    private Renderer redLamp, blueLamp;

    private void Start()
    {
        v = GetComponent<Vehicle>();
        v.SetPhysics(true);
        SoundFx.Loop(gameObject, SoundFx.SirenClip, 0.45f);
        redLamp = v.body.Find("Siren red")?.GetComponent<Renderer>();
        blueLamp = v.body.Find("Siren blue")?.GetComponent<Renderer>();
    }

    private void Update()
    {
        flash += Time.deltaTime;
        bool phase = (int)(flash * 5f) % 2 == 0;
        if (redLamp != null) redLamp.sharedMaterial = Build.Mat(new Color(1f, 0.1f, 0.1f) * (phase ? 1f : 0.25f), 0.5f, phase ? 3f : 0f);
        if (blueLamp != null) blueLamp.sharedMaterial = Build.Mat(new Color(0.1f, 0.3f, 1f) * (phase ? 0.25f : 1f), 0.5f, phase ? 0f : 3f);
    }

    private void FixedUpdate()
    {
        var player = PlayerController.Instance;
        if (player == null || v.playerDriven) return;
        Vector3 target = player.Position;
        if (player.InVehicle) target += player.vehicle.rb.velocity * 0.6f; // lead the target
        Vector3 local = transform.InverseTransformPoint(target);
        float dist = Vector3.Distance(transform.position, player.Position);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;

        if (!player.InVehicle && dist < 14f)
        {
            // Pull up and send constables after the player on foot.
            v.throttle = 0; v.handbrake = true; v.steer = 0;
            if (!deployed && Mathf.Abs(v.Speed) < 2f)
            {
                deployed = true;
                for (int i = 0; i < 2; i++)
                    WantedSystem.Instance?.SpawnOfficer(transform.position + transform.right * (i == 0 ? 2f : -2f));
            }
            return;
        }
        v.handbrake = false;

        if (reverseTimer > 0f)
        {
            reverseTimer -= Time.fixedDeltaTime;
            v.throttle = -0.7f; v.steer = -Mathf.Sign(angle);
            return;
        }
        v.steer = Mathf.Clamp(angle / 30f, -1f, 1f);
        float wantThrottle = dist > 25f ? 1f : dist > 8f ? 0.75f : 0.5f;
        if (Mathf.Abs(angle) > 100f && dist < 20f) { v.throttle = -0.6f; v.steer = -v.steer; } // target behind: back up and turn
        else v.throttle = wantThrottle;

        stuck = Mathf.Abs(v.Speed) < 1f && Mathf.Abs(v.throttle) > 0.3f ? stuck + Time.fixedDeltaTime : 0f;
        if (stuck > 1.8f) { reverseTimer = 1.3f; stuck = 0f; }
        if (dist > 160f) Destroy(gameObject); // lost: a new unit will spawn nearer
    }

    /// <summary>True when the player's vehicle is pinned next to this jeep.</summary>
    public bool Boxing(PlayerController p)
    {
        if (!p.InVehicle) return false;
        bool close = Vector3.Distance(transform.position, p.Position) < 5.5f && Mathf.Abs(p.vehicle.Speed) < 1.5f;
        boxTimer = close ? boxTimer + Time.deltaTime : 0f;
        return close && boxTimer > 0.7f;
    }
}
