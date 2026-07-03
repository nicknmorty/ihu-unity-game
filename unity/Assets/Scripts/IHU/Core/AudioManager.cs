using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace IHU.Core
{
    // Plays the reused character MP3 stingers from StreamingAssets/audio.
    // Uses UnityWebRequestMultimedia with a file:// URI — this is a LOCAL file
    // read, not a network call (runtime networking is banned by the spec).
    public class AudioManager : MonoBehaviour
    {
        AudioSource _source;
        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.volume = 0.9f;
        }

        public void PlayStinger(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            AudioClip cached;
            if (_cache.TryGetValue(fileName, out cached))
            {
                if (cached != null) _source.PlayOneShot(cached);
                return;
            }
            StartCoroutine(LoadAndPlay(fileName));
        }

        IEnumerator LoadAndPlay(string fileName)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "audio", fileName);
            if (!File.Exists(path))
            {
                Debug.LogWarning("IHU: stinger missing (non-fatal): " + path);
                _cache[fileName] = null;
                yield break;
            }
            string uri = new System.Uri(path).AbsoluteUri;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("IHU: stinger load failed (non-fatal): " + req.error);
                    _cache[fileName] = null;
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                _cache[fileName] = clip;
                if (clip != null) _source.PlayOneShot(clip);
            }
        }
    }
}
