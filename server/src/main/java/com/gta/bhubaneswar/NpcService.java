package com.gta.bhubaneswar;

import com.gta.bhubaneswar.NpcModels.NpcAction;
import com.gta.bhubaneswar.NpcModels.NpcReply;
import com.gta.bhubaneswar.NpcModels.NpcTalkRequest;
import com.gta.bhubaneswar.NpcModels.NpcTalkResponse;
import com.gta.bhubaneswar.NpcModels.ShopItem;
import com.gta.bhubaneswar.NpcProfiles.NpcProfile;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.web.server.ResponseStatusException;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;

/** One conversation turn: Claude if configured, offline rules otherwise, and a sanity check on actions. */
@Service
public class NpcService {
    private static final Logger log = LoggerFactory.getLogger(NpcService.class);
    private static final Set<String> ACTIONS = Set.of("SELL", "PAY_DUES", "GIVE_HINT", "CALL_POLICE");

    private final NpcProfiles profiles;
    private final ClaudeNpcBrain claude;
    private final RuleBasedNpcBrain rules;

    public NpcService(NpcProfiles profiles, ClaudeNpcBrain claude, RuleBasedNpcBrain rules) {
        this.profiles = profiles;
        this.claude = claude;
        this.rules = rules;
    }

    public NpcTalkResponse talk(NpcTalkRequest request) {
        NpcProfile profile = profiles.find(request.npcId())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Unknown NPC: " + request.npcId()));
        NpcReply reply = null;
        boolean live = false;
        if (claude.usable()) {
            try {
                long t0 = System.currentTimeMillis();
                reply = claude.reply(profile, request).orElse(null);
                live = reply != null;
                log.info("{} replied via {} in {} ms", profile.id(), claude.model(), System.currentTimeMillis() - t0);
            } catch (com.anthropic.errors.UnauthorizedException e) {
                claude.disable("credentials were rejected (" + e.getMessage() + ")");
            } catch (RuntimeException e) {
                log.warn("Claude call failed for {}: {}", profile.id(), e.getMessage());
            }
        }
        if (reply == null) reply = rules.reply(request);
        return NpcTalkResponse.of(profile.id(), clean(reply, request), live);
    }

    /** Drop anything the game can't act on; the Unity client re-validates against cash and stock too. */
    static NpcReply clean(NpcReply r, NpcTalkRequest req) {
        List<ShopItem> items = req.contextOrEmpty().itemsOrEmpty();
        List<NpcAction> ok = new ArrayList<>();
        if (r.actions() != null) {
            for (NpcAction a : r.actions()) {
                if (a == null || a.type() == null) continue;
                String type = a.type().trim().toUpperCase();
                if (!ACTIONS.contains(type)) continue;
                if (type.equals("SELL")) {
                    ShopItem item = items.stream().filter(i -> i.id().equals(a.itemId())).findFirst().orElse(null);
                    if (item == null) continue;
                    int qty = Math.max(1, Math.min(5, a.quantity()));
                    ok.add(new NpcAction(type, item.id(), qty, a.amount() > 0 ? a.amount() : item.price() * qty));
                } else {
                    ok.add(new NpcAction(type, "", 0, Math.max(0, a.amount())));
                }
            }
        }
        return new NpcReply(nz(r.odia()), nz(r.odiaRoman()), nz(r.english()), nz(r.mood()), ok);
    }

    private static String nz(String s) { return s == null ? "" : s.trim(); }

    public String providerName() {
        return claude.usable() ? "claude (" + claude.model() + ")" : "offline rules";
    }

    public int npcCount() { return profiles.count(); }
}
