package com.gta.bhubaneswar;

import com.gta.bhubaneswar.NpcModels.GameContext;
import com.gta.bhubaneswar.NpcModels.NpcAction;
import com.gta.bhubaneswar.NpcModels.NpcReply;
import com.gta.bhubaneswar.NpcModels.NpcTalkRequest;
import com.gta.bhubaneswar.NpcModels.ShopItem;
import org.springframework.stereotype.Component;

import java.util.List;
import java.util.Locale;
import java.util.Map;

/** Offline replies when Claude isn't configured or reachable: keyword matching, enough to play the missions. */
@Component
public class RuleBasedNpcBrain {

    private static final Map<String, List<String>> KEYWORDS = Map.of(
            "milk", List.of("milk", "khira", "kheera", "kshira", "dudh", "doodh", "କ୍ଷୀର"),
            "bread", List.of("bread", "pauruti", "ପାଉଁରୁଟି"),
            "eggs", List.of("egg", "anda", "ଅଣ୍ଡା"),
            "biscuits", List.of("biscuit", "ବିସ୍କୁଟ"),
            "chocolate", List.of("chocolate", "choco"),
            "water", List.of("water", "pani", "paani", "ପାଣି"),
            "cha", List.of("tea", "chai", "cha", "ଚା"),
            "singada", List.of("singada", "samosa", "singara"),
            "bara_ghuguni", List.of("bara", "ghuguni", "vada"));

    public NpcReply reply(NpcTalkRequest req) {
        String msg = req.playerMessage().toLowerCase(Locale.ROOT);
        GameContext ctx = req.contextOrEmpty();
        boolean owes = ctx.flagsOrEmpty().contains("dues_owed");

        for (ShopItem item : ctx.itemsOrEmpty()) {
            for (String k : KEYWORDS.getOrDefault(item.id(), List.of(item.id()))) {
                if (!msg.contains(k)) continue;
                if (ctx.cash() < item.price())
                    return say("ପଇସା କମ୍ ପଡ଼ିବ ରେ।", "Paisa kam padiba re.", "You're short on money.", List.of());
                List<NpcAction> sell = List.of(new NpcAction("SELL", item.id(), 1, item.price()));
                if (owes && item.id().equals("milk"))
                    return say("ଏଇ ନିଅ କ୍ଷୀର, ତିରିଶି ଟଙ୍କା। ଆଉ ହଁ, ତମ ମାଆର ଚାଳିଶ ଟଙ୍କା ବାକି ଅଛି।",
                            "Ei nia khira, tirisi tanka. Aau ha, tama Maa ra chalisa tanka baki achhi.",
                            "Here's your milk, thirty rupees. Oh, and your mother still owes forty rupees.", sell);
                return say("ଏଇ ନିଅ, " + item.price() + " ଟଙ୍କା।", "Ei nia " + item.odiaName() + ", " + item.price() + " tanka.",
                        "Here's your " + item.name() + ", " + item.price() + " rupees.", sell);
            }
        }
        if (owes && (msg.contains("dues") || msg.contains("baki") || msg.contains("udhar") || msg.contains("pay") || msg.contains("ବାକି"))) {
            if (ctx.cash() < 40)
                return say("ଚାଳିଶ ଟଙ୍କା ବାକି, କିନ୍ତୁ ତମ ପାଖରେ ଏତେ ପଇସା ନାହିଁ।", "Chalisa tanka baki, kintu tama pakhare ete paisa nahin.",
                        "The dues are forty rupees, but you don't have that much.", List.of());
            return say("ଭଲ ହେଲା, ବାକି ଶେଷ। ମାଆଙ୍କୁ ନମସ୍କାର କହିବୁ।", "Bhala hela, baki sesh. Maa nku namaskar kahibu.",
                    "Good, the dues are cleared. Give my regards to your mother.", List.of(new NpcAction("PAY_DUES", "", 0, 40)));
        }
        if (msg.contains("rob") || msg.contains("kill") || msg.contains("loot"))
            return new NpcReply("କ'ଣ କହୁଛୁ? ପୋଲିସକୁ ଡାକୁଛି!", "Kana kahuchhu? Police ku daakuchhi!", "What did you say? I'm calling the police!",
                    "angry", List.of(new NpcAction("CALL_POLICE", "", 0, 0)));
        if (msg.contains("namaskar") || msg.contains("hello") || msg.contains("namaste") || msg.startsWith("hi"))
            return say("ନମସ୍କାର ବାବୁ! କ'ଣ ଦରକାର କୁହ?", "Namaskar babu! Kana darakar kuha?", "Namaskar, son! Tell me, what do you need?", List.of());
        return say("ହଉ, ଆଉ କିଛି?", "Hau, aau kichhi?", "Okay, anything else?", List.of());
    }

    private static NpcReply say(String odia, String roman, String english, List<NpcAction> actions) {
        return new NpcReply(odia, roman, english, "friendly", actions);
    }
}
