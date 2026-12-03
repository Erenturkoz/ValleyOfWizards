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
3. Host: start the game → **Lobi kur** → **Arkadaş davet et** (Steam overlay, Shift+Tab).
4. Friends: accept the invite from Steam; the game connects to the host automatically.

If Steam is not running the game falls back to local mode (host/join by IP). In the editor the game always uses local mode so Multiplayer Play Mode works; tick **Use Steam In Editor** on the `Bootstrap` object to test Steam there.

## Controls

| Input | Action |
|---|---|
| WASD | Move |
| Mouse | Camera |
| Space / Shift | Dodge |
| Left click | "Ateş Topu" (Fireball) |
| Right click / Q | "Patlama" (Blast) |
| Esc | Release the cursor |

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
