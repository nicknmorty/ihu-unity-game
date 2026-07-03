using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IHU.EditorTools
{
    // Editor conveniences. The game self-assembles at runtime (see
    // IHU.Core.Bootstrap), so the scene only needs to exist and be in Build
    // Settings — these menu items make that a one-click, self-healing step.
    public static class IHUSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("IHU/Build Game Scene")]
        public static void BuildGameScene()
        {
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Directory.CreateDirectory("Assets/Scenes");
            }

            // The runtime Bootstrap builds everything; the scene stays minimal.
            // We only guarantee a camera exists for editor comfort.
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

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();
            ValidateCaseJson();
            Debug.Log("IHU: game scene ready at " + ScenePath + ". Press Play.");
        }

        [MenuItem("IHU/Validate Case JSON")]
        public static void ValidateCaseJsonMenu()
        {
            ValidateCaseJson();
        }

        static void AddSceneToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
                if (s.path == ScenePath) { s.enabled = true; EditorBuildSettings.scenes = scenes.ToArray(); return; }
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void ValidateCaseJson()
        {
            string path = Path.Combine(Application.streamingAssetsPath, IHU.Data.CaseLoader.DefaultCaseFileName);
            if (!File.Exists(path))
            {
                Debug.LogError("IHU: MISSING case file: " + path);
                return;
            }
            var c = JsonUtility.FromJson<IHU.Data.CaseFile>(File.ReadAllText(path));
            if (c == null || string.IsNullOrEmpty(c.caseId))
            {
                Debug.LogError("IHU: case JSON failed to parse: " + path);
                return;
            }

            int problems = 0;
            // Every dialogue jump target must exist.
            if (c.dialogues != null)
            {
                foreach (var tree in c.dialogues)
                {
                    if (tree.nodes == null) continue;
                    var ids = new HashSet<string>();
                    foreach (var n in tree.nodes) ids.Add(n.id);
                    System.Action<string, string> check = delegate (string target, string where)
                    {
                        if (string.IsNullOrEmpty(target) || target == "end") return;
                        if (!ids.Contains(target))
                        {
                            Debug.LogError("IHU: dangling dialogue target '" + target + "' in " + tree.id + " (" + where + ")");
                            problems++;
                        }
                    };
                    check(tree.entryNode, "entryNode");
                    if (tree.entryOverrides != null)
                        foreach (var o in tree.entryOverrides) check(o.node, "entryOverride");
                    foreach (var n in tree.nodes)
                    {
                        check(n.autoNext, "autoNext of " + n.id);
                        if (n.choices != null)
                            foreach (var ch in n.choices) check(ch.next, "choice in " + n.id);
                    }
                }
            }
            // Suspect dialogue trees + evidence-response nodes must exist.
            if (c.suspects != null)
            {
                foreach (var s in c.suspects)
                {
                    var tree = FindTree(c, s.dialogue);
                    if (tree == null)
                    {
                        Debug.LogError("IHU: suspect " + s.id + " points at missing dialogue tree " + s.dialogue);
                        problems++;
                        continue;
                    }
                    var ids = new HashSet<string>();
                    if (tree.nodes != null) foreach (var n in tree.nodes) ids.Add(n.id);
                    if (!string.IsNullOrEmpty(s.defaultEvidenceNode) && !ids.Contains(s.defaultEvidenceNode))
                    { Debug.LogError("IHU: suspect " + s.id + " defaultEvidenceNode missing"); problems++; }
                    if (s.evidenceResponses != null)
                        foreach (var r in s.evidenceResponses)
                            if (!ids.Contains(r.node))
                            { Debug.LogError("IHU: suspect " + s.id + " evidenceResponse node '" + r.node + "' missing"); problems++; }
                }
            }
            // Accusation sanity.
            if (c.accusation == null) { Debug.LogError("IHU: no accusation block"); problems++; }
            else
            {
                bool methodOk = false;
                if (c.accusation.methods != null)
                    foreach (var m in c.accusation.methods) if (m.id == c.accusation.methodId) methodOk = true;
                if (!methodOk) { Debug.LogError("IHU: accusation.methodId not in methods list"); problems++; }
            }

            if (problems == 0)
                Debug.Log("IHU: case JSON validated clean — " + c.title +
                    " (" + (c.dialogues != null ? c.dialogues.Length : 0) + " trees, " +
                    (c.evidence != null ? c.evidence.Length : 0) + " evidence items)");
            else
                Debug.LogError("IHU: case JSON has " + problems + " problem(s) — see errors above.");
        }

        static IHU.Data.DialogueTree FindTree(IHU.Data.CaseFile c, string id)
        {
            if (c.dialogues == null) return null;
            foreach (var d in c.dialogues) if (d.id == id) return d;
            return null;
        }
    }
}
