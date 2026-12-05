using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(30)]
    public sealed class AshSpiritVisual : MonoBehaviour
    {
        [SerializeField] private Camera viewer;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite aim;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] frontWalkFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Material paperMaterial;
        [SerializeField] private AssassinCombat combat;
        private float cycleTime;
        private bool wasWalking;
        private AshTutorial tutorial;
        private float tilt;
        private TrainingDummy warden;
        private GoblinArcher archer;
        private SpriteRenderer spriteRenderer;

        public void Configure(Camera camera, Sprite idleSprite, Sprite drawSprite)
        {
            viewer = camera;
            idle = idleSprite;
            aim = drawSprite;
        }

        public void ConfigureGoblin(Camera camera, Sprite[] frames, Sprite[] walk, Sprite[] attack, Material material, AssassinCombat opponent)
        {
            viewer = camera;
            idleFrames = frames;
            frontWalkFrames = walk;
            attackFrames = attack;
            idle = frames[0];
            paperMaterial = material;
            combat = opponent;
        }

        private void Start()
        {
            warden = GetComponent<TrainingDummy>();
            tutorial = combat != null ? combat.GetComponent<AshTutorial>() : null;
            archer = GetComponent<GoblinArcher>();
            foreach (var mesh in GetComponentsInChildren<MeshRenderer>())
                mesh.enabled = false;
            var spriteObject = new GameObject("Ash spirit sprite", typeof(SpriteRenderer));
            spriteObject.transform.SetParent(transform, false);
            spriteRenderer = spriteObject.GetComponent<SpriteRenderer>();
            if (paperMaterial != null) spriteRenderer.sharedMaterial = paperMaterial;
            ShowFrame(idle);
        }

        private void LateUpdate()
        {
            bool alive = warden != null ? warden.Health > 0 : archer != null && archer.Health > 0;
            spriteRenderer.enabled = alive;
            if (!alive) return;
            var facing = Vector3.ProjectOnPlane(transform.position - viewer.transform.position, Vector3.up);
            if (combat && combat.IsPulling(transform))
            {
                if (facing.sqrMagnitude > .001f) spriteRenderer.transform.rotation = Quaternion.LookRotation(facing);
                ShowFrame(idle);
                return;
            }
            bool cycling = idleFrames != null && idleFrames.Length > 0;
            bool windingUp = cycling && combat.DummyWindingUp;
            bool swinging = cycling && combat.DummySwinging;
            bool hasAttack = attackFrames != null && attackFrames.Length == 10;
            bool walking = cycling && frontWalkFrames != null && frontWalkFrames.Length > 0 && tutorial?.GoblinWalking == true;
            if (walking != wasWalking) cycleTime = 0f;
            wasWalking = walking;
            if (cycling && !windingUp && !swinging)
                cycleTime += Time.deltaTime;
            tilt = Mathf.MoveTowards(tilt, windingUp && !hasAttack ? -14f * combat.DummyWindupProgress : 0f, Time.deltaTime * 170f);
            if (facing.sqrMagnitude > .001f)
                spriteRenderer.transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0, 0, tilt);
            if (hasAttack && windingUp)
                ShowFrame(attackFrames[Mathf.Min(7, Mathf.FloorToInt(combat.DummyWindupProgress * 8f))]);
            else if (hasAttack && swinging)
                ShowFrame(attackFrames[combat.DummySwingProgress < .46f ? 8 : 9]);
            else if (cycling)
            {
                Sprite[] frames = walking ? frontWalkFrames : idleFrames;
                float frameDuration = walking ? .16f : .20f;
                ShowFrame(frames[Mathf.FloorToInt(cycleTime / frameDuration) % frames.Length]);
            }
            else
                ShowFrame(archer != null && archer.Drawing && aim != null ? aim : idle);
        }

        private void ShowFrame(Sprite next)
        {
            if (next == spriteRenderer.sprite) return;
            spriteRenderer.sprite = next;
            spriteRenderer.transform.localScale = Vector3.one * (1.78f / next.rect.height * next.pixelsPerUnit);
        }
    }
}
