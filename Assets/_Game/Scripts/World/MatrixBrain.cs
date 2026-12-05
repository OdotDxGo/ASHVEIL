using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ForgottenKhan
{
    // Selects only authored gameplay moves. MatrixKeeper remains the authority
    // for timing, shields, puzzle transitions and damage.
    public sealed class MatrixBrain : MonoBehaviour
    {
        public enum Move { Pulse, Melee, Tiles, Scan }
        [Serializable] public sealed class Profile
        {
            public int attempts, samples, reflections, dashes;
            public float near, shield, movement;
        }
        [Serializable] public sealed class Observation
        {
            public int phase, cycle, samples, attempts, reflections, dashes;
            public float distance, near, shield, movement;
            public bool coreOpen, pulseDue, meleeAllowed;
            public string previous;
        }
        [Serializable] private sealed class Decision { public string move; public string source; }
        #if ASH_HUD_CHECK
        private const string MemoryKey = "khan.matrix.brain.v1.test";
        #else
        private const string MemoryKey = "khan.matrix.brain.v1";
        #endif
        private Profile historical = new();
        private Profile current = new();
        private Vector3 lastPosition;
        private bool hadDash, hasPosition;
        private float sampleAt;
        private int nonPulse;
        private Move? lastMove, advice;
        private int adviceCycle;
        private int requestedCycle = -1;
        private CancellationTokenSource request;
        private static readonly HttpClient Client = new(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        })
        {
            Timeout = TimeSpan.FromSeconds(2),
            MaxResponseContentBufferSize = 1024
        };
        private string endpoint;
        public string Source { get; private set; } = "LOCAL";
        public int Attempts => historical.attempts;
        public Profile Current => current;

        public void Initialize()
        {
            try { historical = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(MemoryKey, "")) ?? new Profile(); }
            catch (ArgumentException) { historical = new Profile(); }
            // The optional GPU service is accessed through an explicitly configured
            // localhost SSH tunnel. No internet requests in normal/offline builds.
            string configured = Environment.GetEnvironmentVariable("KHAN_AI_ENDPOINT");
            if (Uri.TryCreate(configured, UriKind.Absolute, out var uri) &&
                uri.Scheme == "http" && uri.IsLoopback && uri.AbsolutePath == "/decide")
                endpoint = configured;
        }

        public void BeginAttempt()
        {
            Remember();
            current = new Profile();
            lastMove = null; advice = null; nonPulse = 0;
            requestedCycle = -1;
            hasPosition = hadDash = false; sampleAt = 0f;
            CancelRequest();
        }

        public void Observe(Vector3 position, float distance, bool shield, bool dash)
        {
            if (dash && !hadDash) current.dashes++;
            hadDash = dash;
            float now = Time.time;
            if (now < sampleAt) return;
            float delta = hasPosition ? Vector3.Distance(position, lastPosition) : 0f;
            current.samples++;
            float n = current.samples;
            current.near += ((distance < 3.6f ? 1f : 0f) - current.near) / n;
            current.shield += ((shield ? 1f : 0f) - current.shield) / n;
            current.movement += (Mathf.Clamp01(delta / 1.15f) - current.movement) / n;
            lastPosition = position; hasPosition = true; sampleAt = now + .25f;
        }

        public void Reflected() => current.reflections++;

        public void Remember()
        {
            if (current.samples < 8) return;
            float weight = historical.samples > 0 ? .35f : 1f;
            historical.near = Mathf.Lerp(historical.near, current.near, weight);
            historical.shield = Mathf.Lerp(historical.shield, current.shield, weight);
            historical.movement = Mathf.Lerp(historical.movement, current.movement, weight);
            historical.samples = Mathf.Min(10000, historical.samples + current.samples);
            historical.reflections = Mathf.Max(0, Mathf.RoundToInt(Mathf.Lerp(historical.reflections, current.reflections, weight)));
            historical.dashes = Mathf.Max(0, Mathf.RoundToInt(Mathf.Lerp(historical.dashes, current.dashes, weight)));
            historical.attempts++;
            PlayerPrefs.SetString(MemoryKey, JsonUtility.ToJson(historical));
            PlayerPrefs.Save();
            current.samples = 0;
        }

        public Observation Snapshot(int phase, int cycle, float distance, bool coreOpen)
        {
            float weight = historical.samples > 0 ? Mathf.Clamp01(current.samples / 24f) : 1f;
            return new Observation
            {
                phase = phase, cycle = cycle, distance = distance, coreOpen = coreOpen,
                samples = current.samples, attempts = historical.attempts,
                near = Mathf.Lerp(historical.near, current.near, weight),
                shield = Mathf.Lerp(historical.shield, current.shield, weight),
                movement = Mathf.Lerp(historical.movement, current.movement, weight),
                reflections = current.reflections + historical.reflections,
                dashes = current.dashes + historical.dashes,
                pulseDue = !coreOpen && nonPulse >= 2,
                meleeAllowed = distance <= 3.4f,
                previous = lastMove?.ToString() ?? ""
            };
        }

        public static Move Predict(Observation o, Move? previous)
        {
            if (o.pulseDue) return Move.Pulse;
            if (o.samples < 8 && o.attempts == 0 && previous == null) return Move.Pulse;
            float[] score =
            {
                .95f + Mathf.Clamp01(o.distance / 8f) * .25f - o.shield * .45f - Mathf.Min(3,o.reflections) * .12f,
                o.meleeAllowed ? .8f + o.near * .55f : -100f,
                .75f + (1f - o.movement) * .45f + o.shield * .25f,
                .72f + o.movement * .52f + Mathf.Min(4,o.dashes) * .04f
            };
            if (previous.HasValue) score[(int)previous.Value] -= .47f;
            int best = 0;
            for (int i = 1; i < score.Length; i++) if (score[i] > score[best]) best = i;
            return (Move)best;
        }

        public Move Choose(Observation live)
        {
            Move choice = Predict(live, lastMove);
            Source = "LOCAL";
            if (advice.HasValue && adviceCycle == live.cycle && Allowed(live, advice.Value))
            { choice = advice.Value; Source = "GPU"; }
            advice = null;
            if (choice == Move.Pulse) nonPulse = 0; else nonPulse++;
            lastMove = choice;
            return choice;
        }

        private static bool Allowed(Observation o, Move m) =>
            (!o.pulseDue || m == Move.Pulse) && (o.meleeAllowed || m != Move.Melee) &&
            (o.pulseDue || o.previous != m.ToString());

        public void RequestAdvice(Observation observation)
        {
            if (endpoint == null || request != null || requestedCycle == observation.cycle) return;
            if (observation.cycle % 5 == 0) return;
            requestedCycle = observation.cycle;
            StartCoroutine(Fetch(observation));
        }
        private System.Collections.IEnumerator Fetch(Observation observation)
        {
            var req = new CancellationTokenSource();
            request = req;
            var task = FetchAsync(endpoint, JsonUtility.ToJson(observation), req.Token);
            while (!task.IsCompleted) yield return null;
            if (request != req) yield break;
            if (task.Status == TaskStatus.RanToCompletion && task.Result != null)
            {
                Decision reply = null;
                try { reply = JsonUtility.FromJson<Decision>(task.Result); } catch (ArgumentException) { }
                if (reply != null && reply.source == "model" &&
                    Enum.TryParse<Move>(reply.move, true, out var parsed) && Enum.IsDefined(typeof(Move), parsed) && Allowed(observation, parsed))
                { advice = parsed; adviceCycle = observation.cycle; }
            }
            request = null; req.Dispose();
        }
        private static async Task<string> FetchAsync(string url, string json, CancellationToken token)
        {
            try
            {
                using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                using var result = await Client.PostAsync(url, content, token).ConfigureAwait(false);
                return result.IsSuccessStatusCode ? await result.Content.ReadAsStringAsync().ConfigureAwait(false) : null;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is InvalidOperationException)
            { return null; }
        }
        private void CancelRequest()
        {
            if (request == null) return;
            var old = request; request = null; old.Cancel(); old.Dispose();
        }
        private void OnDestroy() { Remember(); CancelRequest(); }
    }
}
