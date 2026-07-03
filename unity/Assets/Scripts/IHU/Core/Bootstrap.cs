using UnityEngine;

namespace IHU.Core
{
    // Self-assembling entry point. The shipped scene is intentionally almost
    // empty; this hook runs before the first scene loads and constructs the
    // whole game (camera, controller, UI) from code. That means the project
    // works from a nearly-empty scene with zero inspector wiring and no
    // brittle hand-authored scene/prefab YAML.
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (GameController.Instance != null) return;

            // Camera (UI is ScreenSpaceOverlay, but we still want a camera for
            // the clear color + an AudioListener).
            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
                camGo.AddComponent<AudioListener>();
            }

            var root = new GameObject("IHU");
            root.AddComponent<GameController>();          // Awake runs: loads case JSON
            root.AddComponent<IHU.UI.UIManager>();        // Awake/Start: builds all UI
        }
    }
}
