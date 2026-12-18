using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace EmpathyBytes.Buzz
{
    /// <summary>
    /// Talk to Buzz: records the headset mic (up to 8 s), sends the WAV to the relay's /transcribe endpoint
    /// (Whisper on Cloudflare Workers AI) and hands the text to onText.
    /// </summary>
    public class BuzzVoice : MonoBehaviour
    {
        public bool Recording { get; private set; }
        public Action<string> OnStatus;     // "Listening...", "Thinking...", errors
        public Action<string> OnText;       // the recognised question
        public Action OnStopped;            // recording ended (button label reset)

        private AudioClip clip;
        private float startTime;
        private const int Rate = 16000, MaxSeconds = 8;

        public void Toggle()
        {
            if (Recording) { StopAndSend(); return; }
            if (!BuzzRelay.Configured) { OnStatus?.Invoke("Voice needs the Buzz relay set up first."); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                OnStatus?.Invoke("Allow the microphone, then press Speak again.");
                return;
            }
#endif
            if (Microphone.devices.Length == 0) { OnStatus?.Invoke("I can't find a microphone."); return; }
            clip = Microphone.Start(null, false, MaxSeconds, Rate);
            startTime = Time.time;
            Recording = true;
            OnStatus?.Invoke("Listening... press Stop when you're done.");
        }

        private void Update()
        {
            if (Recording && Time.time - startTime >= MaxSeconds) StopAndSend();
        }

        private void StopAndSend()
        {
            int samples = Microphone.GetPosition(null);
            Microphone.End(null);
            Recording = false;
            OnStopped?.Invoke();
            if (clip == null || samples < Rate / 2) { OnStatus?.Invoke("I didn't hear anything. Try again!"); return; }
            var data = new float[samples];
            clip.GetData(data, 0);
            StartCoroutine(Send(ToWav(data)));
        }

        private IEnumerator Send(byte[] wav)
        {
            OnStatus?.Invoke("Thinking...");
            using (var www = new UnityWebRequest(BuzzRelay.Url + "/transcribe", "POST"))
            {
                www.uploadHandler = new UploadHandlerRaw(wav);
                www.downloadHandler = new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "audio/wav");
                www.SetRequestHeader("x-buzz-token", BuzzRelay.Token);
                yield return www.SendWebRequest();
                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("Buzz: transcribe failed (" + www.responseCode + " " + www.error + ") " + www.downloadHandler.text);
                    OnStatus?.Invoke("I couldn't hear that. Try again!");
                    yield break;
                }
                var r = JsonUtility.FromJson<Reply>(www.downloadHandler.text);
                string text = r != null ? (r.text ?? "").Trim() : "";
                Debug.Log("Buzz: heard \"" + text + "\"");
                if (text.Length == 0) { OnStatus?.Invoke("I didn't catch that. Try again!"); yield break; }
                OnText?.Invoke(text);
            }
        }

        [Serializable] private class Reply { public string text; }

        private static byte[] ToWav(float[] samples)
        {
            int n = samples.Length;
            var bytes = new byte[44 + n * 2];
            void W(int o, string s) { for (int i = 0; i < s.Length; i++) bytes[o + i] = (byte)s[i]; }
            void I32(int o, int v) { BitConverter.GetBytes(v).CopyTo(bytes, o); }
            void I16(int o, short v) { BitConverter.GetBytes(v).CopyTo(bytes, o); }
            W(0, "RIFF"); I32(4, 36 + n * 2); W(8, "WAVE"); W(12, "fmt "); I32(16, 16); I16(20, 1); I16(22, 1);
            I32(24, Rate); I32(28, Rate * 2); I16(32, 2); I16(34, 16); W(36, "data"); I32(40, n * 2);
            for (int i = 0; i < n; i++) I16(44 + i * 2, (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
            return bytes;
        }
    }
}
