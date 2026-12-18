package com.gta.bhubaneswar;

import com.gta.bhubaneswar.NpcModels.ChatLine;
import com.gta.bhubaneswar.NpcModels.GameContext;
import com.gta.bhubaneswar.NpcModels.NpcAction;
import com.gta.bhubaneswar.NpcModels.NpcReply;
import com.gta.bhubaneswar.NpcModels.NpcTalkRequest;
import com.gta.bhubaneswar.NpcModels.ShopItem;
import org.junit.jupiter.api.Test;

import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

class NpcChatServiceTest {
    private static final List<ShopItem> SHOP = List.of(
            new ShopItem("milk", "Milk packet (500 ml)", "Khira packet", 30, 24),
            new ShopItem("bread", "Bread loaf", "Pauruti", 40, 10));

    private static NpcTalkRequest ask(String message, int cash, List<String> flags) {
        return new NpcTalkRequest("bapi_bhai", message, List.of(new ChatLine("player", message)),
                new GameContext(cash, "7:40 AM", 0, "Khira Packet", flags, SHOP, List.of()));
    }

    private final RuleBasedNpcBrain rules = new RuleBasedNpcBrain();

    @Test
    void offlineShopkeeperSellsMilkAndMentionsDues() {
        NpcReply r = rules.reply(ask("Bapi bhai, gote khira packet dia", 160, List.of("dues_owed")));
        assertEquals("SELL", r.actions().get(0).type());
        assertEquals("milk", r.actions().get(0).itemId());
        assertTrue(r.english().contains("owes"));
        assertTrue(!r.odia().isBlank() && !r.odiaRoman().isBlank());
    }

    @Test
    void offlineShopkeeperRefusesWithoutMoney() {
        NpcReply r = rules.reply(ask("one bread please", 10, List.of()));
        assertTrue(r.actions().isEmpty());
    }

    @Test
    void cleanDropsInventedItemsAndUnknownActions() {
        NpcReply raw = new NpcReply("o", "r", "e", "m", List.of(
                new NpcAction("SELL", "gold_bar", 1, 10),
                new NpcAction("TELEPORT", "", 0, 0),
                new NpcAction("sell", "milk", 9, 0)));
        NpcReply clean = NpcService.clean(raw, ask("x", 100, List.of()));
        assertEquals(1, clean.actions().size());
        assertEquals("milk", clean.actions().get(0).itemId());
        assertEquals(5, clean.actions().get(0).quantity());
        assertEquals(150, clean.actions().get(0).amount());
    }

    @Test
    void promptsCarryPersonaAndGameState() {
        String user = ClaudeNpcBrain.userPrompt(ask("ketenka?", 75, List.of("dues_owed")));
        assertTrue(user.contains("Rs 75"));
        assertTrue(user.contains("dues_owed"));
        assertTrue(user.contains("milk: Milk packet"));
        assertTrue(user.endsWith("Subham says: ketenka?"));
    }
}
