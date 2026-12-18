using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wanted level (0-3 stars). Crimes raise it; police on foot and in jeeps hunt the player;
/// staying out of sight long enough lowers it; getting caught means BUSTED.
/// </summary>
public class WantedSystem : MonoBehaviour
{
    public static WantedSystem Instance;
    public int Stars { get; private set; }
    public bool Seen { get; private set; }
    public float EvadeProgress { get; private set; }   // 0..1 while hiding

    public readonly List<PoliceOfficer> officers = new List<PoliceOfficer>();
    public readonly List<PoliceDriver> jeeps = new List<PoliceDriver>();
    private float unseenTimer, spawnTimer, busting, lastEscalation = -10f;
    private System.Random rng = new System.Random(5);
    private Transform unitsRoot;

    private void Awake()
    {
        Instance = this;
        unitsRoot = new GameObject("Police units").transform;
    }

    public void ReportCrime(int stars, string reason)
    {
        if (GameManager.Instance != null && GameManager.Instance.Busted) return;
        int before = Stars;
        // A crime sets at least its own level; another crime while wanted adds a star (at most every 3 s).
        bool canEscalate = Time.time - lastEscalation > 3f;
        Stars = Mathf.Clamp(Mathf.Max(stars, Stars + (Stars > 0 && canEscalate ? 1 : 0)), 0, 3);
        if (Stars != before) lastEscalation = Time.time;
        unseenTimer = 0f;
        if (Stars != before) Hud.Instance?.Toast("WANTED: " + reason, new Color(1f, 0.35f, 0.3f));
        spawnTimer = 0f;
    }

    public void Clear()
    {
        Stars = 0; unseenTimer = 0; EvadeProgress = 0; busting = 0;
        foreach (var o in officers) if (o != null) Destroy(o.gameObject);
        foreach (var j in jeeps) if (j != null) Destroy(j.gameObject);
        officers.Clear(); jeeps.Clear();
    }

    private void Update()
    {
        officers.RemoveAll(o => o == null);
        jeeps.RemoveAll(j => j == null);
        var player = PlayerController.Instance;
        if (player == null) return;

        if (Stars == 0)
        {
            // Units that are still around walk/drive off and disappear.
            if (officers.Count > 0 || jeeps.Count > 0) Clear();
            return;
        }

        // Keep enough units on the hunt.
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = 2.5f;
            int wantFoot = Mathf.Min(5, Stars * 2), wantJeeps = Stars >= 2 ? Stars - 1 : 0;
            if (player.InVehicle) { wantJeeps = Mathf.Max(wantJeeps, 1); wantFoot = Mathf.Min(wantFoot, 2); }
            if (officers.Count < wantFoot) SpawnOfficer(SpawnPoint(player.Position, 35f, 60f));
            else if (jeeps.Count < wantJeeps) SpawnJeep(SpawnPoint(player.Position, 55f, 90f));
        }

        // Line of sight.
        Seen = false;
        Vector3 eye = player.Position + Vector3.up * 1.5f;
        foreach (var o in officers)
            if (!o.Down && Visible(o.transform.position + Vector3.up * 1.6f, eye, 40f)) { Seen = true; break; }
        if (!Seen)
            foreach (var j in jeeps)
                if (Visible(j.transform.position + Vector3.up * 1.8f, eye, 50f)) { Seen = true; break; }

        float needed = 8f + Stars * 3f;
        if (Seen) unseenTimer = 0f; else unseenTimer += Time.deltaTime;
        EvadeProgress = Mathf.Clamp01(unseenTimer / needed);
        if (unseenTimer > needed)
        {
            Stars--; unseenTimer = 0f;
            Hud.Instance?.Toast(Stars == 0 ? "You lost the police." : "The police are losing your trail...", new Color(0.6f, 0.9f, 1f));
            SoundFx.UiPickup();
        }

        // Arrest checks.
        bool catching = false;
        foreach (var o in officers)
            if (o.CanArrest(player)) { catching = true; break; }
        foreach (var j in jeeps)
            if (j.Boxing(player)) { catching = true; break; }
        busting = catching ? busting + Time.deltaTime : Mathf.Max(0f, busting - Time.deltaTime * 2f);
        if (busting > 1.3f) { busting = 0; GameManager.Instance?.OnBusted(); }
    }

    public float BustProgress => Mathf.Clamp01(busting / 1.3f);

    private static bool Visible(Vector3 from, Vector3 to, float range)
    {
        Vector3 d = to - from;
        if (d.magnitude > range) return false;
        foreach (RaycastHit h in Physics.RaycastAll(from, d.normalized, d.magnitude - 0.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.collider.GetComponentInParent<PoliceOfficer>() != null || h.collider.GetComponentInParent<PoliceDriver>() != null) continue;
            if (h.collider.GetComponentInParent<Vehicle>() != null || h.collider.GetComponentInParent<Pedestrian>() != null) continue;
            return false; // a building is in the way
        }
        return true;
    }

    private Vector3 SpawnPoint(Vector3 near, float min, float max)
    {
        var lanes = CityMap.Lanes;
        Vector3 best = near + Vector3.forward * max;
        float bestScore = float.MaxValue;
        for (int i = 0; i < 25; i++)
        {
            var lane = lanes[rng.Next(lanes.Count)];
            Vector3 p = lane.Point((float)rng.NextDouble() * lane.length);
            float d = Vector3.Distance(p, near);
            if (d < min || d > max) continue;
            Vector3 toP = (p - (Camera.main != null ? Camera.main.transform.position : near)).normalized;
            float inView = Camera.main != null ? Vector3.Dot(Camera.main.transform.forward, toP) : 0f;
            float score = inView + (float)rng.NextDouble() * 0.3f;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    public PoliceOfficer SpawnOfficer(Vector3 pos)
    {
        var o = PoliceOfficer.Create(unitsRoot, pos);
        officers.Add(o);
        return o;
    }

    private void SpawnJeep(Vector3 pos)
    {
        var lane = NearestLane(pos);
        Quaternion rot = lane != null ? Quaternion.LookRotation(lane.dir) : Quaternion.identity;
        Vehicle v = VehicleFactory.Create(VehicleKind.PoliceJeep, pos + Vector3.up * 0.05f, rot, rng, unitsRoot);
        VehicleFactory.AddDriver(v, HumanStyle.Police());
        jeeps.Add(v.gameObject.AddComponent<PoliceDriver>());
    }

    private static CityMap.Lane NearestLane(Vector3 p)
    {
        CityMap.Lane best = null; float bd = float.MaxValue;
        foreach (var l in CityMap.Lanes)
        {
            float t = Mathf.Clamp(Vector3.Dot(p - l.start, l.dir), 0, l.length);
            float d = Vector3.Distance(l.Point(t), p);
            if (d < bd) { bd = d; best = l; }
        }
        return best;
    }
}
