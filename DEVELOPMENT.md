# GTA Bhubaneswar Development Guide

## First playable vertical slice

The demo is currently a runtime-generated environment with:

- First-person movement (WASD, mouse, Shift)
- Bhubaneswar-style landmarks and market area
- A one-mission walkthrough
- An Odia shopkeeper dialogue panel
- A local Spring Boot NPC API
- Position saves in Unity persistent storage

## Run the AI server

Prerequisites: Java 17 and Maven.

```powershell
cd server
mvn spring-boot:run
```

Health check:

```powershell
Invoke-RestMethod http://localhost:8080/api/health
```

## Run Unity

1. Open Unity Hub.
2. Add `UnityProject` as a project.
3. Open `Assets/Scenes/Demo.unity`.
4. Start the Spring Boot server first.
5. Press Play.
6. Press WASD to move and `E` near Madhusmita to talk.

## API

`POST /api/chat`

```json
{"npcId":"market_shopkeeper","message":"Namaste","language":"or-IN"}
```

The server provides a local Odia fallback. External AI is intentionally not enabled until API cost, privacy, and provider choices are confirmed.

## Next implementation steps

1. Replace placeholder primitives with modeled and licensed assets.
2. Load OSM-derived roads and buildings in chunks.
3. Add the real mission loader for `Assets/Data/missions.json`.
4. Add vehicle and police gameplay systems.
5. Add provider-specific AI integration behind a server interface.

