package com.gta.bhubaneswar;

import jakarta.validation.Valid;
import org.springframework.http.HttpHeaders;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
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

    @GetMapping("/api/chat")
    public ResponseEntity<Void> chatPage() {
        HttpHeaders headers = new HttpHeaders();
        headers.add(HttpHeaders.LOCATION, "/");
        return new ResponseEntity<>(headers, HttpStatus.FOUND);
    }
}
