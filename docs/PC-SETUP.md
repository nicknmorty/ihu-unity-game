# PC Setup Guide — IHU Unity Game

## Requirements

- Windows 11
- Unity Hub with Unity 6 (LTS) or later (whichever is installed on your dev machine)
- Git (to clone the repo)

## Clone

```
git clone <repo-url>
cd ihu-unity-game
```

## Open in Unity Hub

1. Open Unity Hub.
2. Click **Add** and select the `unity/` subfolder inside the repo root.
3. Unity Hub will detect the project and list it. Open it.
4. On first open, Unity will import assets and compile scripts. This takes 1-3 minutes.
5. The scene `Assets/Scenes/Main.unity` is the entry point.

## Running the Game

- Hit **Play** in the Unity Editor to run in the editor.
- The game bootstraps from `GameBootstrap.cs`, which loads the case file from `StreamingAssets/case-blackout-buffet.json`.
- If the main scene is not loaded, open it from `Assets/Scenes/Main.unity`.

## Case Content

- Source case JSON: `content/case-blackout-buffet.json`
- Unity runtime copy: `unity/Assets/StreamingAssets/case-blackout-buffet.json`
- These must be kept in sync. When editing case content, always copy to StreamingAssets.
- **Never edit the StreamingAssets copy directly** — always edit `content/` and copy.

## Audio

- Audio stingers live in `unity/Assets/StreamingAssets/audio/`.
- Stinger references in the case JSON use relative paths from StreamingAssets (e.g., `audio/chaz.mp3`).
- No audio is required for the draft to boot; missing audio is gracefully handled.

## Troubleshooting

- **Case file not found**: Ensure `unity/Assets/StreamingAssets/case-blackout-buffet.json` exists.
- **Compile errors on first open**: Unity 2D URP packages may need to be resolved. Let Unity Package Manager resolve dependencies.
- **Blank screen after play**: Check the Console for IHU: case file errors. The case JSON may have a parse issue (run P6 sanity check).
- **Missing scripts**: The project must be opened from the `unity/` folder, not the repo root.
