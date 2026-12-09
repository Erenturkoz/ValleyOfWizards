# Büyücü Arena

An online, third-person, free-for-all wizard arena built in Unity. Players pick a class, sling aimed and dodgeable spells, chain combos and trigger elemental reactions (wet + lightning = stun), and fight to be the last wizard with stocks left.

> Status: early development — networking foundation (Plan 1 of 6).

## Highlights

- **Server-authoritative netcode** with client-side prediction (Fish-Networking) — the same code runs as a listen-server for friends over Steam and as a dedicated server later.
- **Data-driven spells** — classes, spells, statuses and reactions are ScriptableObject data, so balancing needs no code changes.
- **Tested game logic** — rules live in plain C# classes covered by EditMode tests.

## Tech

Unity 6.3 LTS (URP) · C# · Fish-Networking · Steamworks.NET · Input System · Cinemachine · Unity Test Framework

## Getting started

1. Install Unity Hub and the editor version listed in `ProjectSettings/ProjectVersion.txt`.
2. Clone with Git LFS: `git lfs install` then `git clone <repo-url>`.
3. Open the folder from Unity Hub (**Add → Add project from disk**).

## Playing with friends (Steam)

The development build uses Valve's test App ID 480 ("Spacewar"), so no Steam store page is needed yet.

1. Build: **Buyucu Arena → Build Windows** in the editor (or `-executeMethod BuyucuArena.Editor.BuildScript.BuildWindows`). Output: `Builds/Windows/`.
2. Zip the `Builds/Windows` folder and send it to your friends. Everyone needs Steam running and logged in with their own account.
   - Everyone adds the game to Steam once: **Add a Game → Add a Non-Steam Game… → Browse → `BuyucuArena.exe`**, and always starts it from the Steam library. Started directly from the exe, the Steam overlay (Shift+Tab, invite dialog) does not open.
3. Host: start the game → **Lobi kur** → **Arkadaş davet et** (Steam overlay, Shift+Tab).
4. Friends: accept the invite from Steam; the game connects to the host automatically.

If Steam is not running the game falls back to local mode (host/join by IP). In the editor the game always uses local mode so Multiplayer Play Mode works; tick **Use Steam In Editor** on the `Bootstrap` object to test Steam there.

## Controls

| Input | Action |
|---|---|
| WASD | Move |
| Mouse | Camera |
| Space | Jump (press again in the air for a double jump) |
| Shift | Dodge |
| Sol tık (left click) | Spell slot 1 (default kit: "Ateş Topu") |
| Sağ tık (right click) | Spell slot 2 (default kit: "Patlama") |
| Q | Spell slot 3 (unlocks at level 3) |
| E | Spell slot 4 (unlocks at level 7) |
| F | Spell slot 5 (unlocks at level 12) |
| R | Ultimate spell (automatic at level 15) |
| Tab | Büyü Ağacı (open / close) |
| 1 / 2 / 3 | Switch test kit: Ateş / Buz / Fırtına |
| Esc | Close Büyü Ağacı if open; otherwise toggle the pause menu |

## Levels and skill points

Every match starts at level 1 and you level up by earning XP (damage, kills, assists, reactions, time). The HUD shows your level, an XP bar to the next level (**MAKS** at level 20) and, if you are far behind, your power level as `(güç N)`. Players who fall behind get a power floor and catch-up XP.

| Level | What changes |
|---|---|
| 1 | Sol tık and Sağ tık slots are available |
| 2–20 | Earn 1 skill point per level (19 total) |
| 3 | Q slot unlocks |
| 7 | E slot unlocks |
| 12 | F slot unlocks |
| 15 | Ultimate spell on **R** unlocks automatically, without spending points |
| 20 | Maximum level |

Open **Büyü Ağacı** with **Tab** to spend points. Each node offers two options; choose one, and take the node above before moving down its column. Q/E/F columns start with a spell choice. Right-click the taken option to release it and all nodes below it for a point refund. Hover a taken card to preview the release cascade. Level, points and the tree survive death, and the tree can be edited while dead.

Changing a slot's spell or its numbers puts that slot on a **5 s cooldown** (or keeps its current cooldown if longer). While the tree is open you can still move, but aiming and casting stop. The numbers live in the `ProgressionSettings` asset and each kit's skill tree.

Other players show `Lv N` above their heads.

## Training Area

A walled area inside the arena holds training dummies for solo testing. Dummies show a health bar and their active statuses above their heads, take damage, statuses and reactions like players, and heal back to full health shortly after you stop hitting them or when they reach 0.

## Elemental reactions

Spells apply statuses (Yanıyor, Islak, Üşümüş, Donmuş, Sersem); hitting a status with the right element triggers a reaction.

| Reaction | Trigger | Effect |
|---|---|---|
| **Parçalanma** | Donmuş + "Shatters" spell | +25 hasar, geri savrulma, Donmuş kalkar |
| **Erime** | Donmuş + Ateş | +15 hasar, Donmuş kalkar, Islak uygulanır |
| **Dondurma** | Üşümüş + Buz | Donmuş 1.5 s, Üşümüş kalkar |
| **Elektrik Çarpması** | Islak + Yıldırım | +10 hasar, Sersem 1 s, Islak kalkar |
| **Buhar Patlaması** | Yanıyor + Buz | Hedefe +15 hasar ve Islak; 3 m içindekilere 15 hasar ve Islak; Yanıyor kalkar |
| **Alev Fırtınası** | Yanan Zemin + Rüzgâr büyüsü patlaması | Alan büyür (x1.5), saniyede 12 hasar, süre 4 s'ye tazelenir |

## Running the tests

Close the Unity Editor, then:

```powershell
powershell -File tools/run-tests.ps1
```

Prints `total=… passed=… failed=…` and exits non-zero on failure. Results: `Logs/test-results.xml`.

## Docs

- Design: [`docs/superpowers/specs/2026-11-29-buyucu-arena-design.md`](docs/superpowers/specs/2026-11-29-buyucu-arena-design.md)
- Plans: [`docs/superpowers/plans/`](docs/superpowers/plans/)
- Third-party assets and licenses: [`CREDITS.md`](CREDITS.md)
