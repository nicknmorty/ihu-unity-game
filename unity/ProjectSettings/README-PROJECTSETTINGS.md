# ProjectSettings note

This folder intentionally ships nearly empty (only `ProjectVersion.txt`, which is a
placeholder so Unity Hub recognizes the folder as a project).

When you open `unity/` in Unity Hub with ANY modern editor (Unity 2022.3 LTS or Unity 6),
Hub will warn that the project was saved with a different version and offer to open/upgrade
anyway. **Say yes / "Open with <your version>"** — Unity will regenerate every missing
ProjectSettings asset with sane defaults. Nothing in this game depends on hand-tuned
project settings.

After first open, optionally set in Edit > Project Settings > Player:
- Company/Product name: IHU / IHU Case Files
- Default fullscreen resolution: 2560x1440 (the UI is built for 1440p but scales).
