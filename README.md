# GTA-Bhubaneswar
Odisha Open-World Game: Phased Build Plan
Nov 28, 2026 · @Someone
Overview
Start with a small demo for about ₹30,000 – 60,000, then grow area by area based on how players respond. Most successful indie games start this way. Namma Benglooru, the Bengaluru open-world game, is doing the same: a free demo first, the full game still in development.
The game is built solo with Claude, in Unity (C#) with a Spring Boot (Java) server for the AI conversations. Each phase is decided by the response to the one before it.
Phased plan
Only Phase 1 needs your own money. Each gate checks player response before the next phase starts.
Decision points between phases
After each release, answer four questions before spending more:
• Are people playing and sharing? Downloads, wishlists and comments on the demo mean keep going.
• What do they love? Maybe the AI shopkeeper, maybe the police chases. Put more effort there.
• What do they ignore? Cut it and save the money.
• No response at all? You've lost only about ₹50,000 and some months, not lakhs.
Build it so expansion is easy later
Set these five rules from day one. Changing them later is much harder.
1.  World streaming: load the city in chunks, so adding Cuttack is just adding more chunks.
2.  Data-driven missions and NPCs: missions, villains and shopkeeper personalities live in data files (JSON), so new ones need no new code.
3.  One city generator: the OpenStreetMap code that builds Bhubaneswar also works for Cuttack and Puri.
4.  Save files that survive updates, so early players keep their progress.
5.  A separate AI server (Spring Boot), so NPC conversations improve without players reinstalling the game.
    Grow your audience while you build
    • Post short dev videos ("I'm making GTA in Bhubaneswar", "talking to an AI shopkeeper in Odia"). Odisha-specific content spreads well locally.
    • Start a Discord or WhatsApp community for testers.
    • Let players vote on which area or landmark comes next.
    • With real player numbers, Odisha government startup programmes and gaming investors take you more seriously.
    Starting cost
    About ₹30,000 – 60,000 gets you started: Claude, assets and AI testing, using the computer you already have. Everything after that is decided by what players tell you.
    First step: set up the Unity project structure and build the Odia AI shopkeeper.

## Implemented first vertical slice

This repository now includes:

- `UnityProject`: a runtime-generated playable Bhubaneswar demo with movement, a mission marker, landmarks, save/load, and an Odia NPC panel.
- `server`: a Spring Boot REST API with an Odia fallback conversation service.
- `UnityProject/Assets/Data/missions.json`: starter data-driven mission and NPC definitions.
- `DEVELOPMENT.md`: setup and run instructions.

The first playable scope is intentionally limited. It establishes the project structure and core services without pretending to be a full open-world GTA-scale game.
