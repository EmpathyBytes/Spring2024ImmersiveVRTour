using UnityEngine;

namespace EmpathyBytes.Buzz
{
    /// <summary>
    /// Reads Resources/Buzz/BuzzRelay.txt (line 1 = relay URL, line 2 = token). The file is git-ignored.
    /// When present, Buzz talks to the relay (Cloudflare Worker) instead of holding an API key on the headset.
    /// </summary>
    public static class BuzzRelay
    {
        private static bool loaded;
        private static string url, token;

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            var ta = Resources.Load<TextAsset>("Buzz/BuzzRelay");
            if (ta == null) return;
            var lines = ta.text.Split('\n');
            if (lines.Length >= 2) { url = lines[0].Trim().TrimEnd('/'); token = lines[1].Trim(); }
        }

        public static bool Configured { get { Load(); return !string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(token); } }
        public static string Url { get { Load(); return url; } }
        public static string Token { get { Load(); return token; } }
    }
}
