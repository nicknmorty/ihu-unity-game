using System.IO;
using UnityEngine;

namespace IHU.Data
{
    // Loads the case JSON from StreamingAssets. Desktop-only draft: direct file
    // read is fine on Windows/macOS/Linux standalone + editor (StreamingAssets
    // is a real folder there; Android would need UnityWebRequest, out of scope).
    public static class CaseLoader
    {
        public const string DefaultCaseFileName = "case-blackout-buffet.json";

        public static CaseFile Load(string fileName)
        {
            string path = Path.Combine(Application.streamingAssetsPath, fileName);
            if (!File.Exists(path))
            {
                Debug.LogError("IHU: case file not found: " + path);
                return null;
            }
            try
            {
                var caseFile = JsonUtility.FromJson<CaseFile>(File.ReadAllText(path));
                if (caseFile == null || string.IsNullOrEmpty(caseFile.caseId))
                {
                    Debug.LogError("IHU: case file parsed empty/invalid: " + path);
                    return null;
                }
                Debug.Log("IHU: loaded case '" + caseFile.title + "' (" + caseFile.caseId + ")");
                return caseFile;
            }
            catch (System.Exception e)
            {
                Debug.LogError("IHU: case file parse error: " + e.Message);
                return null;
            }
        }
    }
}
