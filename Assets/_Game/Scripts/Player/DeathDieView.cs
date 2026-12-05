using System.Collections.Generic;
using UnityEngine;

namespace ForgottenKhan
{
    internal sealed class DeathDieView
    {
        private const int DieLayer = 31;
        private readonly GameObject studio;
        private readonly Camera camera;
        private readonly Transform die;
        private readonly AudioSource audio;
        private readonly AudioClip rattle;
        private readonly bool ownsRattle;
        private readonly AudioClip dombra;
        private readonly RenderTexture image;
        private readonly Dictionary<string, Material> finishes = new();
        private readonly Transform[] faces = new Transform[21];
        private Quaternion outstanding;
        private Quaternion landing;

        public Texture Image => image;

        public DeathDieView(Material template)
        {
            studio = new GameObject("Death die studio");
            studio.transform.position = new Vector3(1024, 1024, 1024);

            var cameraObject = new GameObject("Death die camera");
            cameraObject.transform.SetParent(studio.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 0, -4.5f);
            camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.012f,.045f,.031f,0f);
            camera.cullingMask = 1 << DieLayer;
            camera.orthographic = true;
            camera.orthographicSize = 1.32f;
            camera.farClipPlane = 12;
            image = new RenderTexture(512, 512, 24) { name = "Death die render", antiAliasing = 2 };
            camera.targetTexture = image;

            audio = studio.AddComponent<AudioSource>();
            audio.spatialBlend = 0f;
            audio.playOnAwake = false;
            rattle = Resources.Load<AudioClip>("PlayerAudio/DiceRoll");
            if (!rattle) { rattle = MakeSound(false); ownsRattle = true; }
            dombra = MakeSound(true);
            AddLight("Amber key", new Vector3(2, 3, -3), new Color(1f, .80f, .59f), 1.1f);
            AddLight("Blue rim", new Vector3(-3, 1, -0.5f), new Color(.22f, 1f, .55f), .85f);

            var model = Resources.Load<GameObject>("DeathDie/KurganD20");
            if (model != null)
            {
                die = new GameObject("d20 roll pivot").transform;
                die.SetParent(studio.transform, false);
                Object.Instantiate(model, die, false);
                foreach (Transform item in die.GetComponentsInChildren<Transform>())
                {
                    item.gameObject.layer = DieLayer;
                    if (item.name.StartsWith("Face_") && int.TryParse(item.name.Substring(5), out int number)
                        && number >= 1 && number <= 20)
                        faces[number] = item;
                }
                ApplyFinishes(template);
            }
            SetVisible(false);
        }

        public void BeginRoll(int result, bool playSound = true)
        {
            SetVisible(true);
            if (die != null)
            {
                outstanding = Random.rotation;
                die.localRotation = Quaternion.identity;
                Transform face = faces[result];
                landing = face == null ? Quaternion.identity
                    : Quaternion.LookRotation(Vector3.back, Vector3.up) * Quaternion.Inverse(face.rotation);
                Animate(0f);
            }
            if (playSound)
            {
                audio.Stop();
                audio.pitch = Mathf.Clamp(rattle.length / 1.05f, .8f, 1.2f);
                audio.PlayOneShot(rattle, .65f);
            }
        }

        public void Animate(float progress)
        {
            if (die == null)
                return;

            Quaternion spinning = outstanding * Quaternion.Euler(progress * 875f, progress * 1170f, progress * 615f);
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1f, progress));
            die.localRotation = Quaternion.Slerp(spinning, landing, settle);
            die.localPosition = new Vector3(0f, Mathf.Sin(progress * Mathf.PI * 3f) * .30f * (1f - progress), 0f);
        }

        public void PlayCritical() { audio.pitch = 1f; audio.PlayOneShot(dombra, .65f); }

        public void SetVisible(bool value)
        {
            studio.SetActive(value);
        }

        public void Dispose()
        {
            Object.Destroy(studio);
            Object.Destroy(image);
            if (ownsRattle) Object.Destroy(rattle);
            Object.Destroy(dombra);
            foreach (Material surface in finishes.Values)
                Object.Destroy(surface);
        }

        private void AddLight(string label, Vector3 localPoint, Color color, float intensity)
        {
            var lamp = new GameObject(label);
            lamp.transform.SetParent(studio.transform, false);
            lamp.transform.localPosition = localPoint;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 10f;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << DieLayer;
        }

        private void ApplyFinishes(Material template)
        {
            if (template == null)
                return;

            foreach (MeshRenderer mesh in die.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] surfaces = mesh.sharedMaterials;
                for (int index = 0; index < surfaces.Length; index++)
                {
                    string name = surfaces[index] == null ? "" : surfaces[index].name.Replace('_', ' ');
                    if (mesh.name.StartsWith("Numeral"))
                        name = "Ivory Inlay";
                    else if (mesh.name.StartsWith("Corner"))
                        name = "Verdigris";
                    if (!finishes.TryGetValue(name, out Material finish))
                    {
                        finish = new Material(template);
                        Color color = name switch
                        {
                            "Ivory Inlay" => new Color(.89f, .73f, .48f),
                            "Worn Brass" => new Color(.58f, .32f, .105f),
                            "Verdigris" => new Color(.11f, .36f, .27f),
                            _ => new Color(.23f, .105f, .047f)
                        };
                        finish.SetTexture("_BaseMap", null);
                        finish.SetColor("_BaseColor", color);
                        finish.SetFloat("_Metallic", .26f);
                        finish.SetFloat("_Smoothness", .33f);
                        finishes.Add(name, finish);
                    }
                    surfaces[index] = finish;
                }
                mesh.sharedMaterials = surfaces;
            }
        }

        private static AudioClip MakeSound(bool plucked)
        {
            const int rate = 22050;
            var noise = new System.Random(391);
            var samples = new float[rate];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                if (plucked)
                {
                    float noteTime = t % .22f;
                    float note = t < .22f ? 196f : t < .44f ? 293.66f : 392f;
                    float angle = 2f * Mathf.PI * note * noteTime;
                    samples[i] = (Mathf.Sin(angle) + .4f * Mathf.Sin(angle * 2f) + .22f * Mathf.Sin(angle * 5f))
                        * Mathf.Min(1f, noteTime * 230f) * Mathf.Exp(-noteTime * 22f) * .30f * (1f - t);
                }
                else
                {
                    float tap = t % .125f;
                    float grit = (float)noise.NextDouble() * 2f - 1f;
                    samples[i] = (.66f * grit + .34f * Mathf.Sin(6800f * tap))
                        * Mathf.Exp(-tap * 83f) * Mathf.Min(1f, tap * 1500f) * .55f * (1f - t);
                }
            }

            var clip = AudioClip.Create(plucked ? "Dombra-style critical" : "Dice rattle", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
