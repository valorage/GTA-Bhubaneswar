package com.gta.bhubaneswar;

import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;

class NpcChatServiceTest {
    private final NpcChatService service = new NpcChatService();

    @Test
    void greetsInOdia() {
        ChatResponse response = service.reply(new ChatRequest("market_shopkeeper", "Namaste", "or-IN"));
        assertNotNull(response.reply());
        assertEquals("or-IN", response.language());
    }
}

