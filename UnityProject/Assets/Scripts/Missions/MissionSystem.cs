using System.Collections.Generic;
using UnityEngine;

/// <summary>Base class for a story mission. Logic lives in code; dialogue and rewards in game-data.json.</summary>
public abstract class Mission
{
    public MissionData data;
    public string Objective = "";
    public Vector3? Blip;
    public float? TimeLeft;
    public int? RewardOverride;
    public bool Finished;
    protected MissionSystem system;
    protected readonly List<GameObject> spawned = new List<GameObject>();

    public abstract Vector3 StartPoint { get; }
    public abstract string StartPrompt { get; }
    public virtual string MarkerHint => "Go to the yellow marker.";

    public void Init(MissionSystem s, MissionData d) { system = s; data = d; }
    public abstract void Begin();
    public virtual void Tick() { }
    public virtual void OnItemBought(string npcId, string itemId) { }
    public virtual void OnPlayerEnteredVehicle(Vehicle v) { }

    public virtual void Cleanup()
    {
        foreach (GameObject g in spawned) if (g != null) Object.Destroy(g);
        spawned.Clear();
    }

    protected T Track<T>(T c) where T : Component { if (c != null) spawned.Add(c.gameObject); return c; }
    protected GameObject Track(GameObject g) { spawned.Add(g); return g; }

    protected void Complete() { if (!Finished) { Finished = true; system.CompleteActive(); } }
    protected void Fail(string reason) { if (!Finished) system.FailActive(reason); }

    protected static PlayerController Player => PlayerController.Instance;
    protected static GameManager Game => GameManager.Instance;
    protected static Hud Hud => Hud.Instance;
    protected DialogueLine Extra(int i) => data.extra != null && i < data.extra.Count ? data.extra[i] : new DialogueLine { speaker = "", english = "" };
}

/// <summary>Runs the chapter: shows the next mission marker, starts, completes, fails and retries missions.</summary>
public class MissionSystem : MonoBehaviour
{
    public static MissionSystem Instance;
    public Mission Active { get; private set; }
    private readonly List<Mission> chapter = new List<Mission>();
    private Beacon marker;
    private Mission lastFailed;
    private float retryHintUntil;

    public MissionData NextMission => Active == null && Index < chapter.Count ? chapter[Index].data : null;
    public Vector3? NextMarker => Active == null && Index < chapter.Count ? chapter[Index].StartPoint : (Vector3?)null;
    public string NextHint => Index < chapter.Count ? chapter[Index].MarkerHint : "";
    private int Index => GameManager.Instance != null ? GameManager.Instance.missionsCompleted : 0;

    private void Awake() => Instance = this;

    private void Start()
    {
        Add(new MilkRunMission(), "milk_run");
        Add(new ChainSnatcherMission(), "chain_snatcher");
        Add(new JaguParcelMission(), "jagu_parcel");
        Add(new MamuStationMission(), "mamu_station");
        RefreshMarker();
    }

    private void Add(Mission m, string id)
    {
        MissionData d = GameData.Mission(id) ?? new MissionData { id = id, title = id };
        m.Init(this, d);
        chapter.Add(m);
    }

    private void RefreshMarker()
    {
        if (marker != null) Destroy(marker.gameObject);
        if (Active != null || Index >= chapter.Count) return;
        Mission next = chapter[Index];
        marker = Beacon.Create(next.StartPoint, new Color(1f, 0.82f, 0.1f));
        var i = marker.gameObject.AddComponent<Interactable>();
        i.prompt = next.StartPrompt; i.radius = 3f;
        i.available = () => WantedSystem.Instance == null || WantedSystem.Instance.Stars == 0;
        i.onInteract = () => StartMission(next);
    }

    private void StartMission(Mission m)
    {
        if (Active != null) return;
        if (marker != null) Destroy(marker.gameObject);
        Active = m; m.Finished = false; m.TimeLeft = null; m.Blip = null; m.RewardOverride = null;
        lastFailed = null;
        Hud.Instance?.Banner(m.data.title, new Color(1f, 0.82f, 0.2f), 2.5f);
        m.Begin();
    }

    private void Update()
    {
        if (Active != null)
        {
            if (Active.TimeLeft.HasValue && !(GameManager.Instance?.InputBlocked ?? false))
            {
                Active.TimeLeft -= Time.deltaTime;
                if (Active.TimeLeft <= 0f) { FailActive("You ran out of time."); return; }
            }
            Active.Tick();
        }
        else if (lastFailed != null && Time.time < retryHintUntil && Input.GetKeyDown(KeyCode.R) && !(GameManager.Instance?.InputBlocked ?? true))
        {
            Mission m = lastFailed;
            PlayerController.Instance.Teleport(m.StartPoint + new Vector3(1.5f, 0.1f, 1.5f), Quaternion.identity);
            WantedSystem.Instance?.Clear();
            StartMission(m);
        }
    }

    public void CompleteActive()
    {
        Mission m = Active;
        if (m == null) return;
        m.Cleanup();
        Active = null;
        GameManager.Instance.missionsCompleted++;
        int reward = m.RewardOverride ?? m.data.reward;
        if (reward > 0) GameManager.Instance.AddCash(reward, "Mission reward");
        Hud.Instance?.Banner("MISSION PASSED", new Color(1f, 0.82f, 0.2f), 4f);
        SoundFx.UiSuccess();
        if (GameManager.Instance.missionsCompleted >= chapter.Count)
            Hud.Instance?.Toast("CHAPTER 1 COMPLETE. More of Bhubaneswar, Cuttack and Puri is coming.", new Color(1f, 0.85f, 0.4f), 8f);
        GameManager.Instance.Save();
        RefreshMarker();
    }

    public void FailActive(string reason)
    {
        Mission m = Active;
        if (m == null) return;
        m.Finished = true;
        m.Cleanup();
        Active = null;
        lastFailed = m;
        // Mission items don't survive a failed attempt.
        GameManager.Instance.TakeItem("parcel");
        GameManager.Instance.TakeItem("gold_chain");
        retryHintUntil = Time.time + 20f;
        Hud.Instance?.Banner("MISSION FAILED", new Color(1f, 0.3f, 0.25f), 3.5f);
        Hud.Instance?.Toast(reason + "  Press R to retry, or go back to the marker.", new Color(1f, 0.6f, 0.5f), 8f);
        SoundFx.UiFail();
        RefreshMarker();
    }

    public void OnItemBought(string npcId, string itemId) => Active?.OnItemBought(npcId, itemId);
    public void OnPlayerEnteredVehicle(Vehicle v) => Active?.OnPlayerEnteredVehicle(v);
}
