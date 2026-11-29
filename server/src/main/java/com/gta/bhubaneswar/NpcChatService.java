package com.gta.bhubaneswar;

import org.springframework.stereotype.Service;

@Service
public class NpcChatService {
    public ChatResponse reply(ChatRequest request) {
        String message = request.message() == null ? "" : request.message().toLowerCase();
        String reply;

        if (message.contains("hello") || message.contains("namaste") || message.contains("ନମସ୍କାର")) {
            reply = "ନମସ୍କାର! ମୁଁ ମଧୁସ୍ମିତା। ଆପଣଙ୍କୁ କ’ଣ ଦରକାର?";
        } else if (message.contains("price") || message.contains("ଦର") || message.contains("କିଣ")) {
            reply = "ଆଜିର ଲେଣ୍ଡା ଚାହା 20 ଟଙ୍କା, ଏବଂ ଘେଲା 30 ଟଙ୍କା।";
        } else if (message.contains("mission") || message.contains("help") || message.contains("ସାହା")) {
            reply = "ମୋ କାମର ପାଇଁ ମୁଁ ଆପଣଙ୍କୁ ଧନ୍ୟବାଦ କହୁଛି। ଏକ ପାଇକ ଦେଶ ଦିଗରେ ଯାଆନ୍ତୁ।";
        } else {
            reply = "ଭଲ! ଏହି ଛୋଟ ଦୋକାନରେ ଆପଣଙ୍କୁ ସ୍ୱାଗତ। କଣ ଚାହାନ୍ତି?";
        }

        return new ChatResponse(request.npcId(), reply, "or-IN", false);
    }
}

