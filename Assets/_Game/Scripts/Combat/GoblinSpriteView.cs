using UnityEngine;

namespace ForgottenKhan
{
    public sealed class GoblinSpriteView : MonoBehaviour
    {
        public enum Pose { Guard, Run, Windup, Swing, Stagger }

        private const string ArtPath = "Goblin/Poses";
        private const int FrameCount = 5;
        private const float PixelsPerUnit = 110f;

        private SpriteRenderer spriteRenderer;
        private Sprite[] frames;
        private Transform observer;
        private Pose pose;
        private static readonly Vector2 Feet = new(0.5f, 0.08f);

        public static GoblinSpriteView Create(Transform model, Transform observer)
        {
            Texture2D atlas = Resources.Load<Texture2D>(ArtPath);
            if (atlas == null || atlas.width % FrameCount != 0)
                return null;

            var viewObject = new GameObject("Goblin sprites");
            viewObject.layer = model.gameObject.layer;
            viewObject.transform.SetParent(model, false);

            var view = viewObject.AddComponent<GoblinSpriteView>();
            view.observer = observer;
            view.spriteRenderer = viewObject.AddComponent<SpriteRenderer>();
            view.frames = new Sprite[FrameCount];
            int frameWidth = atlas.width / FrameCount;
            for (int index = 0; index < FrameCount; index++)
            {
                var section = new Rect(index * frameWidth, 0f, frameWidth, atlas.height);
                view.frames[index] = Sprite.Create(atlas, section, Feet, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            foreach (MeshRenderer mesh in model.GetComponentsInChildren<MeshRenderer>())
                mesh.enabled = false;

            view.Show(Pose.Guard);
            return view;
        }

        public void Show(Pose nextPose)
        {
            pose = nextPose;
            spriteRenderer.sprite = frames[(int)pose];
        }

        private void LateUpdate()
        {
            if(!observer)return;
            Vector3 awayFromObserver = transform.position - observer.position;
            awayFromObserver.y = 0f;
            if (awayFromObserver.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(awayFromObserver,Vector3.up);

            float bounce = pose == Pose.Run ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.075f : 0f;
            transform.localPosition = Vector3.up * bounce;
        }

        private void OnDestroy()
        {
            foreach (Sprite frame in frames)
                Destroy(frame);
        }
    }
}
