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

## Current slice: Master Canteen, Bhubaneswar

A small, fully 3D piece of Bhubaneswar around Master Canteen Square, built to grow area by area.

- `UnityProject`: a third-person Unity game. You play Subham, who lives near the square. The area includes Janpath, Station Road, the railway station, lanes with houses and shops, signals, traffic (cars, autos, bikes, buses), about 100 pedestrians, police with a 3-star wanted level, and day and night.
- Three story missions (data in `UnityProject/Assets/Resources/Data/game-data.json`):
  1. **Khira Packet**: buy milk from Bapi Bhai. He brings up your family's old dues.
  2. **Chain Snatcher**: chase a snatcher on your scooter and bring back Sabita Apa's chain.
  3. **Jagu's Parcel**: carry a parcel past a police checkpoint, then decide whether to hand it to Rabi or to the Inspector.
- `server`: a Spring Boot server for live NPC conversations through Claude (`POST /api/npc/talk`). The shopkeeper answers whatever you type in Odia, with an English subtitle, and can actually sell items, take dues or call the police. NPC personalities are in `server/src/main/resources/npcs.json`. Without credentials it falls back to simple offline replies.

See `DEVELOPMENT.md` for how to run it.
