using System.IO;
using UnityEngine;

namespace IHU.Core
{
    // Single-slot JSON save. GameState is fully serializable by design, so
    // save/load is a straight JsonUtility round-trip.
    public static class SaveSystem
    {
        static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, "ihu-save.json"); }
        }

        public static bool HasSave()
        {
            return File.Exists(SavePath);
        }

        public static void Save(GameState state)
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(state, true));
                Debug.Log("IHU: saved to " + SavePath);
            }
            catch (System.Exception e)
            {
                Debug.LogError("IHU: save failed: " + e.Message);
            }
        }

        public static GameState Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                var state = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                return state;
            }
            catch (System.Exception e)
            {
                Debug.LogError("IHU: load failed: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (System.Exception e) { Debug.LogWarning("IHU: delete save failed: " + e.Message); }
        }
    }
}
