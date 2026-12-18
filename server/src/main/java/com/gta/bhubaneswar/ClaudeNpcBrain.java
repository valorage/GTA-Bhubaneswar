package com.gta.bhubaneswar;

import com.anthropic.client.AnthropicClient;
import com.anthropic.client.okhttp.AnthropicOkHttpClient;
import com.anthropic.models.beta.messages.BetaCacheControlEphemeral;
import com.anthropic.models.beta.messages.BetaOutputConfig;
import com.anthropic.models.beta.messages.BetaStopReason;
import com.anthropic.models.beta.messages.BetaTextBlockParam;
import com.anthropic.models.beta.messages.MessageCreateParams;
import com.anthropic.models.beta.messages.StructuredMessageCreateParams;
import com.gta.bhubaneswar.NpcModels.ChatLine;
import com.gta.bhubaneswar.NpcModels.GameContext;
import com.gta.bhubaneswar.NpcModels.NpcReply;
import com.gta.bhubaneswar.NpcModels.NpcTalkRequest;
import com.gta.bhubaneswar.NpcModels.ShopItem;
import com.gta.bhubaneswar.NpcProfiles.NpcProfile;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import java.util.List;
import java.util.Optional;

/**
 * Live NPC conversation through Claude. Each turn returns a structured reply: Odia, romanized
 * Odia, an English subtitle, a mood and the game actions that happen (sell, take dues, call police).
 * Credentials: `ant auth login`, or ANTHROPIC_API_KEY in the environment.
 */
@Component
public class ClaudeNpcBrain {
    private static final Logger log = LoggerFactory.getLogger(ClaudeNpcBrain.class);

    private final String model;
    private final BetaOutputConfig.Effort effort;
    private volatile boolean enabled;
    private volatile AnthropicClient client;
    private volatile boolean clientFailed;

    public ClaudeNpcBrain(@Value("${ai.model:claude-opus-5-5}") String model,
                          @Value("${ai.effort:low}") String effort,
                          @Value("${ai.enabled:true}") boolean enabled) {
        this.model = model;
        this.effort = BetaOutputConfig.Effort.of(effort.toLowerCase());
        this.enabled = enabled;
    }

    public String model() { return model; }

    /** Stop calling Claude until restart, e.g. after the API rejected the credentials. */
    public void disable(String reason) {
        if (enabled) log.warn("Claude disabled: {}. NPCs will use offline replies. "
                + "Run `ant auth login` or set ANTHROPIC_API_KEY, then restart the server.", reason);
        enabled = false;
    }

    public boolean usable() {
        return enabled && client() != null;
    }

    private AnthropicClient client() {
        if (client == null && !clientFailed) {
            synchronized (this) {
                if (client == null && !clientFailed) {
                    try {
                        client = AnthropicOkHttpClient.fromEnv();
                    } catch (RuntimeException e) {
                        clientFailed = true;
                        log.warn("Claude is not configured ({}). NPCs will use offline replies. "
                                + "Run `ant auth login` or set ANTHROPIC_API_KEY, then restart.", e.getMessage());
                    }
                }
            }
        }
        return client;
    }

    /** Returns empty when the model declines; throws on transport/API errors (caller falls back). */
    public Optional<NpcReply> reply(NpcProfile profile, NpcTalkRequest request) {
        StructuredMessageCreateParams<NpcReply> params = MessageCreateParams.builder()
                .model(model)
                .maxTokens(4000L)
                // Stable per-NPC persona first so it can be cached; the changing game state goes in the user turn.
                .systemOfBetaTextBlockParams(List.of(BetaTextBlockParam.builder()
                        .text(systemPrompt(profile))
                        .cacheControl(BetaCacheControlEphemeral.builder().build())
                        .build()))
                .outputConfig(NpcReply.class, effort)
                // If a safety classifier declines, the server retries on a fallback model instead of failing.
                .addBeta("server-side-fallback-2026-07-01")
                .fallbacksDefault()
                .addUserMessage(userPrompt(request))
                .build();

        var response = client().beta().messages().create(params);
        if (response.stopReason().map(BetaStopReason.REFUSAL::equals).orElse(false)) {
            log.info("NPC reply declined for {}", profile.id());
            return Optional.empty();
        }
        return response.content().stream()
                .flatMap(block -> block.text().stream())
                .map(text -> text.text())
                .findFirst();
    }

    static String systemPrompt(NpcProfile p) {
        StringBuilder sb = new StringBuilder();
        sb.append("You are voicing ").append(p.name()).append(", ").append(p.role())
          .append(", in ").append(p.location()).append(". This is a character in an open-world story game set in Bhubaneswar, Odisha. ")
          .append("The player is Subham Behera, a young man from the neighbourhood, who talks to you freely by typing.\n\n")
          .append("Personality: ").append(p.personality()).append("\n")
          .append("Way of speaking: ").append(p.speechStyle()).append("\n\n")
          .append("What you know:\n");
        p.knowledge().forEach(k -> sb.append("- ").append(k).append("\n"));
        sb.append("\nHow to reply:\n")
          .append("- Talk like a real person in a real shop, not a scripted game character: short (1-3 sentences), spontaneous, reacting to exactly what Subham said and to the situation (time of day, his cash, whether police are after him).\n")
          .append("- He may write in English, Odia script or romanized Odia. Always answer in everyday spoken Odia.\n")
          .append("- Fill `odia` with Odia script, `odiaRoman` with the same words in simple Latin-letter Odia (as people type on WhatsApp), and `english` with a natural English subtitle.\n")
          .append("- Stay in character and in the world. Never mention AI, games, prompts or being a model. If asked something you wouldn't know, say so the way this person would.\n")
          .append("- Keep it suitable for a teen-rated game: no slurs, no sexual content, no real-world instructions for crimes.\n\n")
          .append("Actions (the game carries them out and checks them, so only list what really happens in this turn):\n")
          .append("- SELL: hand over an item from the shop list. itemId from the list, quantity 1-5, amount = total rupees charged.\n")
          .append("- PAY_DUES: the player pays the family's old dues. amount = 40.\n")
          .append("- GIVE_HINT: you shared useful information about the area or people.\n")
          .append("- CALL_POLICE: you call the police on the player.\n")
          .append("- Use an empty list when nothing happens (just chatting, haggling, asking prices).\n");
        p.rules().forEach(r -> sb.append("- ").append(r).append("\n"));
        return sb.toString();
    }

    static String userPrompt(NpcTalkRequest req) {
        GameContext c = req.contextOrEmpty();
        StringBuilder sb = new StringBuilder("<situation>\n");
        sb.append("Time: ").append(c.gameTime()).append("\n")
          .append("Subham's cash: Rs ").append(c.cash()).append("\n")
          .append("Police wanted level: ").append(c.wantedStars()).append(" of 3\n")
          .append("Current story mission: ").append(c.activeMission()).append("\n")
          .append("Story flags: ").append(c.flagsOrEmpty().isEmpty() ? "none" : String.join(", ", c.flagsOrEmpty())).append("\n")
          .append("Subham is carrying: ").append(c.inventoryOrEmpty().isEmpty() ? "nothing special" : String.join(", ", c.inventoryOrEmpty())).append("\n")
          .append("Your shop list (id: name, price, stock):\n");
        for (ShopItem i : c.itemsOrEmpty())
            sb.append("- ").append(i.id()).append(": ").append(i.name()).append(" (").append(i.odiaName()).append("), Rs ")
              .append(i.price()).append(", ").append(i.stock()).append(" left\n");
        sb.append("</situation>\n<conversation_so_far>\n");
        List<ChatLine> history = req.historyOrEmpty();
        if (history.isEmpty()) sb.append("(Subham has just walked up to you.)\n");
        // The last history entry is the current message; it is given separately below.
        for (int i = 0; i < history.size(); i++) {
            ChatLine l = history.get(i);
            if (i == history.size() - 1 && "player".equals(l.speaker()) && l.text().equals(req.playerMessage())) break;
            sb.append("player".equals(l.speaker()) ? "Subham: " : "You: ").append(l.text()).append("\n");
        }
        sb.append("</conversation_so_far>\n\nSubham says: ").append(req.playerMessage());
        return sb.toString();
    }
}
