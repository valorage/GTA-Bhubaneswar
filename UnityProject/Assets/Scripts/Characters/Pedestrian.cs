using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A walking local: strolls along footpaths, stops to chat, panics and runs when attacked
/// or when the player gets violent nearby, and can be knocked down.
/// </summary>
public class Pedestrian : MonoBehaviour
{
    public static readonly List<Pedestrian> All = new List<Pedestrian>();

    public HumanoidRig rig;
    public bool stationary;          // vendors, shopkeepers, mission NPCs
    public bool important;           // mission NPCs: no knockdown crimes / no despawn
    private CityMap.Walkway path;
    private float along, pathLength, dir = 1f, speed, pause;
    private float panic, downTimer;
    private Vector3 fleeFrom;
    private float lateral;

    public static Pedestrian Spawn(Transform parent, HumanStyle style, Vector3 pos, Quaternion rot, bool stationary, string name = "Pedestrian")
    {
        var rig = HumanoidRig.Create(parent, style, name);
        rig.transform.SetPositionAndRotation(pos, rot);
        var col = rig.gameObject.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 0.9f, 0); col.height = 1.8f; col.radius = 0.3f;
        var rb = rig.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true;
        var p = rig.gameObject.AddComponent<Pedestrian>();
        p.rig = rig; p.stationary = stationary;
        return p;
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public void AssignWalkway(CityMap.Walkway w, float startAlong)
    {
        path = w; pathLength = Vector3.Distance(w.a, w.b); along = startAlong;
        dir = Random.value < 0.5f ? 1f : -1f;
        lateral = Random.Range(-0.8f, 0.8f);
        speed = Random.Range(1.1f, 1.6f);
        transform.position = Point();
    }

    private Vector3 Point()
    {
        Vector3 d = (path.b - path.a).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, d);
        return path.a + d * along + side * lateral;
    }

    private void Update()
    {
        if (rig.knockedDown)
        {
            downTimer -= Time.deltaTime;
            if (downTimer <= 0f) { rig.GetUp(); panic = 6f; fleeFrom = transform.position - transform.forward; GetComponent<Collider>().enabled = true; }
            return;
        }

        if (panic > 0f)
        {
            panic -= Time.deltaTime;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - fleeFrom, Vector3.up).normalized;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            Vector3 next = transform.position + away * 5.5f * Time.deltaTime;
            if (!Physics.Raycast(transform.position + Vector3.up, away, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                transform.position = next;
            else
                fleeFrom = transform.position + Vector3.Cross(Vector3.up, away) * 3f; // veer
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(away), 10f * Time.deltaTime);
            rig.Animate(5.5f);
            if (panic <= 0f && !stationary && path.a != path.b) SnapBackToPath();
            return;
        }

        if (stationary || pathLength <= 0f) { rig.Animate(0f); return; }

        if (pause > 0f) { pause -= Time.deltaTime; rig.Animate(0f); return; }

        // Wait for people/vehicles right in front.
        Vector3 fwd = (path.b - path.a).normalized * dir;
        if (Physics.SphereCast(transform.position + Vector3.up, 0.3f, fwd, out RaycastHit hit, 1.4f, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform) && hit.collider.attachedRigidbody != null)
        {
            lateral = Mathf.Clamp(lateral + (Random.value < 0.5f ? -1f : 1f) * Time.deltaTime * 2f, -1.2f, 1.2f);
            rig.Animate(0.4f);
            return;
        }

        along += dir * speed * Time.deltaTime;
        if (along < 0f || along > pathLength)
        {
            along = Mathf.Clamp(along, 0f, pathLength); dir = -dir;
            pause = Random.Range(0.5f, 3f);
        }
        else if (Random.value < 0.0008f) pause = Random.Range(2f, 6f); // stop to look around / chat
        transform.position = Point();
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd), 6f * Time.deltaTime);
        rig.Animate(speed);
    }

    private void SnapBackToPath()
    {
        Vector3 d = (path.b - path.a).normalized;
        along = Mathf.Clamp(Vector3.Dot(transform.position - path.a, d), 0, pathLength);
        Vector3 target = Point();
        if (Vector3.Distance(target, transform.position) > 6f) { path = default; pathLength = 0; stationary = true; } // stays where it ran to
    }

    public void Scare(Vector3 from)
    {
        if (rig.knockedDown) return;
        panic = Random.Range(4f, 8f);
        fleeFrom = from;
    }

    /// <summary>Hit by the player (punch or vehicle).</summary>
    public void HitBy(Vector3 from, bool vehicle)
    {
        if (rig.knockedDown) return;
        rig.KnockDown(transform.position - from);
        GetComponent<Collider>().enabled = false;
        downTimer = vehicle ? 8f : 4f;
        SoundFx.Punch(transform.position);
        foreach (Pedestrian p in All)
            if (p != this && Vector3.Distance(p.transform.position, transform.position) < 18f) p.Scare(from);
        if (!important || vehicle)
            WantedSystem.Instance?.ReportCrime(1, vehicle ? "You hit a pedestrian" : "You assaulted someone");
    }

    // ---------- Population ----------
    public static void Populate(Transform parent, int count)
    {
        var rng = new System.Random(99);
        var walkways = CityMap.Walkways;
        for (int i = 0; i < count; i++)
        {
            var w = walkways[rng.Next(walkways.Count)];
            float len = Vector3.Distance(w.a, w.b);
            var p = Spawn(parent, HumanStyle.Random(rng), w.a, Quaternion.identity, false);
            p.AssignWalkway(w, (float)rng.NextDouble() * len);
        }
        // Groups chatting at the square and the station.
        Vector3[] groups = { new Vector3(-14, 0, 13), new Vector3(15f, 0, -10f), new Vector3(-165, 0, 8), new Vector3(-162, 0, -10), new Vector3(30, 0, 13) };
        foreach (Vector3 g in groups)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f;
                Vector3 pos = g + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.9f;
                Spawn(parent, HumanStyle.Random(rng), pos, Quaternion.LookRotation(g - pos), true);
            }
        }
    }
}
