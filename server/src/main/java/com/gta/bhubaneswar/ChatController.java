package com.gta.bhubaneswar;

import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.CrossOrigin;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

@RestController
@CrossOrigin(origins = "*")
public class ChatController {
    private final NpcChatService service;

    public ChatController(NpcChatService service) {
        this.service = service;
    }

    @GetMapping("/api/health")
    public String health() {
        return "ok";
    }

    @PostMapping("/api/chat")
    public ChatResponse chat(@Valid @RequestBody ChatRequest request) {
        return service.reply(request);
    }
}

