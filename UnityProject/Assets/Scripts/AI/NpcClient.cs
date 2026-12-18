using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Talks to the Spring Boot NPC server (POST /api/npc/talk). If the server can't be reached,
/// a small built-in fallback keeps the shop and missions playable offline.
/// Server URL: environment variable NPC_SERVER_URL, default http://localhost:8080.
/// </summary>
public static class NpcClient
{
    public static string BaseUrl
    {
        get
        {
            string env = Environment.GetEnvironmentVariable("NPC_SERVER_URL");
            return string.IsNullOrEmpty(env) ? "http://localhost:8080" : env.TrimEnd('/');
        }
    }

    public static bool LastCallOffline { get; private set; }

    public static IEnumerator Talk(NpcTalkRequest request, Action<NpcTalkResponse> done)
    {
        string json = JsonUtility.ToJson(request);
        using (var web = new UnityWebRequest(BaseUrl + "/api/npc/talk", "POST"))
        {
            web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            web.downloadHandler = new DownloadHandlerBuffer();
            web.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            web.timeout = 30;
            yield return web.SendWebRequest();

            if (web.result == UnityWebRequest.Result.Success)
            {
                NpcTalkResponse r = null;
                try { r = JsonUtility.FromJson<NpcTalkResponse>(web.downloadHandler.text); }
                catch (Exception e) { Debug.LogWarning("Bad NPC reply: " + e.Message); }
                if (r != null && !string.IsNullOrEmpty(r.english))
                {
                    LastCallOffline = false;
                    done(r);
                    yield break;
                }
            }
            else Debug.Log("NPC server unreachable (" + web.error + "), using offline replies.");
        }
        LastCallOffline = true;
        done(OfflineFallback.Reply(request));
    }
}

/// <summary>Keyword replies used only when the AI server is down. The real conversation lives on the server.</summary>
public static class OfflineFallback
{
    public static NpcTalkResponse Reply(NpcTalkRequest req)
    {
        string msg = (req.playerMessage ?? "").ToLowerInvariant();
        var ctx = req.context;
        var r = new NpcTalkResponse { npcId = req.npcId, mood = "neutral" };
        bool owes = ctx.flags.Contains("dues_owed");

        foreach (ShopItem item in ctx.shopItems)
        {
            foreach (string k in item.keywords)
            {
                if (!msg.Contains(k.ToLowerInvariant())) continue;
                if (ctx.cash < item.price)
                    return Say(r, "Paisa kam padiba re. " + item.odiaName + " " + item.price + " tanka.", "You're short on money. " + item.name + " is " + item.price + " rupees.");
                r.actions.Add(new NpcAction { type = "SELL", itemId = item.id, quantity = 1, amount = item.price });
                string extra = owes && item.id == "milk" ? " Aau ha, tama Maa ra chalisa tanka baki achhi." : "";
                string extraEn = owes && item.id == "milk" ? " Oh, and your mother still owes forty rupees." : "";
                return Say(r, "Ei nia " + item.odiaName + ", " + item.price + " tanka." + extra, "Here's your " + item.name + ", " + item.price + " rupees." + extraEn);
            }
        }
        if (owes && (msg.Contains("dues") || msg.Contains("baki") || msg.Contains("udhar") || msg.Contains("pay") || msg.Contains("ବାକି")))
        {
            if (ctx.cash < 40) return Say(r, "Chalisa tanka baki, kintu tama pakhare ete paisa nahin.", "The dues are forty rupees, but you don't have that much.");
            r.actions.Add(new NpcAction { type = "PAY_DUES", amount = 40 });
            return Say(r, "Bhala hela, baki sesh. Maa ku namaskar kahibu.", "Good, the dues are cleared. Give my regards to your mother.");
        }
        if (msg.Contains("kill") || msg.Contains("rob") || msg.Contains("loot") || msg.Contains("maribi"))
        {
            r.actions.Add(new NpcAction { type = "CALL_POLICE" });
            r.mood = "angry";
            return Say(r, "Kana kahuchhu? Police ku daakuchhi!", "What did you say? I'm calling the police!");
        }
        if (msg.Contains("namaskar") || msg.Contains("hello") || msg.Contains("hi") || msg.Contains("namaste"))
            return Say(r, "Namaskar babu! Kana darakar kaha?", "Namaskar, son! Tell me, what do you need?");
        return Say(r, "Hau, aau kichhi? (AI server band achhi.)", "Okay, anything else? (The AI server is offline, so I only understand simple requests.)");
    }

    private static NpcTalkResponse Say(NpcTalkResponse r, string roman, string english)
    {
        r.odiaRoman = roman; r.english = english; r.odia = "";
        return r;
    }
}
