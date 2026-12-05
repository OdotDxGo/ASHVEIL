using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class DeathRoll : MonoBehaviour
    {
        private enum Phase { Inactive, Gift, SlowMotion, Rolling, Result }

        private const int MaxAttempts = 3;
        private Phase phase;
        private AssassinSurvival player;
        private DeathDieView view;
        private float phaseStarted;
        private float previousScale;
        private int attempt;
        private int result;
        private GUIStyle title;
        private GUIStyle caption;
        private GUIStyle narrative;
        private bool practice;

        public bool Active => phase != Phase.Inactive;

        public void BeginGift(AssassinSurvival survival,Material material)
        {
            player=survival;
            player.GetComponent<CombatImpact>()?.Clear();
            previousScale=Time.timeScale;
            practice=true;
            attempt=0;
            if(view==null) view=new DeathDieView(material);
            view.BeginRoll(20,false);
            view.Animate(1f);
            Enter(Phase.Gift);
            Time.timeScale=0;
        }

        public void Begin(AssassinSurvival survival, Material material)
        {
            player = survival;
            player.GetComponent<CombatImpact>()?.Clear();
            practice=false;
            previousScale = Time.timeScale;
            Time.timeScale = previousScale * 0.2f;
            attempt = 0;
            Enter(Phase.SlowMotion);
            if (view == null)
                view = new DeathDieView(material);
        }

        public static int RestoredHealth(int roll, int maximum) => roll == 20 ? maximum : roll >= 11 ? maximum / 2 : 0;

        private void Update()
        {
            float elapsed = Time.unscaledTime - phaseStarted;
            if(Active && practice && Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                EndPresentation();
                return;
            }
            switch (phase)
            {
                case Phase.Gift:
                    if(elapsed>.3f && Keyboard.current is { } giftKeys &&
                        (giftKeys.enterKey.wasPressedThisFrame || giftKeys.spaceKey.wasPressedThisFrame))
                        Roll();
                    break;
                case Phase.SlowMotion when elapsed >= 0.5f:
                    Time.timeScale = 0f;
                    Roll();
                    break;
                case Phase.Rolling:
                    view.Animate(Mathf.Clamp01(elapsed / 1.05f));
                    if (elapsed >= 1.05f)
                    {
                        if (result == 20)
                            view.PlayCritical();
                        Enter(Phase.Result);
                    }
                    break;
                case Phase.Result:
                    UpdateResult(elapsed);
                    break;
            }
        }

        private void UpdateResult(float elapsed)
        {
            if (elapsed < 0.35f)
                return;

            Keyboard keys = Keyboard.current;
            bool confirm = keys?.enterKey.wasPressedThisFrame == true || keys?.spaceKey.wasPressedThisFrame == true;
            if(practice)
            {
                if(confirm) EndPresentation();
                return;
            }
            bool retry = CanReroll(result, attempt);
            if (keys?.rKey.wasPressedThisFrame == true && retry)
                Finish(0);
            else if (confirm && retry)
                Roll();
            else if (confirm || (!retry && elapsed >= 2f))
                Finish(RestoredHealth(result, player.MaxHealth));
        }

        public static bool CanReroll(int roll, int attempts) => roll >= 2 && roll <= 10 && attempts < MaxAttempts;

        private void Roll()
        {
            attempt++;
            result = Random.Range(1, 21);
            view.BeginRoll(result);
            Enter(Phase.Rolling);
        }

        private void Finish(int health)
        {
            EndPresentation();
            player.ResolveRoll(health);
        }

        private void Enter(Phase value)
        {
            phase = value;
            phaseStarted = Time.unscaledTime;
        }

        private void OnDisable()
        {
            if (Active)
                EndPresentation();
        }

        private void EndPresentation()
        {
            phase = Phase.Inactive;
            Time.timeScale = previousScale;
            view?.SetVisible(false);
        }

        private void OnDestroy() => view?.Dispose();

        private void OnGUI()
        {
            if (phase != Phase.Gift && phase != Phase.Rolling && phase != Phase.Result) return;
            float width=Screen.width, height=Screen.height;
            float scale=Mathf.Clamp(Mathf.Min(width/1280f,height/800f),.64f,2.2f);
            bool gift=phase==Phase.Gift;
            bool revealed=phase==Phase.Result;
            title ??= new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold,wordWrap=true};
            caption ??= new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true};
            narrative ??= new GUIStyle(GUI.skin.label){alignment=TextAnchor.UpperLeft,wordWrap=true};
            title.fontSize=Mathf.RoundToInt(30*scale);
            title.normal.textColor=new Color(.71f,1f,.84f);
            caption.fontSize=Mathf.RoundToInt(16*scale);
            caption.normal.textColor=new Color(.32f,.90f,.59f);
            narrative.fontSize=Mathf.RoundToInt(19*scale);
            narrative.normal.textColor=new Color(.91f,.99f,.94f);
            float size=Mathf.Min(height*.48f,width*.37f);
            float panelWidth=Mathf.Min(391f*scale,width*.43f);
            float groupWidth=size+panelWidth+18f*scale;
            float x=(width-groupWidth)/2f, y=(height-size)/2f;
            var frame=new Rect(x+size+18f*scale,(height-247f*scale)/2f,panelWidth,247f*scale);
            Color old=GUI.color;
            Fill(new Rect(0,0,width,height),new Color(.008f,.033f,.023f,.50f));
            if(view.Image!=null) GUI.DrawTexture(new Rect(x,y,size,size),view.Image,ScaleMode.ScaleToFit,true);
            AshHudStyle.Panel(frame, scale);
            AshHudStyle.Portrait(new Rect(frame.xMax - 110f * scale, frame.y + 19f * scale, 97f * scale, 97f * scale), .28f);
            Rect Line(float top,float lineHeight)=>new(frame.x+15f*scale,frame.y+top*scale,frame.width-30f*scale,lineHeight*scale);
            GUI.Label(Line(10,23),"АРХИТЕКТОР  /  КОСТЬ СУДЬБЫ",caption);
            GUI.Label(Line(35,63),gift?"Артефакт получен · D20":revealed?ResultLabel():"Бросок судьбы…",title);
            string explanation=gift
                ? "Хранитель пал. Эта кость способна изменить приговор смерти. Сделай пробный бросок. Когда-нибудь я раскрою, кто её создал."
                : revealed?ResultExplanation():"Двадцать граней. Когда твоё тело падёт, кость даст шанс вернуться.";
            GUI.Label(Line(105,93),explanation,narrative);
            string controls=gift?"Enter  — начать пробный бросок":
                revealed?(practice?"Enter  — завершить обучение":CanReroll(result,attempt)?"Enter — перебросить  /  R — отказаться":"Enter  — продолжить"):
                $"Бросок {attempt}/{MaxAttempts}";
            GUI.Label(Line(205,34),controls,caption);
            GUI.color=old;

            void Fill(Rect area,Color color)
            {
                GUI.color=color;
                GUI.DrawTexture(area,Texture2D.whiteTexture);
                GUI.color=old;
            }
        }

        private string ResultExplanation()
        {
            string message=result==20 ? "Натуральная двадцатка. Ты вернёшься с полным здоровьем."
                : result>=11 ? "Судьба благоволит тебе. Вернёшься с половиной здоровья."
                : result==1 ? "Критический провал. Кость не сможет вернуть тебя к жизни."
                : CanReroll(result,attempt) ? "Слабый бросок. Тебе доступна ещё одна попытка."
                : "Шанс исчерпан. Ты вернёшься к последней точке отдыха.";
            return practice?"Пробный бросок. "+message:message;
        }

        private string ResultLabel()
        {
            if (result == 20) return "20 · Полное здоровье";
            if (result >= 11) return $"{result} · Половина здоровья";
            if (result==1) return "1 · Критический провал";
            if (CanReroll(result, attempt)) return $"{result} · Шанс перебросить";
            return $"{result} · Возвращение";
        }
    }
}
