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
