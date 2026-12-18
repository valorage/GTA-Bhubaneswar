using System;
using System.Collections.Generic;
using UnityEngine;

// Data loaded from Assets/Resources/Data/game-data.json. New NPCs, shop items and mission
// dialogue can be added there without touching code.

[Serializable]
public class ShopItem
{
    public string id, name, odiaName;
    public int price, stock;
    public string[] keywords;
}

[Serializable]
public class NpcData
{
    public string id, name, role;
    public List<ShopItem> items = new List<ShopItem>();
}

[Serializable]
public class DialogueLine
{
    public string speaker, odiaRoman, english;
}

[Serializable]
public class MissionData
{
    public string id, title, giver, summary;
    public int reward;
    public List<DialogueLine> intro = new List<DialogueLine>();
    public List<DialogueLine> outro = new List<DialogueLine>();
    public List<DialogueLine> extra = new List<DialogueLine>();
}

[Serializable]
public class GameDataFile
{
    public List<NpcData> npcs = new List<NpcData>();
    public List<MissionData> missions = new List<MissionData>();
}

public static class GameData
{
    private static GameDataFile data;
    public static GameDataFile Data
    {
        get
        {
            if (data != null) return data;
            TextAsset text = Resources.Load<TextAsset>("Data/game-data");
            data = text != null ? JsonUtility.FromJson<GameDataFile>(text.text) : new GameDataFile();
            if (text == null) Debug.LogError("Missing Resources/Data/game-data.json");
            return data;
        }
    }

    public static NpcData Npc(string id) => Data.npcs.Find(n => n.id == id);
    public static MissionData Mission(string id) => Data.missions.Find(m => m.id == id);
}

// ---------- AI conversation protocol (matches the Spring Boot server) ----------

[Serializable]
public class ChatLine { public string speaker; public string text; }

[Serializable]
public class NpcContext
{
    public int cash;
    public string gameTime;
    public int wantedStars;
    public string activeMission;
    public List<string> flags = new List<string>();
    public List<ShopItem> shopItems = new List<ShopItem>();
    public List<string> inventory = new List<string>();
}

[Serializable]
public class NpcTalkRequest
{
    public string npcId;
    public string playerMessage;
    public List<ChatLine> history = new List<ChatLine>();
    public NpcContext context;
}

[Serializable]
public class NpcAction
{
    public string type;   // SELL, PAY_DUES, GIVE_HINT, CALL_POLICE, NONE
    public string itemId;
    public int quantity;
    public int amount;
}

[Serializable]
public class NpcTalkResponse
{
    public string npcId, odia, odiaRoman, english, mood;
    public List<NpcAction> actions = new List<NpcAction>();
    public bool providerUsed;
}
