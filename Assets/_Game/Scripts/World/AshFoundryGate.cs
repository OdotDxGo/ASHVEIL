using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class AshFoundryGate : MonoBehaviour
    {
        [SerializeField] private AssassinSurvival survival;
        [SerializeField] private Transform leftLeaf;
        [SerializeField] private Transform rightLeaf;
        [SerializeField] private Light passageLight;

        [SerializeField] private Collider barrier;
        [SerializeField] private Transform readingPad;
        private GuardianFirstPerson hands;
        public Vector3 ReadingPoint => readingPad.position;
        public bool OnReadingPad(Vector3 position)
        {
            Vector3 offset = position - ReadingPoint;
            return Mathf.Abs(offset.y) < .28f && new Vector2(offset.x, offset.z).sqrMagnitude <= .64f * .64f;
        }

        private static readonly int[] StartingSteps = { 2, 6, 3 };
        private static readonly string[] RingNames = { "Внешнее", "Среднее", "Внутреннее" };
        public static float InitialAngle(int ring) => StartingSteps[ring] * 45f;
        [SerializeField] private Transform[] dials;
        private readonly int[] positions = (int[])StartingSteps.Clone();
        private int activeRing;
        private int sealedRings;
        private MaterialPropertyBlock tint;
        public bool IsOpening => opening;
        private float errorUntil;
        private GUIStyle title;
        private GUIStyle body;

        private const float OpeningSeconds = 2.7f;
        private float progress;
        private bool opening;
        private bool readingSeal;
        [SerializeField] private ArchitectGuide architect;
        private const float ScanDuration = 3.15f;
        private float scanTime;
        private bool ScanComplete => scanTime >= ScanDuration;

        public void ConfigureArchitect(ArchitectGuide guide) => architect = guide;

        private void AdvanceScan(bool onPad, float elapsed)
        {
            if (!onPad)
            {
                if (!ScanComplete) scanTime = 0;
                architect.EndScan();
                return;
            }
            if (!ScanComplete)
            {
                scanTime = Mathf.Min(ScanDuration, scanTime + elapsed);
                if (!ScanComplete) architect.ShowScan(dials[0].position, scanTime / ScanDuration);
                else architect.EndScan();
            }
        }

        public void Configure(AssassinSurvival player)
        {
            survival = player;
            hands = player.GetComponent<GuardianFirstPerson>();
            player.ConfigureSeal(this);
        }

        public bool TryActivateSeal()
        {
            if (opening || !ScanComplete || survival == null || survival.ResolvingDeath || !OnReadingPad(survival.transform.position)) return false;
            readingSeal = true;
            GameJamPolish.For(survival)?.ButtonSound();
            return true;
        }

        public void ConfigureReadingPad(Transform pad) => readingPad = pad;

        public void ConfigureLeaves(Transform left, Transform right, Collider seal, Light interior, Transform[] lockDials)
        {
            leftLeaf = left;
            rightLeaf = right;
            barrier = seal;
            dials = lockDials;
            passageLight = interior;
        }

        private void Update()
        {
            if (progress >= 1f || survival == null) return;
            if (!opening)
            {
                bool onPad = CanReadSeal();
                if (!onPad) readingSeal = false;
                AdvanceScan(onPad, Time.deltaTime);
                if (hands == null) hands = survival.GetComponent<GuardianFirstPerson>();
                if (hands != null) hands.SetSealView(onPad);
                if (readingSeal && Keyboard.current is { } keys)
                {
                    if (keys.digit1Key.wasPressedThisFrame) SelectRing(0);
                    if (keys.digit2Key.wasPressedThisFrame) SelectRing(1);
                    if (keys.digit3Key.wasPressedThisFrame) SelectRing(2);
                    if (keys.leftArrowKey.wasPressedThisFrame) Turn(-1);
                    if (keys.rightArrowKey.wasPressedThisFrame) Turn(1);
                }
                AdvanceRings(Time.deltaTime);
                if (!opening) return;
            }

            architect.EndScan();
            if (hands != null) hands.SetSealView(false);
            AnimateGate(Time.deltaTime);
        }

        private void AnimateGate(float elapsed)
        {
            progress = Mathf.Min(1f, progress + elapsed / OpeningSeconds);
            float angle = Mathf.SmoothStep(0f, 96f, progress);
            leftLeaf.localRotation = Quaternion.Euler(0f, -angle, 0f);
            rightLeaf.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (progress >= .85f) barrier.enabled = false;
            for (int i = 0; i < dials.Length; i++)
                dials[i].localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, progress));
            passageLight.intensity = Mathf.Lerp(1.3f, 8.5f, Mathf.SmoothStep(0f, 1f, progress));
        }
        private bool CanReadSeal()
        {
            if (survival == null || survival.ResolvingDeath ||
                Cursor.lockState != CursorLockMode.Locked) return false;
            return OnReadingPad(survival.transform.position);
        }

        private void SelectRing(int ring)
        {
            if (ring >= sealedRings)
            {
                activeRing = ring;
                errorUntil = 0;
                GameJamPolish.For(survival)?.ButtonSound();
            }
        }

        private void Turn(int direction)
        {
            if (activeRing < sealedRings || opening) return;
            GameJamPolish.For(survival)?.ButtonSound();
            if (activeRing != sealedRings)
            {
                errorUntil = Time.unscaledTime + 1.5f;
                return;
            }
            positions[activeRing] = (positions[activeRing] + direction + 8) % 8;
        }

        private void AdvanceRings(float elapsed)
        {
            tint ??= new MaterialPropertyBlock();
            for (int i = 0; i < dials.Length; i++)
            {
                var dial = dials[i];
                float rotation = Mathf.MoveTowardsAngle(dial.localEulerAngles.z, 45f * positions[i], elapsed * 180f);
                dial.localRotation = Quaternion.Euler(0, 0, rotation);
                var renderer = dial.GetComponent<MeshRenderer>();
                tint.SetColor("_BaseColor", new Color(.12f,.61f,.32f));
                tint.SetColor("_EmissionColor", i < sealedRings ? new Color(.44f,2.5f,1.26f)
                    : i == activeRing ? new Color(1.6f,3.3f,2.4f) : new Color(.07f,.79f,.36f));
                renderer.SetPropertyBlock(tint, 2);
                float pulse = .85f + .15f * Mathf.Sin(Time.unscaledTime * 4f);
                Color contour = i < sealedRings ? new Color(.18f,1.5f,.65f)
                    : i == activeRing ? new Color(1.8f,4.3f,3.6f) * pulse : new Color(.02f,.14f,.10f);
                tint.SetColor("_BaseColor", contour);
                tint.SetColor("_EmissionColor", contour);
                renderer.SetPropertyBlock(tint, 3);
            }
            if (activeRing != sealedRings || positions[activeRing] != 0 ||
                Mathf.Abs(Mathf.DeltaAngle(dials[activeRing].localEulerAngles.z, 0)) > .05f) return;
            sealedRings++;
            if (sealedRings < dials.Length) activeRing = sealedRings;
            opening = sealedRings == dials.Length;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || opening || !CanReadSeal()) return;
            float scale = Mathf.Clamp(Screen.height / 850f, .67f, 2.1f);
            float width = Mathf.Min((readingSeal ? 725 : 560) * scale, Screen.width - 24);
            float portrait = (readingSeal ? 83 : 53) * scale;
            title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            body ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            title.fontSize = Mathf.RoundToInt(24 * scale);
            body.fontSize = Mathf.RoundToInt(19 * scale);
            float textWidth=Mathf.Max(32f,width-portrait-30f*scale);
            float padding=15f*scale, gap=7f*scale;
            string heading=readingSeal?"ДЕШИФРОВКА ПЕЧАТИ":ScanComplete?"Печать дешифрована · T — осмотреть замок":"Архитектор · дешифровка печати…";
            string instruction="Совмести стрелы с верхней меткой: от края к центру.";
            string status=$"Выбрано: {RingNames[activeRing]}     Совпало: {sealedRings} / 3";
            string controls=Time.unscaledTime<errorUntil?"Сначала совмести предыдущее кольцо":"1–3 — выбрать кольцо     ← / → — повернуть";
            float Measure(string text,GUIStyle style)=>style.CalcHeight(new GUIContent(text),textWidth)+2f*scale;
            float headingHeight=Measure(heading,title);
            float instructionHeight=readingSeal?Measure(instruction,body):0f;
            float statusHeight=readingSeal?Measure(status,body):0f;
            float controlsHeight=readingSeal?Measure(controls,body):0f;
            float contentHeight=headingHeight+(readingSeal?instructionHeight+statusHeight+controlsHeight+3*gap:0f);
            float height=Mathf.Max((readingSeal?160f:88f)*scale,Mathf.Max(portrait+2*padding,contentHeight+2*padding));
            Rect frame=new((Screen.width-width)*.5f,Screen.height-height-29*scale,width,height);
            float rowY=frame.y+(height-contentHeight)*.5f;
            void DrawLine(string text,GUIStyle style,float rowHeight)
            {
                GUI.Label(new Rect(frame.x+portrait+16*scale,rowY,textWidth,rowHeight),text,style);
                rowY+=rowHeight+gap;
            }
            Color previous = GUI.color;
            AshHudStyle.Panel(frame, scale);
            AshHudStyle.Portrait(new Rect(frame.x+6f*scale,frame.y+(height-portrait)*.5f,portrait,portrait));
            title.normal.textColor = new Color(.66f, 1f, .82f);
            body.normal.textColor = new Color(.81f, 1f, .86f);
            if (!readingSeal)
            {
                DrawLine(heading,title,headingHeight);
                if (!ScanComplete)
                {
                    GUI.color = new Color(.33f,1f,.66f,.89f);
                    GUI.DrawTexture(new Rect(frame.x+2,frame.yMax-3,(frame.width-4)*scanTime/ScanDuration,2),Texture2D.whiteTexture);
                    GUI.color=previous;
                }
                return;
            }

            DrawLine(heading,title,headingHeight);
            DrawLine(instruction,body,instructionHeight);
            DrawLine(status,body,statusHeight);
            DrawLine(controls,body,controlsHeight);
        }
    }
}
