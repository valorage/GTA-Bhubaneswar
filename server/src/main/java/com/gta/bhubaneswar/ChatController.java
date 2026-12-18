package com.gta.bhubaneswar;

import com.gta.bhubaneswar.NpcModels.ChatLine;
import com.gta.bhubaneswar.NpcModels.NpcTalkRequest;
import com.gta.bhubaneswar.NpcModels.NpcTalkResponse;
import jakarta.validation.Valid;
import org.springframework.http.HttpHeaders;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.CrossOrigin;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;
import java.util.Map;

@RestController
@CrossOrigin(origins = "*")
public class ChatController {
    private final NpcService service;

    public ChatController(NpcService service) {
        this.service = service;
    }

    @GetMapping("/api/health")
    public Map<String, Object> health() {
        return Map.of("status", "ok", "npcBrain", service.providerName(), "npcs", service.npcCount());
    }

    /** Main endpoint used by the Unity game: one free-form conversation turn with an NPC. */
    @PostMapping("/api/npc/talk")
    public NpcTalkResponse talk(@Valid @RequestBody NpcTalkRequest request) {
        return service.talk(request);
    }

    /** Older endpoint kept for existing clients: a single message to the shopkeeper. */
    @PostMapping("/api/chat")
    public ChatResponse chat(@Valid @RequestBody ChatRequest request) {
        String npc = "market_shopkeeper".equals(request.npcId()) ? "bapi_bhai" : request.npcId();
        NpcTalkResponse r = service.talk(new NpcTalkRequest(npc, request.message(),
                List.of(new ChatLine("player", request.message())), null));
        return new ChatResponse(r.npcId(), r.odia(), "or-IN", r.providerUsed());
    }

    @GetMapping("/api/chat")
    public ResponseEntity<Void> chatPage() {
        HttpHeaders headers = new HttpHeaders();
        headers.add(HttpHeaders.LOCATION, "/");
        return new ResponseEntity<>(headers, HttpStatus.FOUND);
    }
}
