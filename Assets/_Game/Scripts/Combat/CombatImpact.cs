using UnityEngine;

namespace ForgottenKhan
{
    public sealed class CombatImpact : MonoBehaviour
    {
        private AudioSource audioSource;
        private AudioClip thud;
        private AudioClip clang;
        private Transform cameraRig;
        private AssassinMovement movement;
        private float frameResume;
        private float shakeUntil;
        private float shakeStrength;
        private float previousScale;
        private float ownedScale;
        private bool ownsPause;
        private const float ShakeDuration = 0.14f;

        public void Configure(Transform playerCamera)
        {
            cameraRig = playerCamera;
            movement = GetComponent<AssassinMovement>();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            thud = MakeSound(false);
            clang = MakeSound(true);
        }

        public void Play(float pause, float strength, bool parried = false)
        {
            float now = Time.unscaledTime;
            if (!ownsPause && Time.timeScale > 0f)
            {
                previousScale = Time.timeScale;
                ownsPause = true;
                ownedScale = strength >= .048f && !parried ? previousScale * .18f : 0f;
                Time.timeScale = ownedScale;
            }

            if (ownsPause)
                frameResume = Mathf.Max(frameResume, now + (ownedScale > 0f ? Mathf.Max(pause, .16f) : pause));
            shakeUntil = now + ShakeDuration;
            shakeStrength = strength;
            audioSource.PlayOneShot(parried ? clang : thud, Mathf.Clamp01(strength * 14f));
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (ownsPause && now >= frameResume)
                Resume();

            if (cameraRig == null)
                return;

            float decay = Mathf.Clamp01((shakeUntil - now) / ShakeDuration);
            var offset = new Vector3(Mathf.Sin(now * 103f), Mathf.Cos(now * 127f), 0f);
            cameraRig.localPosition = movement.CameraBasePosition + offset * (shakeStrength * decay);
        }

        public void Clear()
        {
            Resume();
            shakeUntil = 0f;
            if (cameraRig != null)
                cameraRig.localPosition = movement.CameraBasePosition;
        }

        private void Resume()
        {
            if (ownsPause && Mathf.Approximately(Time.timeScale, ownedScale))
                Time.timeScale = previousScale;
            ownsPause = false;
            frameResume = 0f;
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            Destroy(thud);
            Destroy(clang);
        }

        private static AudioClip MakeSound(bool metallic)
        {
            const int sampleRate = 22050;
            var samples = new float[metallic ? 3500 : 2200];
            var noise = new System.Random(17);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float attack = Mathf.Min(1f, i / 36f);
                float tail = 1f - i / (float)samples.Length;
                float tone = metallic
                    ? 0.30f * Mathf.Sin(2f * Mathf.PI * 820f * time) + 0.18f * Mathf.Sin(2f * Mathf.PI * 1330f * time)
                    : 0.58f * Mathf.Sin(2f * Mathf.PI * (105f * time - 155f * time * time));
                float grit = ((float)noise.NextDouble() * 2f - 1f) * 0.28f * Mathf.Exp(-time * 65f);
                samples[i] = (tone + grit) * attack * tail * tail;
            }

            AudioClip clip = AudioClip.Create(metallic ? "Prototype parry" : "Prototype impact", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
