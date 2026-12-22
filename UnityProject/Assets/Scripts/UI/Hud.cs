using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// On-screen interface: minimap, full map (M), clock and cash, wanted stars, mission objective
/// and timer, subtitles (Odia + English), toasts, banners, dialogue and choices, help (F1).
/// </summary>
public class Hud : MonoBehaviour
{
    public static Hud Instance;
    public bool Blocking => dialogue != null || choice != null || fullMap;

    private Texture2D mapTex, starTex, arrowTex, dotTex;
    private static readonly Dictionary<Color, Texture2D> solids = new Dictionary<Color, Texture2D>();

    private class Toasty { public string text; public Color color; public float until; }
    private readonly List<Toasty> toasts = new List<Toasty>();
    private string subSpeaker, subOdia, subEnglish; private float subUntil;
    private string banner; private Color bannerColor; private float bannerUntil;
    private string areaName = ""; private float areaUntil;
    private bool fullMap, help = true;
    private float helpUntil = 14f;

    // Dialogue sequence
    private List<DialogueLine> dialogue; private int dialogueIndex; private Action dialogueDone; private float lineStart;
    // Choice
    private string choice; private string[] choiceOptions; private Action<int> choiceDone;

    private void Awake() => Instance = this;

    public static Texture2D Solid(Color c)
    {
        if (solids.TryGetValue(c, out Texture2D t) && t != null) return t;
        t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
        t.SetPixel(0, 0, c); t.Apply();
        solids[c] = t;
        return t;
    }

    private void Start()
    {
        BuildMapTexture();
        starTex = Shape(32, (x, y) =>
        {
            float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Cos(Mathf.Repeat(a + Mathf.PI / 2, 2 * Mathf.PI / 5) - Mathf.PI / 5);
            return r < 0.42f / k * 0.55f + 0.18f;
        });
        arrowTex = Shape(32, (x, y) => y > -0.45f && Mathf.Abs(x) < (0.45f - y) * 0.55f && !(y < -0.2f && Mathf.Abs(x) < (-0.2f - y) * 1.2f));
        dotTex = Shape(16, (x, y) => x * x + y * y < 0.2f);
    }

    private static Texture2D Shape(int size, Func<float, float, bool> inside)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 4x supersampling for smooth edges
                float cov = 0;
                for (int s = 0; s < 4; s++)
                {
                    float fx = (x + 0.25f + 0.5f * (s % 2)) / size - 0.5f, fy = (y + 0.25f + 0.5f * (s / 2)) / size - 0.5f;
                    if (inside(fx, -fy * -1f)) cov += 0.25f;
                }
                t.SetPixel(x, y, new Color(1, 1, 1, cov));
            }
        t.Apply();
        return t;
    }

    private void BuildMapTexture()
    {
        const int size = 512;
        mapTex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[size * size];
        Color bg = new Color(0.2f, 0.27f, 0.18f, 1f);
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        foreach (var r in CityBuilder.MapRects)
        {
            int x0 = Mathf.Clamp((int)(r.rect.xMin + 256), 0, size - 1), x1 = Mathf.Clamp((int)(r.rect.xMax + 256), 0, size - 1);
            int y0 = Mathf.Clamp((int)(r.rect.yMin + 256), 0, size - 1), y1 = Mathf.Clamp((int)(r.rect.yMax + 256), 0, size - 1);
            Color c = r.color; c.a = 1f;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) px[y * size + x] = c;
        }
        mapTex.SetPixels(px); mapTex.Apply();
    }

    // ---------- API ----------
    public void Toast(string text, Color? color = null, float seconds = 4f)
    {
        toasts.Add(new Toasty { text = text, color = color ?? Color.white, until = Time.time + seconds });
        if (toasts.Count > 5) toasts.RemoveAt(0);
    }

    public void Subtitle(string speaker, string odiaRoman, string english, float seconds)
    {
        subSpeaker = speaker; subOdia = odiaRoman; subEnglish = english; subUntil = Time.time + seconds;
    }

    public void Banner(string text, Color color, float seconds = 3f) { banner = text; bannerColor = color; bannerUntil = Time.time + seconds; }

    public void Shake(float amount) => FindFirstObjectByType<ThirdPersonCamera>()?.Shake(amount);

    public void PlayDialogue(List<DialogueLine> lines, Action done)
    {
        if (lines == null || lines.Count == 0) { done?.Invoke(); return; }
        dialogue = lines; dialogueIndex = 0; dialogueDone = done; lineStart = Time.time;
    }

    public void Choose(string question, string[] options, Action<int> done)
    {
        choice = question; choiceOptions = options; choiceDone = done;
    }

    private void Update()
    {
        if (dialogue != null)
        {
            bool skip = Time.time - lineStart > 0.35f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0));
            if (skip || Time.time - lineStart > 9f)
            {
                dialogueIndex++; lineStart = Time.time;
                if (dialogueIndex >= dialogue.Count) { var d = dialogueDone; dialogue = null; d?.Invoke(); }
            }
        }
        if (choice != null)
            for (int i = 0; i < choiceOptions.Length && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { var cb = choiceDone; choice = null; cb?.Invoke(i); break; }

        if (Input.GetKeyDown(KeyCode.M) && !(ChatWindow.Instance?.IsOpen ?? false)) fullMap = !fullMap;
        if (Input.GetKeyDown(KeyCode.F1)) { help = !help; helpUntil = float.MaxValue; }
        if (help && Time.time > helpUntil) help = false;

        var player = PlayerController.Instance;
        if (player != null)
        {
            string a = CityMap.AreaName(player.Position);
            if (a != areaName) { areaName = a; areaUntil = Time.time + 4f; }
        }
    }

    // ---------- Drawing ----------
    private GUIStyle Style(int size, Color color, FontStyle fs = FontStyle.Normal, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false)
    {
        float s = Screen.height / 1080f;
        return new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, (int)(size * s)), fontStyle = fs, alignment = anchor, wordWrap = wrap, normal = { textColor = color }, richText = true };
    }

    private static void Shadowed(Rect r, string text, GUIStyle st)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
        st.normal.textColor = c;
        GUI.Label(r, text, st);
    }

    private void OnGUI()
    {
        float s = Screen.height / 1080f;
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        if (gm == null || player == null) return;

        // Top right: clock, cash, wanted stars.
        Shadowed(new Rect(Screen.width - 420 * s, 18 * s, 400 * s, 40 * s), gm.ClockText, Style(30, Color.white, FontStyle.Bold, TextAnchor.UpperRight));
        Shadowed(new Rect(Screen.width - 420 * s, 56 * s, 400 * s, 40 * s), "Rs " + gm.Cash, Style(30, new Color(0.45f, 0.95f, 0.45f), FontStyle.Bold, TextAnchor.UpperRight));
        var wanted = WantedSystem.Instance;
        if (wanted != null)
        {
            for (int i = 0; i < 3; i++)
            {
                bool lit = i < wanted.Stars;
                bool flash = lit && wanted.Seen && (int)(Time.time * 4) % 2 == 0;
                GUI.color = lit ? (flash ? new Color(0.6f, 0.8f, 1f) : Color.white) : new Color(1, 1, 1, 0.18f);
                GUI.DrawTexture(new Rect(Screen.width - (60 + i * 44) * s, 100 * s, 38 * s, 38 * s), starTex);
            }
            GUI.color = Color.white;
            if (wanted.Stars > 0 && !wanted.Seen)
                Shadowed(new Rect(Screen.width - 420 * s, 140 * s, 400 * s, 30 * s), "Hiding... " + (int)(wanted.EvadeProgress * 100) + "%", Style(18, new Color(0.7f, 0.85f, 1f), FontStyle.Bold, TextAnchor.UpperRight));
            if (wanted.BustProgress > 0.05f)
            {
                Rect bar = new Rect(Screen.width / 2 - 150 * s, Screen.height * 0.62f, 300 * s, 14 * s);
                GUI.DrawTexture(bar, Solid(new Color(0, 0, 0, 0.6f)));
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * wanted.BustProgress, bar.height), Solid(new Color(0.3f, 0.5f, 1f)));
                Shadowed(new Rect(bar.x, bar.y - 30 * s, bar.width, 28 * s), "GETTING ARRESTED", Style(18, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter));
            }
        }

        // Top left: mission.
        var ms = MissionSystem.Instance;
        if (ms != null)
        {
            string title, objective;
            if (ms.Active != null) { title = ms.Active.data.title; objective = ms.Active.Objective; }
            else { title = ms.NextMission != null ? "Next: " + ms.NextMission.title : "Free roam"; objective = ms.NextMission != null ? ms.NextHint : "Chapter 1 complete. Explore Master Canteen, talk to people, cause trouble (or don't)."; }
            GUI.DrawTexture(new Rect(14 * s, 14 * s, 470 * s, 92 * s), Solid(new Color(0, 0, 0, 0.45f)));
            Shadowed(new Rect(26 * s, 18 * s, 450 * s, 34 * s), title, Style(24, new Color(1f, 0.8f, 0.3f), FontStyle.Bold));
            Shadowed(new Rect(26 * s, 50 * s, 450 * s, 60 * s), objective, Style(17, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true));
            if (ms.Active != null && ms.Active.TimeLeft.HasValue)
            {
                float t = Mathf.Max(0, ms.Active.TimeLeft.Value);
                Shadowed(new Rect(Screen.width / 2 - 100 * s, 18 * s, 200 * s, 40 * s), $"{(int)t / 60}:{(int)t % 60:00}", Style(34, t < 20 ? new Color(1f, 0.4f, 0.3f) : Color.white, FontStyle.Bold, TextAnchor.UpperCenter));
            }
        }

        DrawMinimap(s, player, ms);
        if (Time.time < areaUntil)
            Shadowed(new Rect(Screen.width - 620 * s, Screen.height - 90 * s, 600 * s, 50 * s), areaName, Style(30, new Color(1f, 1f, 1f, Mathf.Clamp01(areaUntil - Time.time)), FontStyle.BoldAndItalic, TextAnchor.LowerRight));

        // Toasts.
        toasts.RemoveAll(t => Time.time > t.until);
        float ty = 180 * s;
        foreach (var t in toasts)
        {
            var st = Style(20, t.color, FontStyle.Bold, TextAnchor.UpperCenter, true);
            Shadowed(new Rect(Screen.width / 2 - 450 * s, ty, 900 * s, 32 * s), t.text, st);
            ty += 32 * s;
        }

        // Interaction prompt.
        if (player.focus != null && !Blocking && !(ChatWindow.Instance?.IsOpen ?? false))
        {
            Rect r = new Rect(Screen.width / 2 - 220 * s, Screen.height * 0.7f, 440 * s, 44 * s);
            GUI.DrawTexture(r, Solid(new Color(0, 0, 0, 0.55f)));
            Shadowed(r, "[E]  " + player.focus.prompt, Style(22, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter));
        }

        // Dialogue or subtitles.
        if (dialogue != null && dialogueIndex < dialogue.Count)
        {
            var line = dialogue[dialogueIndex];
            DrawSubtitle(s, line.speaker, line.odiaRoman, line.english, "[E] next");
        }
        else if (Time.time < subUntil && !(ChatWindow.Instance?.IsOpen ?? false))
            DrawSubtitle(s, subSpeaker, subOdia, subEnglish, null);

        if (choice != null)
        {
            float h = (110 + choiceOptions.Length * 46) * s;
            Rect r = new Rect(Screen.width / 2 - 360 * s, Screen.height / 2 - h / 2, 720 * s, h);
            GUI.DrawTexture(r, Solid(new Color(0.05f, 0.06f, 0.08f, 0.92f)));
            Shadowed(new Rect(r.x + 20 * s, r.y + 16 * s, r.width - 40 * s, 60 * s), choice, Style(22, new Color(1f, 0.8f, 0.3f), FontStyle.Bold, TextAnchor.UpperLeft, true));
            for (int i = 0; i < choiceOptions.Length; i++)
            {
                if (GUI.Button(new Rect(r.x + 20 * s, r.y + (80 + i * 46) * s, r.width - 40 * s, 38 * s), (i + 1) + ".  " + choiceOptions[i], new GUIStyle(GUI.skin.button) { fontSize = (int)(18 * s), alignment = TextAnchor.MiddleLeft }))
                { var cb = choiceDone; choice = null; cb?.Invoke(i); break; }
            }
        }

        if (Time.time < bannerUntil)
        {
            var st = Style(84, bannerColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            Shadowed(new Rect(0, Screen.height * 0.3f, Screen.width, 120 * s), banner, st);
        }

        if (fullMap) DrawFullMap(s, player, ms);
        if (help) DrawHelp(s);
        else Shadowed(new Rect(14 * s, Screen.height - 34 * s, 400 * s, 30 * s), "F1: controls", Style(14, new Color(1, 1, 1, 0.6f)));
    }

    private void DrawSubtitle(float s, string speaker, string odia, string english, string hint)
    {
        Rect r = new Rect(Screen.width / 2 - 520 * s, Screen.height - 230 * s, 1040 * s, 150 * s);
        GUI.DrawTexture(r, Solid(new Color(0, 0, 0, 0.5f)));
        Shadowed(new Rect(r.x + 20 * s, r.y + 10 * s, r.width - 40 * s, 30 * s), speaker, Style(20, new Color(1f, 0.75f, 0.3f), FontStyle.Bold));
        if (!string.IsNullOrEmpty(odia))
            Shadowed(new Rect(r.x + 20 * s, r.y + 40 * s, r.width - 40 * s, 50 * s), odia, Style(21, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true));
        Shadowed(new Rect(r.x + 20 * s, r.y + 92 * s, r.width - 40 * s, 50 * s), english, Style(19, new Color(1f, 0.93f, 0.55f), FontStyle.Italic, TextAnchor.UpperLeft, true));
        if (hint != null) Shadowed(new Rect(r.x, r.yMax - 26 * s, r.width - 16 * s, 24 * s), hint, Style(14, new Color(1, 1, 1, 0.6f), FontStyle.Normal, TextAnchor.LowerRight));
    }

    private Vector2 MapPoint(Vector3 world, Rect area, Vector3 center, float metres)
    {
        float k = area.width / metres;
        return new Vector2(area.center.x + (world.x - center.x) * k, area.center.y - (world.z - center.z) * k);
    }

    private void DrawMinimap(float s, PlayerController player, MissionSystem ms)
    {
        Rect area = new Rect(24 * s, Screen.height - 300 * s, 270 * s, 270 * s);
        const float metres = 150f;
        Vector3 c = player.Position;
        GUI.DrawTexture(new Rect(area.x - 4 * s, area.y - 4 * s, area.width + 8 * s, area.height + 8 * s), Solid(new Color(0, 0, 0, 0.75f)));
        Rect uv = new Rect((c.x + 256 - metres / 2) / 512f, (c.z + 256 - metres / 2) / 512f, metres / 512f, metres / 512f);
        GUI.DrawTextureWithTexCoords(area, mapTex, uv);
        DrawBlips(area, c, metres, ms, true, s);
        DrawPlayerArrow(area.center, player, 26 * s);
        Shadowed(new Rect(area.x + area.width / 2 - 10 * s, area.y + 2 * s, 20 * s, 20 * s), "N", Style(14, Color.white, FontStyle.Bold, TextAnchor.UpperCenter));
    }

    private void DrawBlips(Rect area, Vector3 center, float metres, MissionSystem ms, bool clamp, float s)
    {
        void Blip(Vector3 w, Color col, float size)
        {
            Vector2 p = MapPoint(w, area, center, metres);
            if (clamp) { p.x = Mathf.Clamp(p.x, area.xMin + 6 * s, area.xMax - 6 * s); p.y = Mathf.Clamp(p.y, area.yMin + 6 * s, area.yMax - 6 * s); }
            else if (!area.Contains(p)) return;
            GUI.color = Color.black; GUI.DrawTexture(new Rect(p.x - size / 2 - 2, p.y - size / 2 - 2, size + 4, size + 4), dotTex);
            GUI.color = col; GUI.DrawTexture(new Rect(p.x - size / 2, p.y - size / 2, size, size), dotTex);
            GUI.color = Color.white;
        }
        if (WantedSystem.Instance != null)
        {
            foreach (var o in WantedSystem.Instance.officers) if (o != null) Blip(o.transform.position, (int)(Time.time * 4) % 2 == 0 ? Color.red : new Color(0.3f, 0.5f, 1f), 9 * s);
            foreach (var j in WantedSystem.Instance.jeeps) if (j != null) Blip(j.transform.position, (int)(Time.time * 4) % 2 == 0 ? new Color(0.3f, 0.5f, 1f) : Color.red, 12 * s);
        }
        if (ms != null)
        {
            if (ms.Active != null && ms.Active.Blip.HasValue) Blip(ms.Active.Blip.Value, new Color(1f, 0.85f, 0.1f), 16 * s);
            else if (ms.Active == null && ms.NextMarker.HasValue) Blip(ms.NextMarker.Value, new Color(1f, 0.85f, 0.1f), 16 * s);
        }
        Blip(CityMap.PlayerSpawn, new Color(0.3f, 1f, 0.4f), 11 * s);           // home
        Blip(CityMap.ShopCounterFront, new Color(1f, 0.4f, 0.3f), 10 * s);      // shop
    }

    private void DrawPlayerArrow(Vector2 at, PlayerController player, float size)
    {
        float yaw = (player.InVehicle ? player.vehicle.transform : player.transform).eulerAngles.y;
        Matrix4x4 m = GUI.matrix;
        GUIUtility.RotateAroundPivot(yaw, at);
        GUI.color = Color.black; GUI.DrawTexture(new Rect(at.x - size / 2 - 2, at.y - size / 2 - 2, size + 4, size + 4), arrowTex);
        GUI.color = Color.white; GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), arrowTex);
        GUI.matrix = m;
    }

    private void DrawFullMap(float s, PlayerController player, MissionSystem ms)
    {
        float side = Screen.height * 0.86f;
        Rect area = new Rect((Screen.width - side) / 2, (Screen.height - side) / 2, side, side);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Solid(new Color(0, 0, 0, 0.6f)));
        GUI.DrawTexture(area, mapTex);
        DrawBlips(area, Vector3.zero, 512f, ms, false, s);
        DrawPlayerArrow(MapPoint(player.Position, area, Vector3.zero, 512f), player, 22 * s);
        var lab = Style(16, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        void Label(string text, Vector3 w) { Vector2 p = MapPoint(w, area, Vector3.zero, 512f); Shadowed(new Rect(p.x - 150 * s, p.y - 12 * s, 300 * s, 24 * s), text, lab); }
        Label("Railway Station", new Vector3(-195, 0, 70));
        Label("MASTER CANTEEN SQ.", new Vector3(30, 0, 22));
        Label("Janpath", new Vector3(-22, 0, 180));
        Label("Kharavel Nagar", new Vector3(150, 0, 150));
        Label("Unit-3", new Vector3(150, 0, -150));
        Label("Home", CityMap.PlayerSpawn + new Vector3(0, 0, 10));
        Label("Bapi Bhai Store", CityMap.ShopCounterFront + new Vector3(0, 0, 14));
        Label("Rabi Motor Works", new Vector3(160, 0, -122));
        Shadowed(new Rect(area.x, area.yMax + 4 * s, area.width, 30 * s), "M: close map    Yellow: mission    Green: home    Red: Bapi Bhai's store", Style(16, Color.white, FontStyle.Normal, TextAnchor.UpperCenter));
    }

    private void DrawHelp(float s)
    {
        Rect r = new Rect(Screen.width - 430 * s, 190 * s, 410 * s, 410 * s);
        GUI.DrawTexture(r, Solid(new Color(0, 0, 0, 0.6f)));
        string text =
            "<b>CONTROLS</b>  (F1 to hide)\n" +
            "WASD  move / drive\nShift  run   C  walk slowly\nSpace  jump / handbrake\nMouse  look\n" +
            "E  talk / use\nF  get in or out of a vehicle\n(also steals vehicles!)\nLeft click / Q  punch\nH  horn\nM  map\n" +
            "Esc  free the mouse cursor\nR  retry a failed mission\nF9  delete save";
        Shadowed(new Rect(r.x + 18 * s, r.y + 12 * s, r.width - 36 * s, r.height - 24 * s), text, Style(18, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, true));
    }
}
