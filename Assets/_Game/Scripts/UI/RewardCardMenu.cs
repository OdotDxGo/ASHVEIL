using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    internal sealed class RewardCardMenu
    {
        private readonly string[] names = { "СИЛА", "ВЫНОСЛИВОСТЬ", "ЖИЗНЬ" };
        private readonly string[] bonuses = { "+4 урона", "+20 выносливости", "+20 макс. HP" };
        private readonly string[] descriptions = { "Руна сокрушения", "Руна ветра", "Руна жизни" };
        private readonly Color[] accents = {
            new(.84f,.58f,1f), new(.48f,1f,.84f), new(1f,.48f,.37f)
        };
        private readonly Texture2D[] art = {
            Resources.Load<Texture2D>("MatrixRewards/Strength"),
            Resources.Load<Texture2D>("MatrixRewards/Stamina"),
            Resources.Load<Texture2D>("MatrixRewards/Vitality")
        };
        private readonly float[] hover = new float[3];
        private string boss;
        private float openedAt, selectedAt, previousScale;
        private CursorLockMode previousLock;
        private bool previousCursor;
        private int selected = -1, focused;
        private readonly System.Action click;
        public RewardCardMenu(System.Action click=null) { this.click=click; }

        public bool IsOpen { get; private set; }

        public void Open(string name)
        {
            boss = name;
            openedAt = Time.unscaledTime;
            selected = -1;
            focused = 1;
            for (int i = 0; i < hover.Length; i++) hover[i] = 0f;
            previousScale = Time.timeScale;
            previousLock = Cursor.lockState;
            previousCursor = Cursor.visible;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            IsOpen = true;
        }

        public int Tick()
        {
            if (!IsOpen) return -1;
            float now = Time.unscaledTime;
            if (selected >= 0)
            {
                if (now - selectedAt < .5f) return -1;
                int result = selected;
                Close();
                return result;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return -1;
            if (keyboard.leftArrowKey.wasPressedThisFrame) { focused = (focused + 2) % 3; click?.Invoke(); }
            else if (keyboard.rightArrowKey.wasPressedThisFrame) { focused = (focused + 1) % 3; click?.Invoke(); }
            for (int i = 0; i < 3; i++)
            {
                hover[i] = Mathf.MoveTowards(hover[i], i == focused ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            }
            if (Reveal(2) >= .98f && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                selected = focused;
                selectedAt = now;
                click?.Invoke();
            }
            return -1;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = previousScale;
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursor;
        }

        private float Reveal(int index) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - openedAt - index * .14f) / .48f));

        private Rect CardRect(int index)
        {
            float h = Mathf.Min(Screen.height * .63f, Screen.width * .385f);
            float w = h * 2f / 3f;
            float gap = Mathf.Max(12f, w * .12f);
            float x = (Screen.width - (3f*w+2f*gap)) * .5f + index*(w+gap);
            float y = Screen.height * .22f;
            float reveal = Reveal(index);
            float scale = Mathf.Lerp(.88f,1f,reveal) + hover[index]*.045f;
            if (selected == index) scale += .055f * Mathf.Clamp01((Time.unscaledTime-selectedAt)/.2f);
            var size = new Vector2(w,h)*scale;
            return new Rect(x+(w-size.x)*.5f,y+(h-size.y)*.5f+(1f-reveal)*52f-hover[index]*10f,size.x,size.y);
        }

        public void Draw()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height;
            float age = Time.unscaledTime - openedAt;
            float openAlpha = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age/.25f));
            AshHudStyle.Fill(new Rect(0,0,w,h),new Color(.012f,.018f,.021f,openAlpha*.90f));
            var oldColor = GUI.color;
            var heading = Style(Mathf.Clamp(Mathf.RoundToInt(h*.055f),22,46), new Color(.45f,1f,.94f), true);
            var subtitle = Style(Mathf.Clamp(Mathf.RoundToInt(h*.027f),13,25), AshHudStyle.Text, false);
            GUI.Label(new Rect(0,h*.035f,w,h*.08f),"ДАР ПОБЕДИТЕЛЮ",heading);
            GUI.Label(new Rect(0,h*.115f,w,h*.055f),boss+" · выбери один дар",subtitle);

            for (int i = 0; i < 3; i++)
            {
                float alpha = Reveal(i);
                if (selected >= 0 && selected != i)
                    alpha *= 1f-Mathf.Clamp01((Time.unscaledTime-selectedAt)/.32f);
                var rect = CardRect(i);
                GUI.color = new Color(1,1,1,alpha);
                if (hover[i] > 0 || selected == i)
                {
                    float glow = Mathf.Max(hover[i],selected==i?1f:0f);
                    Color edge=accents[i]; edge.a=.75f*glow;
                    AshHudStyle.Fill(new Rect(rect.x-4,rect.y-4,rect.width+8,rect.height+8),edge);
                }
                AshHudStyle.Fill(rect,new Color(.025f,.038f,.055f,1f));
                if (art[i]) GUI.DrawTexture(rect,art[i],ScaleMode.StretchToFill,true);
                var lower = new Rect(rect.x+rect.width*.07f,rect.y+rect.height*.72f,rect.width*.86f,rect.height*.22f);
                AshHudStyle.Fill(lower,new Color(.012f,.014f,.020f,.86f));
                var label=Style(Mathf.Clamp(Mathf.RoundToInt(rect.width*.09f),11,24),Color.white,true);
                var stat=Style(Mathf.Clamp(Mathf.RoundToInt(rect.width*.075f),10,20),accents[i],true);
                var lore=Style(Mathf.Clamp(Mathf.RoundToInt(rect.width*.065f),9,17),AshHudStyle.Text,false);
                GUI.Label(new Rect(lower.x,lower.y,lower.width,lower.height*.34f),names[i],label);
                GUI.Label(new Rect(lower.x,lower.y+lower.height*.34f,lower.width,lower.height*.34f),bonuses[i],stat);
                GUI.Label(new Rect(lower.x,lower.y+lower.height*.68f,lower.width,lower.height*.32f),descriptions[i],lore);
            }
            GUI.color=oldColor;
            GUI.Label(new Rect(0,h*.9f,w,h*.05f),"←  →   Выбрать карту       Enter   Принять дар",subtitle);
        }

        private static GUIStyle Style(int size,Color color,bool bold) =>
            new(GUI.skin.label) {
                alignment=TextAnchor.MiddleCenter, fontSize=size,
                fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
                normal={textColor=color}
            };
    }
}
