using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace EmpathyBytes.Buzz
{
    /// <summary>Speaks Buzz's replies out loud: asks the relay's /speak endpoint (Cloudflare Workers AI) for an MP3 and plays it.</summary>
    public class BuzzSpeech : MonoBehaviour
    {
        public static bool Enabled = true;
        /// <summary>Playback speed of Buzz's voice (1 = as generated). Raises pitch slightly too; 1.1 reads like a natural talking pace.</summary>
        public static float Pace = 1.1f;
        private AudioSource source;
        private Coroutine running;
        private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        [System.Serializable] private class SpeakReq { public string text; }

        /// <summary>Starts speaking. Returns true if speech was started; onStart then fires the moment the first audio is ready (or if it fails), so the caller can show the bubble in sync with the voice.</summary>
        public static bool Say(GameObject host, string text, System.Action onStart = null)
        {
            if (!Enabled || !BuzzRelay.Configured || host == null || string.IsNullOrWhiteSpace(text)) return false;
            var sp = host.GetComponent<BuzzSpeech>();
            if (sp == null) sp = host.AddComponent<BuzzSpeech>();
            sp.Speak(text.Trim(), onStart);
            return true;
        }

        public static void Stop(GameObject host)
        {
            var sp = host != null ? host.GetComponent<BuzzSpeech>() : null;
            if (sp != null) sp.StopSpeaking();
        }

        public void StopSpeaking()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            if (source != null) source.Stop();
        }

        private void Speak(string text, System.Action onStart)
        {
            StopSpeaking();
            running = StartCoroutine(Run(text, onStart));
        }

        // Splits a reply into sentence chunks (the first one short, so audio starts sooner).
        private static List<string> Chunks(string text)
        {
            var parts = System.Text.RegularExpressions.Regex.Split(text, @"(?<=[.!?])\s+");
            var list = new List<string>(); string cur = "";
            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part)) continue;
                cur = cur.Length == 0 ? part : cur + " " + part;
                // The first chunk is kept very short (the first sentence, or its first clause) so the voice starts almost immediately; later ones are grouped.
                if (list.Count == 0 && cur.Length > 45)
                {
                    int comma = cur.IndexOf(',', 12);
                    if (comma > 0 && comma < cur.Length - 8) { list.Add(cur.Substring(0, comma + 1)); cur = cur.Substring(comma + 1).Trim(); }
                }
                int minLen = list.Count == 0 ? 12 : 120;
                if (cur.Length >= minLen) { list.Add(cur); cur = ""; }
            }
            if (cur.Length > 0) list.Add(cur);
            return list;
        }

        private IEnumerator Fetch(string text, System.Action<AudioClip> done)
        {
            AudioClip clip;
            if (cache.TryGetValue(text, out clip)) { done(clip); yield break; }
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new SpeakReq { text = text }));
            using (var req = new UnityWebRequest(BuzzRelay.Url + "/speak", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerAudioClip(BuzzRelay.Url + "/speak", AudioType.MPEG);
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("x-buzz-token", BuzzRelay.Token);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("Buzz: speech failed: " + req.error + " " + req.downloadHandler?.text);
                    done(null); yield break;
                }
                clip = DownloadHandlerAudioClip.GetContent(req);
            }
            if (clip != null) { if (cache.Count > 60) cache.Clear(); cache[text] = clip; }
            done(clip);
        }

        private IEnumerator Run(string text, System.Action onStart)
        {
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0f;
                source.playOnAwake = false;
                source.volume = 1f;
            }
            var chunks = Chunks(text);
            AudioClip next = null; bool nextDone = false;
            for (int i = 0; i < chunks.Count; i++)
            {
                AudioClip clip = null; bool ready = false;
                if (i == 0) StartCoroutine(Fetch(chunks[0], c => { clip = c; ready = true; }));
                // (chunk i+1 is requested while chunk i plays, below)
                if (i == 0)
                {
                    float t0 = Time.time;
                    while (!ready && Time.time - t0 < 8f) yield return null;      // give up after 8 s and just show the text
                }
                else { while (!nextDone) yield return null; clip = next; }
                nextDone = false; next = null;
                if (i + 1 < chunks.Count) StartCoroutine(Fetch(chunks[i + 1], c => { next = c; nextDone = true; }));
                else nextDone = true;
                if (i == 0 && onStart != null) { var cb = onStart; onStart = null; cb(); }   // bubble appears exactly as the voice starts
                if (clip == null) break;
                source.clip = clip;
                source.pitch = Pace;
                source.Play();
                Debug.Log("Buzz: speaking chunk " + (i + 1) + "/" + chunks.Count + " (" + clip.length.ToString("F1") + "s)");
                while (source.isPlaying) yield return null;
            }
            running = null;
        }
    }
}
