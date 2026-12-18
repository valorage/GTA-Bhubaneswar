# Development

## 1. NPC conversation server (Spring Boot)

Needs JDK 17+ and Maven. IntelliJ's bundled ones work.

```bash
cd server
# Live AI replies: sign in once with Anthropic's CLI (browser sign-in, no key to copy)
ant auth login          # or set ANTHROPIC_API_KEY
mvn spring-boot:run     # http://localhost:8080
```

Check it with `curl localhost:8080/api/health`. `npcBrain` shows `claude (claude-opus-5-5)` or `offline rules`.

Settings (environment variables):

| Variable | Default | Meaning |
|---|---|---|
| `PORT` | 8080 | server port |
| `NPC_AI_ENABLED` | true | `false` forces offline replies (no API cost) |
| `NPC_AI_MODEL` | claude-opus-5-5 | Claude model |
| `NPC_AI_EFFORT` | low | low / medium / high: reply speed vs. depth |

The server uses Claude's server-side fallbacks: if a safety classifier declines a reply, the server retries on a fallback model automatically. If Claude is unreachable or the credentials fail, the server uses keyword-based offline replies instead, so the game always keeps working.

Add or change characters in `server/src/main/resources/npcs.json`. Their shop items and prices come from the game's `game-data.json`.

## 2. Unity game

Open `UnityProject` in **Unity 2022.3 LTS** (made with 2022.3.62f3), open `Assets/Scenes/Demo.unity` and press Play. The whole map is generated when the scene starts.

The game talks to `http://localhost:8080`. To use another server address, set `NPC_SERVER_URL` before starting Unity. If the server is not running, the shopkeeper still answers with offline replies, shown with an "offline" hint.

### Play the 3D game in a browser

With the Spring Boot server running, run `powershell -ExecutionPolicy Bypass -File .\Build-WebGL.ps1` from the repository root. The script builds a WebGL player from the current Unity project, installs it under the server's static files, and updates the running server's class output. Then open or reload `http://localhost:8080/`. The first Unity build can take several minutes. This machine's script uses the installed Unity 6 editor to build a disposable copy, leaving the Unity 2022.3 source project untouched; update the `$unity` path in the script if Unity is installed elsewhere.

The root page launches the 3D game when a build is installed. The previous 2D browser demo remains available at `http://localhost:8080/demo.html`. In the browser game, click inside the game to capture the mouse; use WASD/arrows to move, mouse to look, Shift to run, Space to jump, E to interact, F for vehicles, and Q/left mouse to punch. WebGL support and hardware acceleration must be enabled in the browser.

### Controls

| Key | Action |
|---|---|
| WASD / arrows, mouse | move, camera |
| Shift / Space | run / jump (handbrake while driving) |
| E | talk / interact / start a mission |
| F | get in or out of a vehicle (taking someone else's vehicle is a crime) |
| LMB or Q | punch |
| H | horn |
| M | full map |
| R | retry a failed mission |
| F1 | help |
| F9 | delete the save |

When talking to an NPC, type anything in English, Odia, or romanized Odia, then press Enter.

### Automated preview

`Tools > Master Canteen > Capture Preview Screenshots`, or from the command line:

```bash
Unity.exe -batchmode -projectPath UnityProject -executeMethod PreviewCapture.Run -logFile unity.log
```

This plays the scene, saves screenshots plus `report.txt` (including a gameplay smoke test) to `UnityProject/Captures/` (git-ignored), then exits.

## Notes

- Odia text is shown in romanized form, because Unity's IMGUI can't shape Odia script. The server also returns Odia script (`odia`), ready for a future text-to-speech voice.
- The map is an approximation of Master Canteen Square, not a survey-accurate copy.
- Dialogue should be reviewed by a native Odia speaker.
