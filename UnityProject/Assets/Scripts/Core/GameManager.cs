using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Game state: cash, inventory, story flags, clock, save file, busted handling and
/// applying the actions an AI shopkeeper decides on (sell, take dues, call police).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int Cash { get; private set; } = 60;
    public readonly Dictionary<string, int> inventory = new Dictionary<string, int>();
    public readonly HashSet<string> flags = new HashSet<string>();
    public int missionsCompleted;
    public float gameMinutes = 7 * 60 + 20; // 07:20 in the morning
    public float minutesPerSecond = 1f;      // one in-game day = 24 real minutes
    public bool Busted { get; private set; }
    public bool modalOpen;                   // chat window, dialogue choice, full map
    public static bool SavingDisabled;       // set by automated tests so they never touch the player's save

    public Light sun;
    public bool InputBlocked => modalOpen || Busted || (ChatWindow.Instance != null && ChatWindow.Instance.IsOpen) || (Hud.Instance != null && Hud.Instance.Blocking);

    private string SavePath => Path.Combine(Application.persistentDataPath, "master-canteen-save.json");

    [Serializable]
    private class SaveData
    {
        public int cash; public int missionsCompleted; public List<string> flags = new List<string>();
        public List<string> itemIds = new List<string>(); public List<int> itemCounts = new List<int>();
    }

    private void Awake()
    {
        Instance = this;
        Load();
    }

    private void Update()
    {
        gameMinutes = (gameMinutes + Time.deltaTime * minutesPerSecond) % (24 * 60);
        UpdateSky();
        if (Input.GetKeyDown(KeyCode.F9) && !InputBlocked) ResetSave();
    }

    public string ClockText
    {
        get
        {
            int m = (int)gameMinutes;
            int h = m / 60, mm = m % 60;
            return $"{(h % 12 == 0 ? 12 : h % 12)}:{mm:00} {(h < 12 ? "AM" : "PM")}";
        }
    }

    // ---------- Money and items ----------
    public void AddCash(int amount, string reason = null)
    {
        Cash = Mathf.Max(0, Cash + amount);
        if (reason != null) Hud.Instance?.Toast((amount >= 0 ? "+Rs " : "-Rs ") + Mathf.Abs(amount) + "  " + reason, amount >= 0 ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.8f, 0.5f));
    }

    public bool TrySpend(int amount)
    {
        if (amount > Cash) return false;
        Cash -= amount;
        return true;
    }

    public void AddItem(string id, int qty = 1)
    {
        inventory.TryGetValue(id, out int have);
        inventory[id] = have + qty;
    }

    public bool HasItem(string id) => inventory.TryGetValue(id, out int n) && n > 0;

    public bool TakeItem(string id)
    {
        if (!HasItem(id)) return false;
        inventory[id]--;
        if (inventory[id] <= 0) inventory.Remove(id);
        return true;
    }

    public List<string> InventoryList()
    {
        var list = new List<string>();
        foreach (var kv in inventory) list.Add(kv.Value + "x " + kv.Key);
        return list;
    }

    /// <summary>Carry out what the AI shopkeeper decided. Every action is checked against the real game state.</summary>
    public string ApplyNpcAction(AiNpc npc, NpcAction a)
    {
        if (a == null || string.IsNullOrEmpty(a.type)) return null;
        switch (a.type.ToUpperInvariant())
        {
            case "SELL":
            {
                ShopItem item = npc.data?.items.Find(i => i.id == a.itemId);
                if (item == null) return null;
                int qty = Mathf.Clamp(a.quantity <= 0 ? 1 : a.quantity, 1, 5);
                // The shopkeeper may round down or give a small discount, never more than 20%.
                int total = item.price * qty;
                int charged = a.amount > 0 ? Mathf.Clamp(a.amount, Mathf.CeilToInt(total * 0.8f), total) : total;
                if (item.stock < qty) return "Out of stock: " + item.name;
                if (!TrySpend(charged)) return "Not enough cash for " + item.name;
                item.stock -= qty;
                AddItem(item.id, qty);
                SoundFx.UiPickup();
                MissionSystem.Instance?.OnItemBought(npc.npcId, item.id);
                return $"Bought {qty}x {item.name}  (-Rs {charged})";
            }
            case "PAY_DUES":
            {
                if (npc.npcId != "bapi_bhai" || !flags.Contains("dues_owed")) return null;
                const int dues = 40;
                if (!TrySpend(dues)) return "Not enough cash to clear the Rs 40 dues";
                flags.Remove("dues_owed"); flags.Add("dues_paid");
                SoundFx.UiPickup();
                return "Paid the family's dues  (-Rs 40)";
            }
            case "CALL_POLICE":
                WantedSystem.Instance?.ReportCrime(1, npc.displayName + " called the police on you");
                return "The police have been called!";
            default:
                return null;
        }
    }

    public NpcContext BuildContext(AiNpc npc)
    {
        var ctx = new NpcContext
        {
            cash = Cash, gameTime = ClockText,
            wantedStars = WantedSystem.Instance != null ? WantedSystem.Instance.Stars : 0,
            activeMission = MissionSystem.Instance != null && MissionSystem.Instance.Active != null ? MissionSystem.Instance.Active.data.title : "none",
            inventory = InventoryList(),
        };
        ctx.flags.AddRange(flags);
        if (npc.data != null) ctx.shopItems.AddRange(npc.data.items);
        return ctx;
    }

    // ---------- Busted ----------
    public void OnBusted()
    {
        if (Busted) return;
        StartCoroutine(BustedRoutine());
    }

    private IEnumerator BustedRoutine()
    {
        Busted = true;
        SoundFx.UiFail();
        Hud.Instance?.Banner("BUSTED", new Color(0.4f, 0.6f, 1f), 3.5f);
        MissionSystem.Instance?.FailActive("You were arrested.");
        yield return new WaitForSeconds(3.5f);
        int fine = Mathf.Min(Cash, 100);
        Cash -= fine;
        WantedSystem.Instance?.Clear();
        PlayerController.Instance?.Teleport(CityMap.PoliceBoothSpot + new Vector3(3f, 0.1f, -3f), Quaternion.Euler(0, 90, 0));
        Hud.Instance?.Toast(fine > 0 ? $"Released from the police outpost. Fine paid: Rs {fine}" : "Released with a warning.", Color.white);
        Busted = false;
        Save();
    }

    public void OnPlayerEnteredVehicle(Vehicle v) => MissionSystem.Instance?.OnPlayerEnteredVehicle(v);

    // ---------- Day / night ----------
    private void UpdateSky()
    {
        if (sun == null) return;
        float dayT = gameMinutes / (24f * 60f);              // 0 = midnight
        float sunAngle = (dayT - 0.25f) * 360f;              // 6 AM = horizon
        sun.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
        float elevation = Mathf.Sin((dayT - 0.25f) * Mathf.PI * 2f);
        float day = Mathf.Clamp01(elevation * 3f + 0.2f);
        sun.intensity = Mathf.Lerp(0f, 1.15f, day);
        sun.color = Color.Lerp(new Color(1f, 0.6f, 0.35f), new Color(1f, 0.96f, 0.88f), Mathf.Clamp01(elevation * 2.5f));
        // Trilight ambient: blue-ish from the sky, warm bounce from the ground, so shaded sides of
        // buildings and people keep their shape instead of going flat grey.
        float golden = Mathf.Clamp01(1f - Mathf.Abs(elevation) * 3f) * day; // sunrise / sunset tint
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.1f, 0.12f, 0.22f), new Color(0.58f, 0.66f, 0.8f), day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.1f, 0.1f, 0.16f), Color.Lerp(new Color(0.6f, 0.6f, 0.58f), new Color(0.75f, 0.55f, 0.42f), golden), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.06f, 0.05f, 0.06f), new Color(0.42f, 0.36f, 0.3f), day);
        RenderSettings.ambientLight = RenderSettings.ambientEquatorColor;
        Color fog = Color.Lerp(new Color(0.05f, 0.06f, 0.1f), new Color(0.75f, 0.8f, 0.85f), day);
        RenderSettings.fogColor = fog;
        if (Camera.main != null && Camera.main.clearFlags == CameraClearFlags.SolidColor) Camera.main.backgroundColor = fog;
        bool lampsOn = day < 0.45f;
        if (lampsOn != lampsWereOn)
        {
            lampsWereOn = lampsOn;
            Material m = lampsOn ? Build.Mat(new Color(1f, 0.85f, 0.55f), 0.5f, 2.2f) : Build.Mat(new Color(0.95f, 0.9f, 0.75f));
            foreach (Renderer r in CityBuilder.StreetLamps) if (r != null) r.sharedMaterial = m;
            foreach (Light l in nightLights) if (l != null) l.enabled = lampsOn;
        }
    }
    private bool lampsWereOn = true;
    public readonly List<Light> nightLights = new List<Light>();

    // ---------- Save ----------
    public void Save()
    {
        if (SavingDisabled) return;
        var d = new SaveData { cash = Cash, missionsCompleted = missionsCompleted, flags = new List<string>(flags) };
        foreach (var kv in inventory) { d.itemIds.Add(kv.Key); d.itemCounts.Add(kv.Value); }
        try { File.WriteAllText(SavePath, JsonUtility.ToJson(d, true)); }
        catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
    }

    private void Load()
    {
        if (SavingDisabled) return;
        if (!File.Exists(SavePath)) return;
        try
        {
            var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            Cash = d.cash; missionsCompleted = d.missionsCompleted;
            foreach (string f in d.flags) flags.Add(f);
            for (int i = 0; i < d.itemIds.Count && i < d.itemCounts.Count; i++) inventory[d.itemIds[i]] = d.itemCounts[i];
        }
        catch (Exception e) { Debug.LogWarning("Save file unreadable, starting fresh: " + e.Message); }
    }

    private void ResetSave()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        Hud.Instance?.Toast("Save deleted. Restart Play mode for a fresh game.", Color.white);
    }

    private void OnApplicationQuit() => Save();
}
