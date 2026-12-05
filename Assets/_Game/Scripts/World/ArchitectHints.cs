using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace ForgottenKhan
{
    // Immediate authored guidance, with optional asynchronous Gemini selection.
    public sealed class ArchitectHints : MonoBehaviour
    {
        [Serializable] private class Query { public string context; public int phase; public bool shieldHeld; }
        [Serializable] private class Reply { public string context, text, source; }
        private string endpoint, context, line;
        private bool neural, pending, visible;
        private float nextRequest;
        private int revision;
        private GUIStyle title, body;
        private AudioSource voice;
        private bool spoken, paused;
        private float speakAt;
        private readonly Dictionary<string, float> lastSpoken = new();

        private void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.volume = .78f;
            if (Uri.TryCreate(Environment.GetEnvironmentVariable("KHAN_AI_ENDPOINT"), UriKind.Absolute, out var uri)
                && uri.Scheme == "http" && uri.IsLoopback && uri.AbsolutePath == "/decide")
                endpoint = new UriBuilder(uri) { Path = "/hint", Query = "" }.Uri.AbsoluteUri;
        }

        public void Show(string state, string local, int phase, bool shieldHeld)
        {
            visible = true;
            if (context != state)
            {
                context = state; line = local; neural = false; revision++;
                voice.Stop(); paused = false; spoken = false;
                bool urgent = state == "pulse" || state == "tiles" || state == "scan" || state == "melee" || state == "time";
                speakAt = Time.unscaledTime + (urgent || endpoint == null ? 0f : .6f);
            }
            if (endpoint == null || pending || neural || spoken || Time.unscaledTime >= speakAt || Time.unscaledTime < nextRequest) return;
            nextRequest = Time.unscaledTime + 5f;
            pending = true;
            StartCoroutine(Fetch(new Query { context = state, phase = phase, shieldHeld = shieldHeld }, revision));
        }

        public void Hide()
        {
            if (!visible) return;
            visible = false; context = null; revision++;
            voice.Stop(); paused = false;
        }

        private void OnDisable()
        {
            Hide();
            StopAllCoroutines();
            pending = false;
        }

        private void LateUpdate()
        {
            if (!visible) return;
            bool gameplay = Cursor.lockState == CursorLockMode.Locked;
            if (!gameplay)
            {
                if (voice.isPlaying) { voice.Pause(); paused = true; }
                return;
            }
            if (paused) { voice.UnPause(); paused = false; }
            if (spoken || Time.unscaledTime < speakAt) return;
            spoken = true;
            if (lastSpoken.TryGetValue(context, out float last) && Time.unscaledTime - last < 15f) return;
            var clip = LoadVoice(line);
            if (!clip) return;
            voice.clip = clip;
            voice.Play();
            lastSpoken[context] = Time.unscaledTime;
        }

        private static AudioClip LoadVoice(string text)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text));
            string key = BitConverter.ToString(hash, 0, 8).Replace("-", "").ToLowerInvariant();
            return Resources.Load<AudioClip>("ArchitectHints/" + key);
        }

        private IEnumerator Fetch(Query query, int version)
        {
            using var request = new UnityWebRequest(endpoint, "POST");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(query)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.redirectLimit = 0;
            request.timeout = 3;
            yield return request.SendWebRequest();
            pending = false;
            if (!visible || spoken || version != revision || request.result != UnityWebRequest.Result.Success) yield break;
            Reply reply = null;
            try { reply = JsonUtility.FromJson<Reply>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (reply == null || reply.context != context || reply.source != "model" ||
                string.IsNullOrWhiteSpace(reply.text) || reply.text.Length > 180 || !LoadVoice(reply.text)) yield break;
            line = reply.text;
            neural = true;
            Debug.Log("ARCHITECT GEMINI HINT · " + context);
        }

        private void OnGUI()
        {
            if (!visible || Event.current.type != EventType.Repaint || Cursor.lockState != CursorLockMode.Locked) return;
            float w = Screen.width, h = Screen.height;
            float width = Mathf.Min(w * .74f, 680f);
            var panel = new Rect((w-width)*.5f, h*.23f, width, Mathf.Clamp(h*.105f, 65f, 100f));
            title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(.38f, 1f, .78f) } };
            body ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = true,
                normal = { textColor = new Color(.88f, 1f, .96f) } };
            title.fontSize = Mathf.Clamp((int)h/52, 13, 20);
            body.fontSize = Mathf.Clamp((int)h/42, 15, 25);
            int depth = GUI.depth; GUI.depth = -125;
            AshHudStyle.Fill(panel, new Color(.008f,.035f,.038f,.94f));
            AshHudStyle.Fill(new Rect(panel.x, panel.y, 3, panel.height), new Color(.25f,1f,.72f));
            GUI.Label(new Rect(panel.x+12,panel.y+3,panel.width-24,24), neural ? "АРХИТЕКТОР  ·  GEMINI" : "АРХИТЕКТОР  ·  СВЯЗЬ", title);
            GUI.Label(new Rect(panel.x+12,panel.y+26,panel.width-24,panel.height-29), line, body);
            GUI.depth = depth;
        }
    }
}
