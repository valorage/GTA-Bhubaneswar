using UnityEngine;

/// <summary>
/// Free-text conversation window. Type anything (English, romanized Odia or Odia);
/// the NPC replies in Odia (shown romanized) with an English subtitle.
/// Quick-buy buttons are a shortcut, not a requirement.
/// </summary>
public class ChatWindow : MonoBehaviour
{
    public static ChatWindow Instance;
    public bool IsOpen => Npc != null;
    public AiNpc Npc { get; private set; }

    private string input = "";
    private bool waiting;
    private Vector2 scroll;
    private bool focusInput, scrollToEnd;
    private GUIStyle box, nameStyle, odiaStyle, englishStyle, playerStyle, noteStyle, hintStyle;

    private void Awake() => Instance = this;

    public void Open(AiNpc npc)
    {
        Npc = npc; input = ""; focusInput = true; scrollToEnd = true;
        if (npc.log.Count == 0)
            npc.log.Add(new AiNpc.ChatEntry { odiaRoman = "(" + npc.displayName + " looks up at you.)", english = "Say hello, ask for something, bargain, chat about the area..." });
    }

    public void Close() { Npc = null; waiting = false; }

    private void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
        else if (PlayerController.Instance != null && Vector3.Distance(PlayerController.Instance.transform.position, Npc.transform.position) > 5f) Close();
    }

    private void Send(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || waiting) return;
        Npc.log.Add(new AiNpc.ChatEntry { player = true, english = text });
        var req = new NpcTalkRequest
        {
            npcId = Npc.npcId, playerMessage = text,
            history = new System.Collections.Generic.List<ChatLine>(Npc.history),
            context = GameManager.Instance.BuildContext(Npc),
        };
        Npc.Remember("player", text);
        input = ""; waiting = true; scrollToEnd = true;
        AiNpc target = Npc;
        StartCoroutine(NpcClient.Talk(req, r => OnReply(target, r)));
    }

    private void OnReply(AiNpc npc, NpcTalkResponse r)
    {
        waiting = false;
        var entry = new AiNpc.ChatEntry { odiaRoman = r.odiaRoman, english = r.english, odia = r.odia };
        npc.Remember(npc.displayName, string.IsNullOrEmpty(r.odiaRoman) ? r.english : r.odiaRoman + " (" + r.english + ")");
        var notes = new System.Text.StringBuilder();
        if (r.actions != null)
            foreach (NpcAction a in r.actions)
            {
                string note = GameManager.Instance.ApplyNpcAction(npc, a);
                if (!string.IsNullOrEmpty(note)) { if (notes.Length > 0) notes.Append("\n"); notes.Append(note); }
            }
        entry.note = notes.ToString();
        npc.log.Add(entry);
        Hud.Instance?.Subtitle(npc.displayName, r.odiaRoman, r.english, 5f);
        scrollToEnd = true;
        if (!IsOpen || Npc != npc) Hud.Instance?.Toast(npc.displayName + ": " + r.english, Color.white);
    }

    private void QuickBuy(ShopItem item)
    {
        if (waiting) return;
        Send("Bhai, gote " + item.odiaName + " dia. (" + item.name + ", please)");
    }

    private void Styles(float s)
    {
        box = new GUIStyle(GUI.skin.box) { normal = { background = Hud.Solid(new Color(0.05f, 0.06f, 0.08f, 0.88f)) } };
        nameStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(18 * s), fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.75f, 0.3f) } };
        odiaStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(17 * s), wordWrap = true, normal = { textColor = Color.white } };
        englishStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(15 * s), wordWrap = true, fontStyle = FontStyle.Italic, normal = { textColor = new Color(1f, 0.93f, 0.55f) } };
        playerStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(16 * s), wordWrap = true, alignment = TextAnchor.UpperRight, normal = { textColor = new Color(0.6f, 0.85f, 1f) } };
        noteStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(14 * s), wordWrap = true, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.5f, 1f, 0.55f) } };
        hintStyle = new GUIStyle(GUI.skin.label) { fontSize = (int)(13 * s), wordWrap = true, normal = { textColor = new Color(0.75f, 0.75f, 0.75f) } };
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        float s = Screen.height / 1080f;
        Styles(s);
        GUI.depth = -10;
        float w = Mathf.Min(760 * s, Screen.width - 40), h = 640 * s;
        Rect panel = new Rect(Screen.width - w - 30 * s, (Screen.height - h) / 2, w, h);
        GUI.Box(panel, GUIContent.none, box);
        GUILayout.BeginArea(new Rect(panel.x + 16 * s, panel.y + 12 * s, panel.width - 32 * s, panel.height - 24 * s));

        GUILayout.BeginHorizontal();
        GUILayout.Label(Npc.displayName, nameStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label("Cash: Rs " + GameManager.Instance.Cash, nameStyle);
        if (GUILayout.Button("Close (Esc)", GUILayout.Width(110 * s), GUILayout.Height(28 * s))) { Close(); GUILayout.EndHorizontal(); GUILayout.EndArea(); return; }
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(h * 0.6f));
        foreach (var e in Npc.log)
        {
            if (e.player) GUILayout.Label("You: " + e.english, playerStyle);
            else
            {
                if (!string.IsNullOrEmpty(e.odiaRoman)) GUILayout.Label(e.odiaRoman, odiaStyle);
                if (!string.IsNullOrEmpty(e.english)) GUILayout.Label(e.english, englishStyle);
                if (!string.IsNullOrEmpty(e.note)) GUILayout.Label(e.note, noteStyle);
            }
            GUILayout.Space(6 * s);
        }
        if (waiting) GUILayout.Label(Npc.displayName + " is thinking...", hintStyle);
        GUILayout.EndScrollView();
        if (scrollToEnd && Event.current.type == EventType.Repaint) { scroll.y = float.MaxValue; scrollToEnd = false; }

        // Input row (Enter sends).
        if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
        {
            Send(input); Event.current.Use();
        }
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("ChatInput");
        input = GUILayout.TextField(input, 200, GUILayout.Height(32 * s));
        GUI.enabled = !waiting;
        if (GUILayout.Button(waiting ? "..." : "Send", GUILayout.Width(90 * s), GUILayout.Height(32 * s))) Send(input);
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        if (focusInput) { GUI.FocusControl("ChatInput"); focusInput = false; }

        if (Npc.data != null && Npc.data.items.Count > 0)
        {
            GUILayout.Label("Quick ask:", hintStyle);
            GUILayout.BeginHorizontal();
            int n = 0;
            foreach (ShopItem item in Npc.data.items)
            {
                if (GUILayout.Button(item.name + "  Rs " + item.price, GUILayout.Height(26 * s))) QuickBuy(item);
                if (++n % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.Label(NpcClient.LastCallOffline
            ? "AI server offline: simple replies only. Start the server for live conversation (see DEVELOPMENT.md)."
            : "Type in English, Odia or romanized Odia. Talk naturally: greet, ask prices, bargain, ask about the area.", hintStyle);
        GUILayout.EndArea();
    }
}
