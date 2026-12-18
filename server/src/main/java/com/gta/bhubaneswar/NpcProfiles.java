package com.gta.bhubaneswar;

import com.fasterxml.jackson.annotation.JsonIgnoreProperties;
import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.springframework.core.io.ClassPathResource;
import org.springframework.stereotype.Component;

import java.io.IOException;
import java.io.InputStream;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** NPC personalities, loaded from src/main/resources/npcs.json. Add new characters there. */
@Component
public class NpcProfiles {

    @JsonIgnoreProperties(ignoreUnknown = true)
    public record NpcProfile(String id, String name, String role, String location, String personality,
                             String speechStyle, List<String> knowledge, List<String> rules) {}

    private final Map<String, NpcProfile> profiles = new LinkedHashMap<>();

    public NpcProfiles(ObjectMapper mapper) throws IOException {
        try (InputStream in = new ClassPathResource("npcs.json").getInputStream()) {
            List<NpcProfile> list = mapper.readValue(in, new TypeReference<>() {});
            list.forEach(p -> profiles.put(p.id(), p));
        }
    }

    public Optional<NpcProfile> find(String id) {
        return Optional.ofNullable(profiles.get(id));
    }

    public int count() {
        return profiles.size();
    }
}
