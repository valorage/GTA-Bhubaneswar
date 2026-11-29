package com.gta.bhubaneswar;

import jakarta.validation.constraints.NotBlank;

public record ChatRequest(
        @NotBlank String npcId,
        @NotBlank String message,
        String language
) {}

