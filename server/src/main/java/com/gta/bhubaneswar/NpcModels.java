package com.gta.bhubaneswar;

import com.fasterxml.jackson.annotation.JsonIgnoreProperties;
import com.fasterxml.jackson.annotation.JsonPropertyDescription;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Size;

import java.util.List;

/** Wire format shared with the Unity client (see GameData.cs) plus the model's structured reply. */
public final class NpcModels {
    private NpcModels() {}

    @JsonIgnoreProperties(ignoreUnknown = true)
    public record ShopItem(String id, String name, String odiaName, int price, int stock) {}

    @JsonIgnoreProperties(ignoreUnknown = true)
    public record ChatLine(String speaker, String text) {}

    @JsonIgnoreProperties(ignoreUnknown = true)
    public record GameContext(int cash, String gameTime, int wantedStars, String activeMission,
                              List<String> flags, List<ShopItem> shopItems, List<String> inventory) {
        public List<String> flagsOrEmpty() { return flags == null ? List.of() : flags; }
        public List<ShopItem> itemsOrEmpty() { return shopItems == null ? List.of() : shopItems; }
        public List<String> inventoryOrEmpty() { return inventory == null ? List.of() : inventory; }
    }

    @JsonIgnoreProperties(ignoreUnknown = true)
    public record NpcTalkRequest(@NotBlank String npcId,
                                 @NotBlank @Size(max = 400) String playerMessage,
                                 List<ChatLine> history,
                                 GameContext context) {
        public List<ChatLine> historyOrEmpty() { return history == null ? List.of() : history; }
        public GameContext contextOrEmpty() {
            return context == null ? new GameContext(0, "", 0, "none", List.of(), List.of(), List.of()) : context;
        }
    }

    /** A game action the NPC decides on. The game re-checks every action against real state. */
    public record NpcAction(
            @JsonPropertyDescription("One of: SELL, PAY_DUES, GIVE_HINT, CALL_POLICE, NONE")
            String type,
            @JsonPropertyDescription("For SELL: the id of an item from the shop list. Otherwise an empty string.")
            String itemId,
            @JsonPropertyDescription("For SELL: how many (1-5). Otherwise 0.")
            int quantity,
            @JsonPropertyDescription("Rupees involved: total price for SELL, dues amount for PAY_DUES, otherwise 0.")
            int amount) {}

    /** What the model must return each turn (structured output). */
    public record NpcReply(
            @JsonPropertyDescription("The NPC's spoken reply in Odia script, 1-3 short natural sentences.")
            String odia,
            @JsonPropertyDescription("The same reply written in simple romanized Odia (Latin letters), as an Odia speaker would type it.")
            String odiaRoman,
            @JsonPropertyDescription("A natural English subtitle of the reply.")
            String english,
            @JsonPropertyDescription("The NPC's current mood in one word, e.g. friendly, amused, annoyed, angry, worried.")
            String mood,
            @JsonPropertyDescription("Game actions that actually happen in this turn. Empty list if nothing happens.")
            List<NpcAction> actions) {}

    public record NpcTalkResponse(String npcId, String odia, String odiaRoman, String english, String mood,
                                  List<NpcAction> actions, boolean providerUsed) {
        static NpcTalkResponse of(String npcId, NpcReply r, boolean provider) {
            return new NpcTalkResponse(npcId, r.odia(), r.odiaRoman(), r.english(), r.mood(),
                    r.actions() == null ? List.of() : r.actions(), provider);
        }
    }
}
