using UnityEngine;

namespace ForgottenKhan
{
    [RequireComponent(typeof(Stamina), typeof(AssassinMovement))]
    public sealed class MovementHud : MonoBehaviour
    {
        private static readonly Color Gold = new(0.86f, 0.65f, 0.32f);
        private static readonly Color Ink = new(0.06f, 0.06f, 0.07f, 0.94f);
        private static readonly Color Exhausted = new(0.78f, 0.34f, 0.30f);
        private static readonly Color Parry = new(0.48f, 0.85f, 0.76f);
        private Stamina stamina;
        private AssassinMovement movement;
        private AssassinCombat combat;
        private AssassinSurvival survival;
        private GUIStyle caption;
        private GUIStyle centered;
        private GUIStyle controls;
        private Texture2D damageFrame;

        private void Awake()
        {
            stamina = GetComponent<Stamina>();
            movement = GetComponent<AssassinMovement>();
            combat = GetComponent<AssassinCombat>();
            survival = GetComponent<AssassinSurvival>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            var polish=GameJamPolish.For(this);
            if (polish?.Opening == true || polish?.ChoosingReward == true || combat?.Overlay?.Paused==true || MerchantYurt.MenuOpen) return;

            DrawDamageFrame();
            if (survival?.ResolvingDeath == true)
                return;

            caption ??= new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = AshHudStyle.Text } };
            centered ??= new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter };
            controls ??= new GUIStyle(caption) { fontSize = 13, fontStyle = FontStyle.Normal, wordWrap = true };
            DrawVitals();
            if(survival?.AtSealPanel==true)return;
            DrawAbilities(polish);
            DrawEnemy();
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                var hint = new Rect(Screen.width * 0.5f - 131f, Screen.height * 0.5f - 18f, 262f, 36f);
                Fill(hint, Ink);
                GUI.Label(hint, "Кликни, чтобы управлять", centered);
                return;
            }

            bool parryReady = combat != null && (combat.IsParrying || combat.CanRiposte);
            Color crosshair = parryReady ? Parry : movement.IsInvulnerable ? Gold : Color.white;
            float size = Mathf.Clamp(Screen.height * .0045f, 3f, 8f);
            float centerX = Screen.width * .5f;
            float centerY = Screen.height * .5f;
            Fill(new Rect(centerX - size * .5f - 1.5f, centerY - size * .5f - 1.5f, size + 3f, size + 3f), Color.black);
            Fill(new Rect(centerX - size * .5f, centerY - size * .5f, size, size), crosshair);
            DrawHitMarker();
            if (combat != null && combat.DummyWindingUp)
            {
                float x = Screen.width * 0.5f - 72f;
                float top = Screen.height * 0.5f - 44f;
                GUI.Label(new Rect(x, top, 144f, 20f),
                    combat.DummyStrikeIsImminent ? combat.UsesHammer ? "ПКМ · Щит" : "E · Парируй" : "Замах", centered);
                Fill(new Rect(x, top + 20f, 144f, 4f), Ink);
                Fill(new Rect(x, top + 20f, 144f * combat.DummyWindupProgress, 4f),
                    combat.DummyStrikeIsImminent ? Parry : Gold);
            }
            if (combat?.Boss is AltynZhauynger champion && champion.WindingUp)
            {
                var alert = new Rect(Screen.width * 0.5f - 114f, Screen.height * 0.5f - 47f, 228f, 23f);
                GUI.Label(alert, champion.StrikeImminent && !champion.PhaseTwo ? (combat.UsesHammer ? "ПКМ · Щит" : "E · Парируй алдаспан") : champion.PhaseTwo ? "Алтын Жауынгер готовит рывок" : "Алтын Жауынгер замахивается", centered);
            }
            else if (combat?.Boss is AltynZhauynger waitingBoss && !waitingBoss.Engaged && waitingBoss.NearThreshold)
                GUI.Label(new Rect(Screen.width * 0.5f - 112f, Screen.height * 0.5f - 43f, 224f, 23f), "Тронный зал", centered);
            if (combat?.Boss?.WolfWindingUp == true)
                GUI.Label(new Rect(Screen.width * .5f - 95f, Screen.height * .5f - 71f, 190f, 22f), "Көкбөрі готовит выпад", centered);
            if (combat?.Skeleton is SkeletonWarrior warrior && warrior.WindingUp)
            {
                var hint = new Rect(Screen.width * 0.5f - 105f, Screen.height * 0.5f - 44f, 210f, 21f);
                GUI.Label(hint, warrior.StrikeImminent ? (combat.UsesHammer ? "ПКМ · Щит" : "E · Парируй удар скелета") : "Скелет замахивается", centered);
            }
            if (combat?.Archer is GoblinArcher archer && archer.Health > 0 && (archer.Drawing || archer.ArrowImminent))
            {
                var arrowHint = new Rect(Screen.width * 0.5f - 95f, Screen.height * 0.5f - 71f, 190f, 21f);
                Fill(arrowHint, Ink);
                GUI.Label(arrowHint, archer.ArrowImminent ? (combat.UsesHammer ? "ПКМ · Отразить стрелу" : "E · Отразить стрелу") : "Лучник натягивает лук", centered);
            }
            string status = movement.IsInvulnerable ? "Рывок · неуязвимость"
                : movement.IsSliding ? "Слайд"
                : movement.IsSlamming ? "Удар вниз"
                : Time.time - movement.LastSlamTime < 0.32f ? "Приземление"
                : combat != null ? combat.Feedback : string.Empty;
            if (combat?.BossFinisherReady == true)
                status = combat.UsesHammer ? "F · Добить Алтын Жауынгера" : "E · Добить Алтын Жауынгера";
            else if (combat != null && combat.FinisherReady)
                status = combat.UsesHammer ? "F · Добить гоблина" : "E · Добить гоблина";
            else if (string.IsNullOrEmpty(status) && combat != null && combat.BackstabReady)
                status = "F · Удар в спину";
            if (combat?.Mimic?.CanOpen == true)
                status = "T · Открыть сундук";
            GUI.Label(new Rect(Screen.width * 0.5f - 110f, Screen.height * 0.5f + 12f, 220f, 22f),
                status, centered);
        }

        private void DrawVitals()
        {
            float s=AshHudStyle.Scale;
            float x=16*s,y=15*s,w=300*s;
            var title=AshHudStyle.Label(Mathf.RoundToInt(16*s),AshHudStyle.Text,TextAnchor.MiddleLeft,true);
            var value=AshHudStyle.Label(Mathf.RoundToInt(15*s),AshHudStyle.Text,TextAnchor.MiddleRight,true);
            float height=survival?123*s:83*s;
            AshHudStyle.Panel(new Rect(x,y,w,height),s);
            float ox=x+12*s,ow=w-24*s;
            if(survival)
            {
                GUI.Label(new Rect(ox,y+5*s,ow,22*s),"ЗДОРОВЬЕ",title);
                GUI.Label(new Rect(ox,y+5*s,ow,22*s),$"{survival.Health} / {survival.MaxHealth}",value);
                var bar=new Rect(ox,y+29*s,ow,15*s);
                AshHudStyle.Meter(bar,(float)survival.Health/survival.MaxHealth,new Color(.92f,.22f,.26f));
                float end=bar.x+bar.width*survival.Health/survival.MaxHealth;
                AshHudStyle.Fill(new Rect(end,bar.y,Mathf.Min(bar.xMax-end,bar.width*survival.Rally/survival.MaxHealth),bar.height),Gold);
                y+=48*s;
            }
            bool denied=Time.unscaledTime-stamina.DeniedAt<.65f;
            GUI.Label(new Rect(ox,y+3*s,ow,20*s),denied?"НЕ ХВАТАЕТ ВЫНОСЛИВОСТИ":stamina.IsExhausted?"ОДЫШКА":"ВЫНОСЛИВОСТЬ",
                AshHudStyle.Label(Mathf.RoundToInt(12*s),denied?Exhausted:Gold,TextAnchor.MiddleLeft,true));
            if(!denied)GUI.Label(new Rect(ox,y+3*s,ow,20*s),$"{Mathf.CeilToInt(stamina.Current)}/{Mathf.CeilToInt(stamina.Capacity)}",value);
            AshHudStyle.Meter(new Rect(ox,y+24*s,ow,8*s),stamina.Fraction,stamina.IsExhausted||denied?Exhausted:Gold);
            if(combat)
            {
                GUI.Label(new Rect(ox,y+35*s,ow,19*s),combat.IsPoiseBroken?"СТОЙКА СЛОМАНА":"СТОЙКА",
                    AshHudStyle.Label(Mathf.RoundToInt(12*s),Parry,TextAnchor.MiddleLeft,true));
                AshHudStyle.Meter(new Rect(ox,y+56*s,ow,5*s),combat.PoiseFraction,Parry);
            }
            if(!survival)return;
            float bottom=Screen.height-48*s;
            AshHudStyle.Panel(new Rect(x,bottom,192*s,33*s),s);
            AshHudStyle.Icon(new Rect(x+10*s,bottom+4*s,24*s,24*s),"gold",Gold);
            GUI.Label(new Rect(x+43*s,bottom+4*s,143*s,24*s),$"{survival.Gold}   ·   Ур. {survival.Level}",title);
            float hintY=15*s+height+5*s;
            if(survival.CanTrainHere)
                GUI.Label(new Rect(x,hintY,w,23*s),survival.AtMaxLevel?"Максимальный уровень":$"L · Уровень за {survival.LevelCost} золота",title);
            if(survival.OwnsFateDie)
                GUI.Label(new Rect(x,hintY+(survival.CanTrainHere?22*s:0),w,21*s),survival.RollAvailable?"D20 · готов":"D20 · использован",
                    AshHudStyle.Label(Mathf.RoundToInt(13*s),survival.RollAvailable?Parry:Gold));
            if(!string.IsNullOrEmpty(survival.Message))
                GUI.Label(new Rect(x,bottom-27*s,Mathf.Max(w,320*s),24*s),survival.Message,title);
        }

        private void DrawAbilities(GameJamPolish polish)
        {
            if(!combat)return;
            float s=AshHudStyle.Scale,tile=59*s,gap=5*s;
            bool hasTime=polish?.TimeStopUnlocked==true;
            bool hasSummon=combat.Foundry?.SummonUnlocked==true;
            int count=4+(hasTime?1:0)+(hasSummon?1:0);
            float x=Screen.width-16*s-(tile+gap)*count+gap,y=Screen.height-76*s;
            bool blocked=combat.IsPoiseBroken;
            Ability(combat.UsesHammer?"hammer":"sword",combat.UsesHammer?"ЛКМ":"F","Удар",combat.AttackRecoveryFraction,combat.AttackCooldown,combat.AttackCost,blocked,false);
            Ability("shield",combat.UsesHammer?"ПКМ":"E","Щит",0,0,0,blocked,combat.ShieldHeld);
            Ability("pull","E","Захват",combat.PullCooldown/1.65f,combat.PullCooldown,combat.PullCost,blocked,false);
            Ability("dash","Q","Рывок",movement.DashFraction,0,movement.DashCost,false,movement.IsDashing);
            if(hasSummon)Ability("summon","V","Скелеты",combat.Foundry.SummonCooldownFraction,combat.Foundry.SummonCooldownRemaining,0,false,false);
            if(hasTime)Ability("time","T","Таймстоп",polish.TimeStopCooldown/20f,polish.TimeStopCooldown,0,false,polish.PlayerTimeStopActive);
            if(hasSummon || hasTime)
            {
                string hint=(hasSummon?"V — призвать скелетов":"")+(hasSummon&&hasTime?"     ·     ":"")+(hasTime?"T — остановить время":"");
                var style=new GUIStyle(AshHudStyle.Label(Mathf.RoundToInt(13*s),AshHudStyle.Text,TextAnchor.MiddleCenter,true)){wordWrap=true};
                float width=Mathf.Min(Screen.width-32*s,count*(tile+gap)-gap+70*s);
                float height=style.CalcHeight(new GUIContent(hint),width-16*s)+10*s;
                var hintRect=new Rect(Screen.width-width-16*s,y-height-5*s,width,height);
                AshHudStyle.Panel(hintRect,s);GUI.Label(new Rect(hintRect.x+8*s,hintRect.y+5*s,width-16*s,height-10*s),hint,style);
            }
            void Ability(string icon,string key,string name,float fraction,float seconds,float cost,bool disabled,bool active)
            {
                bool lacking=cost>0 && (stamina.IsExhausted||stamina.Current<cost);
                var r=new Rect(x,y,tile,62*s);
                AshHudStyle.Panel(r,s);
                Color color=active?Parry:disabled||lacking?Exhausted:seconds>0?Gold:AshHudStyle.Text;
                AshHudStyle.Icon(new Rect(r.x+tile*.26f,r.y+16*s,tile*.48f,tile*.48f),icon,color);
                if(fraction>0)AshHudStyle.Fill(new Rect(r.x+2*s,r.y+2*s,r.width-4*s,(r.height-4*s)*Mathf.Clamp01(fraction)),new Color(0,0,0,.58f));
                GUI.Label(new Rect(r.x,r.y+1*s,r.width,17*s),key,AshHudStyle.Label(Mathf.RoundToInt(13*s),color,TextAnchor.MiddleCenter,true));
                GUI.Label(new Rect(r.x,r.y+44*s,r.width,17*s),seconds>.1f?$"{seconds:0.0}с":name,
                    AshHudStyle.Label(Mathf.RoundToInt(11*s),color,TextAnchor.MiddleCenter,true));
                if(active)AshHudStyle.Fill(new Rect(r.x,r.yMax-3*s,r.width,3*s),Parry);
                x+=tile+gap;
            }
        }

        private void DrawEnemy()
        {
            if(!combat || (combat.Matrix && combat.Matrix.InArena))return;
            if(combat.Boss is AltynZhauynger boss && boss.Engaged && !boss.Defeated)
            {
                AshHudStyle.BossBar("Алтын Жауынгер",boss.Health,AltynZhauynger.MaxHealth,boss.WolfHealth>0?$"Көкбөрі · {boss.WolfHealth} HP":"",Gold);
                return;
            }
            if(combat.Skeleton is SkeletonWarrior skeleton && skeleton.Health>0 && (skeleton.transform.position-transform.position).sqrMagnitude<64)
                SmallEnemy("Скелет-воин",skeleton.Health,skeleton.Body.MaxHealth);
            else if(combat.Target && combat.Target.Health>0 && (combat.Target.transform.position-transform.position).sqrMagnitude<100)
                SmallEnemy(combat.Target.DisplayName,combat.Target.Health,combat.Target.MaxHealth);
            void SmallEnemy(string name,int hp,int max)
            {
                float s=AshHudStyle.Scale,w=190*s;
                var r=new Rect(Screen.width-w-15*s,Screen.height-136*s,w,39*s);
                AshHudStyle.Panel(r,s);
                GUI.Label(new Rect(r.x+6*s,r.y+2*s,r.width-12*s,20*s),$"{name} · {hp}",AshHudStyle.Label(Mathf.RoundToInt(12*s),AshHudStyle.Text,TextAnchor.MiddleCenter,true));
                AshHudStyle.Meter(new Rect(r.x+8*s,r.y+26*s,r.width-16*s,5*s),(float)hp/max,Gold);
            }
        }

        private void DrawDamageFrame()
        {
            float lastHit = survival ? survival.DamageTakenAt : combat ? combat.TrainingDamageAt : float.NegativeInfinity;
            float remaining = Mathf.Clamp01(1f - (Time.unscaledTime - lastHit) / .65f);
            if (remaining <= 0f) return;
            if (!damageFrame) damageFrame = MakeDamageFrame();
            Color saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Pow(remaining, 1.45f));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), damageFrame, ScaleMode.StretchToFill, true);
            GUI.color = saved;
        }

        private static Texture2D MakeDamageFrame()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Damage vignette", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(2f * x / (size - 1) - 1f);
                float dy = Mathf.Abs(2f * y / (size - 1) - 1f);
                float edge = Mathf.Max(dx, dy);
                float alpha = .64f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.76f, 1f, edge))
                    + .22f * dx * dy * edge;
                pixels[y * size + x] = new Color32(208, 19, 36, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DrawHitMarker()
        {
            if (!combat) return;
            float remaining = Mathf.Clamp01(1f - (Time.unscaledTime - combat.EnemyHitAt) / .30f);
            if (remaining <= 0f) return;
            float scale = Mathf.Clamp(Screen.height / 820f, .85f, 2.1f);
            var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
            Matrix4x4 original = GUI.matrix;
            for (int i = 0; i < 4; i++)
            {
                GUI.matrix = original;
                GUIUtility.RotateAroundPivot(45f + i * 90f, center);
                float x = center.x + (7f + (1f - remaining) * 3f) * scale;
                Fill(new Rect(x - scale, center.y - 2f * scale, 13f * scale, 4f * scale),
                    new Color(.02f, .035f, .03f, remaining));
                Fill(new Rect(x, center.y - scale, 11f * scale, 2f * scale),
                    new Color(1f, .87f, .53f, remaining));
            }
            GUI.matrix = original;
        }

        private void OnDestroy()
        {
            if (damageFrame) Destroy(damageFrame);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
