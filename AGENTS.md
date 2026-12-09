# SaucerAnts

SaucerAnts is an iOS-first Unity 6 puzzle. `Assets/Scenes/KarincaAtolyesi.unity` is the single playable scene and contains the one-level Karınca Geçidi game. It uses portrait orientation, native touch input and the iOS safe area.

- `Assets/Scripts/AntPassage/AntPassagePuzzle.cs` defines Yaprak Altı, in-board exits, waiting formations and animal encounters.
- `Assets/Scripts/AntPassage/AntPassageGame.cs` draws the game UI and handles input and replay. Its motion partial plays the hole jump, UFO transfer, formation walk and animal attacks.
- `Assets/Resources/AntPassage` contains the ant and exit sprites from the standalone HTML and the animal sprites for the Unity encounter.
- `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` specify the Unity version and package dependencies.
- The original flight prototype is archived in `Prototypes/Flight`.

## Codex roles

When the user requests delegation, choose the role for the assigned scope.

| Role | Scope |
| --- | --- |
| [architecture](.codex/agents/architecture.toml) | Read-only change impact and Unity architecture |
| [gameplay](.codex/agents/gameplay.toml) | Controls, simulation, and gameplay state |
| [unity_presentation](.codex/agents/unity_presentation.toml) | Scenes, assets, visuals, HUD, and camera |
| [qa](.codex/agents/qa.toml) | Compile checks, gameplay regressions, and visual verification |
| [reviewer](.codex/agents/reviewer.toml) | Independent read-only review |
