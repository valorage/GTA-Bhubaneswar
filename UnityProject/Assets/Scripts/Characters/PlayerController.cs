using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Subham, the player. Walks/runs/jumps (WASD, Shift, Space), punches (left mouse / Q),
/// uses things (E), gets in and out of vehicles (F) and drives them (WASD, Space handbrake, H horn).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public HumanoidRig rig;
    public Vehicle vehicle;
    public float walkSpeed = 2.2f, runSpeed = 6.8f;
    public Interactable focus;

    private CharacterController cc;
    private Vector3 velocity;
    private float punchCooldown;
    private AudioSource engine;

    public bool InVehicle => vehicle != null;
    public Vector3 Position => InVehicle ? vehicle.transform.position : transform.position;
    public static readonly HumanStyle Style = new HumanStyle
    {
        skin = new Color(0.58f, 0.41f, 0.29f), shirt = new Color(0.55f, 0.12f, 0.15f), pants = new Color(0.18f, 0.24f, 0.42f),
        hair = new Color(0.05f, 0.04f, 0.04f), height = 1.74f,
    };

    public static PlayerController Create(Vector3 pos, Quaternion rot)
    {
        var rig = HumanoidRig.Create(null, Style, "Player - Subham");
        rig.transform.SetPositionAndRotation(pos, rot);
        var cc = rig.gameObject.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
        var pc = rig.gameObject.AddComponent<PlayerController>();
        pc.rig = rig;
        return pc;
    }

    private void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
    }

    private bool InputBlocked => GameManager.Instance != null && GameManager.Instance.InputBlocked;

    private void Update()
    {
        if (InVehicle) { DriveUpdate(); return; }
        if (rig.knockedDown) return;

        float h = InputBlocked ? 0 : Input.GetAxisRaw("Horizontal");
        float v = InputBlocked ? 0 : Input.GetAxisRaw("Vertical");
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : Vector3.right;
        Vector3 move = Vector3.ClampMagnitude(fwd * v + right * h, 1f);
        bool sprint = Input.GetKey(KeyCode.LeftShift);
        float speed = (sprint ? runSpeed : (move.sqrMagnitude > 0.01f ? 4.2f : walkSpeed));
        Vector3 horizontal = move * speed;
        if (move.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 12f * Time.deltaTime);

        if (cc.isGrounded)
        {
            velocity.y = -2f;
            if (!InputBlocked && Input.GetKeyDown(KeyCode.Space)) velocity.y = 5.2f;
        }
        velocity.y += Physics.gravity.y * Time.deltaTime;
        cc.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);
        rig.Animate(horizontal.magnitude);

        if (InputBlocked) { focus = null; return; }

        punchCooldown -= Time.deltaTime;
        if ((Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked || Input.GetKeyDown(KeyCode.Q)) && punchCooldown <= 0f) Punch();

        focus = FindFocus();
        if (focus != null && Input.GetKeyDown(KeyCode.E)) focus.onInteract?.Invoke();
        if (Input.GetKeyDown(KeyCode.F)) TryEnterVehicle();
    }

    private Interactable FindFocus()
    {
        Interactable best = null; float bestD = float.MaxValue;
        foreach (Interactable i in Interactable.All)
        {
            if (i == null || !i.isActiveAndEnabled || !i.available()) continue;
            float d = Vector3.Distance(transform.position, i.transform.position);
            if (d < i.radius && d < bestD) { best = i; bestD = d; }
        }
        return best;
    }

    private void Punch()
    {
        punchCooldown = 0.45f;
        rig.Punch();
        Vector3 center = transform.position + Vector3.up * 1.2f + transform.forward * 0.9f;
        foreach (Collider c in Physics.OverlapSphere(center, 0.7f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.transform.IsChildOf(transform)) continue;
            var ped = c.GetComponentInParent<Pedestrian>();
            if (ped != null) { ped.HitBy(transform.position, false); return; }
            var cop = c.GetComponentInParent<PoliceOfficer>();
            if (cop != null) { cop.KnockDown(transform.position); SoundFx.Punch(center); WantedSystem.Instance?.ReportCrime(2, "You attacked a police officer"); return; }
            var target = c.GetComponentInParent<MissionTarget>();
            if (target != null) { target.Hit(); SoundFx.Punch(center); return; }
        }
    }

    // ---------- Vehicles ----------
    private void TryEnterVehicle()
    {
        Vehicle best = null; float bestD = 3.6f;
        foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            var veh = c.GetComponentInParent<Vehicle>();
            if (veh == null || veh.playerDriven) continue;
            float d = Vector3.Distance(transform.position, c.ClosestPoint(transform.position));
            if (d < bestD) { best = veh; bestD = d; }
        }
        if (best == null) return;
        if (best.kind == VehicleKind.Bus) { Hud.Instance?.Toast("You can't drive a bus... yet."); return; }
        if (best.GetComponent<MissionTarget>() != null) return;
        EnterVehicle(best);
    }

    public void EnterVehicle(Vehicle v)
    {
        if (v.HasDriver)
        {
            // Carjacking: the driver is pulled out and runs off.
            HumanStyle s = v.rider != null ? v.rider.style : HumanStyle.Random(new System.Random());
            VehicleFactory.RemoveDriver(v);
            var victim = Pedestrian.Spawn(null, s, v.ExitPoint(), Quaternion.identity, false, "Carjack victim");
            victim.Scare(transform.position);
            WantedSystem.Instance?.ReportCrime(v.police ? 2 : 1, v.police ? "You stole a police vehicle" : "You stole a vehicle");
        }
        vehicle = v;
        v.playerDriven = true;
        v.SetPhysics(true);
        v.throttle = v.steer = 0;
        var agent = v.GetComponent<TrafficAgent>();
        if (agent != null) Destroy(agent);
        VehicleFactory.AddDriver(v, Style);
        cc.enabled = false;
        rig.transform.Find("Model").gameObject.SetActive(false);
        engine = SoundFx.Loop(v.gameObject, SoundFx.EngineClip, 0.35f, 0.3f);
        Hud.Instance?.Toast(v.displayName + "  -  F to get out, Space handbrake, H horn");
        GameManager.Instance?.OnPlayerEnteredVehicle(v);
    }

    public void ExitVehicle()
    {
        if (vehicle == null) return;
        Vehicle v = vehicle;
        Vector3 exit = v.ExitPoint();
        VehicleFactory.RemoveDriver(v);
        v.playerDriven = false; v.throttle = 0; v.steer = 0; v.handbrake = true;
        if (engine != null) Destroy(engine);
        vehicle = null;
        transform.position = exit;
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(v.transform.forward, Vector3.up));
        rig.transform.Find("Model").gameObject.SetActive(true);
        cc.enabled = true;
        velocity = Vector3.zero;
    }

    private void DriveUpdate()
    {
        Vehicle v = vehicle;
        if (v == null) return;
        transform.position = v.transform.position; // keep the player object with the vehicle
        bool blocked = InputBlocked;
        v.throttle = blocked ? 0 : Input.GetAxisRaw("Vertical");
        v.steer = blocked ? 0 : Input.GetAxisRaw("Horizontal");
        v.handbrake = !blocked && Input.GetKey(KeyCode.Space);
        if (engine != null) engine.pitch = 0.7f + Mathf.Abs(v.Speed) / v.maxSpeed * 1.4f;
        if (blocked) return;
        if (Input.GetKeyDown(KeyCode.H)) SoundFx.Horn(v.transform.position, v.twoWheeler ? 1.4f : 1f);
        if (Input.GetKeyDown(KeyCode.F) && Mathf.Abs(v.Speed) < 6f) ExitVehicle();
        // Scare people in the vehicle's path.
        if (Mathf.Abs(v.Speed) > 5f)
            foreach (Pedestrian p in Pedestrian.All)
                if (Vector3.Distance(p.transform.position, v.transform.position + v.transform.forward * 6f) < 4f) p.Scare(v.transform.position);
        focus = null;
    }

    /// <summary>Teleport (respawn, mission restart).</summary>
    public void Teleport(Vector3 pos, Quaternion rot)
    {
        if (InVehicle) ExitVehicle();
        rig.GetUp();
        cc.enabled = false;
        transform.SetPositionAndRotation(pos, rot);
        cc.enabled = true;
        velocity = Vector3.zero;
    }
}
