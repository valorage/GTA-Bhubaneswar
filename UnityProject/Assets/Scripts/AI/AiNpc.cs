using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An NPC you can talk to freely. Each message goes to the NPC AI server, which answers
/// in character (Odia + English subtitle) and may decide on a game action, e.g. selling milk.
/// </summary>
public class AiNpc : MonoBehaviour
{
    public string npcId;
    public string displayName;
    public NpcData data;
    public HumanoidRig rig;
    public readonly List<ChatLine> history = new List<ChatLine>();
    public readonly List<ChatEntry> log = new List<ChatEntry>();

    public class ChatEntry
    {
        public bool player;
        public string odiaRoman, english, odia, note;
    }

    public static AiNpc Attach(Pedestrian person, string npcId, string displayName, float radius = 2.6f)
    {
        var npc = person.gameObject.AddComponent<AiNpc>();
        npc.npcId = npcId; npc.displayName = displayName; npc.rig = person.rig;
        npc.data = GameData.Npc(npcId);
        person.important = true;
        var i = person.gameObject.AddComponent<Interactable>();
        i.prompt = "Talk to " + displayName; i.radius = radius;
        i.onInteract = () => ChatWindow.Instance?.Open(npc);
        return npc;
    }

    public void Remember(string speaker, string text)
    {
        history.Add(new ChatLine { speaker = speaker, text = text });
        if (history.Count > 12) history.RemoveAt(0); // keep requests small
    }

    private void Update()
    {
        // Face the player while chatting.
        if (ChatWindow.Instance != null && ChatWindow.Instance.IsOpen && ChatWindow.Instance.Npc == this && PlayerController.Instance != null)
        {
            Vector3 d = Vector3.ProjectOnPlane(PlayerController.Instance.transform.position - transform.position, Vector3.up);
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 5f * Time.deltaTime);
        }
    }
}
