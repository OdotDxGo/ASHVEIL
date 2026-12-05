using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class MerchantYurt : MonoBehaviour
    {
        public const int SabrePrice = 60;
        public const int BlessingPrice = 50;
        public const int FlaskPrice = 45;

        [SerializeField] private AssassinSurvival player;
        private bool open;
        public static bool MenuOpen {get;private set;}
        private float previousScale;
        private int selection;
        private bool inVisit;
        private AsykMatch asyk = new();
        private bool hammerUser;
        private string SmithItem => hammerUser ? "тяжёлый боёк" : "степная сабля";
        private string DefaultItem => hammerUser ? "обычный боёк" : "клинок ассасина";
        private string feedback;
        private GUIStyle title;
        private GUIStyle body;

        public void Configure(AssassinSurvival survival) => player = survival;

        private void Start() => hammerUser = player.GetComponent<GuardianFirstPerson>() != null;

        private bool Nearby => (transform.position - player.transform.position).sqrMagnitude <= 2.45f * 2.45f;

        private void Update()
        {
            bool insideYurt = (transform.position - player.transform.position).sqrMagnitude <= 2.95f * 2.95f;
            if (!insideYurt && inVisit)
            {
                inVisit = false;
                asyk = new AsykMatch();
                feedback = "";
            }
            else if (Nearby)
                inVisit = true;

            if (!Nearby || player.ResolvingDeath || (!open && Cursor.lockState != CursorLockMode.Locked))
            {
                Close();
                return;
            }
            asyk.Update(Time.unscaledTime);

            Keyboard keys = Keyboard.current;
            if(keys==null)return;
            if(!open && Time.timeScale<=0f)return;
            if (keys.yKey.wasPressedThisFrame || (open && keys.escapeKey.wasPressedThisFrame))
            {
                GameJamPolish.For(player)?.ButtonSound();
                if(open){Close();return;}
                player.GetComponent<CombatImpact>()?.Clear();
                open=true;MenuOpen=true;selection=0;previousScale=Time.timeScale;
                Time.timeScale=0f;
                Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
                feedback = "";
                return;
            }
            if (!open)
                return;
            bool confirm=keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame;
            if(confirm || keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.digit1Key.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame || keys.digit3Key.wasPressedThisFrame || keys.digit4Key.wasPressedThisFrame)
                GameJamPolish.For(player)?.ButtonSound();
            if (asyk.Started && !asyk.Finished)
            {
                if(confirm||keys.digit4Key.wasPressedThisFrame)asyk.PlayOrThrow(Time.unscaledTime);
                return;
            }
            if(keys.upArrowKey.wasPressedThisFrame)selection=(selection+4)%5;
            if(keys.downArrowKey.wasPressedThisFrame)selection=(selection+1)%5;
            if(confirm)
            {
                if(selection==4)Close();
                else if(selection==3)asyk.PlayOrThrow(Time.unscaledTime);
                else Purchase(selection+1);
                return;
            }
            if(keys.digit4Key.wasPressedThisFrame){selection=3;asyk.PlayOrThrow(Time.unscaledTime);return;}
            if (keys?.digit1Key.wasPressedThisFrame == true)
                Purchase(1);
            else if (keys?.digit2Key.wasPressedThisFrame == true)
                Purchase(2);
            else if (keys?.digit3Key.wasPressedThisFrame == true)
                Purchase(3);
        }

        private void Close()
        {
            if(!open)return;
            open=false;MenuOpen=false;
            if(Time.timeScale==0f)Time.timeScale=previousScale;
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        }
        private void OnDestroy(){if(open){MenuOpen=false;if(Time.timeScale==0f)Time.timeScale=previousScale;}}

        private void Purchase(int item)
        {
            if (item == 1 && player.SabreOwned)
            {
                player.SwapWeapon();
                feedback = "Оружие сменено";
                return;
            }

            bool bought = item switch
            {
                1 => player.TryBuySabre(asyk.Price(SabrePrice)),
                2 => player.TryBuyBlessing(asyk.Price(BlessingPrice)),
                3 => player.TryBuyFlaskUpgrade(asyk.Price(FlaskPrice)),
                _ => false
            };

            feedback = bought ? item switch
            {
                1 => "Покупка экипирована",
                2 => "Оружие зачаровано",
                _ => "Фляги улучшены"
            } : item switch
            {
                2 when player.WeaponBlessed => "Чары уже наложены",
                3 when player.FlaskImproved => "Фляги уже улучшены",
                _ => "Мало золота"
            };
            if (bought)
                asyk.ConsumeDiscount();
        }

        private void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint || !Nearby || player.ResolvingDeath || (!open && Cursor.lockState != CursorLockMode.Locked))
                return;
            if (!open)
            {
                var hint=new Rect((Screen.width-220)*.5f,Screen.height*.5f+45,220,28);
                AshHudStyle.Panel(hint,1f);
                GUI.Label(hint,"Y · Торговцы",AshHudStyle.Label(14,AshHudStyle.Text,TextAnchor.MiddleCenter));
                return;
            }

            GUI.depth=-120;
            AshHudStyle.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.008f,.015f,.025f,.90f));
            title ??= AshHudStyle.Label(21,AshHudStyle.Accent,TextAnchor.MiddleLeft,true);
            body ??= AshHudStyle.Label(15,AshHudStyle.Text);
            float width = Mathf.Min(650, Screen.width - 28);
            float x = (Screen.width - width) * .5f;
            float y = (Screen.height - 405) * .5f;
            AshHudStyle.Panel(new Rect(x,y,width,405),1f);
            GUI.Label(new Rect(x+20,y+10,width-40,36),"ТОРГОВЦЫ",title);
            GUI.Label(new Rect(x+20,y+10,width-40,36),$"Золото  {player.Gold}",AshHudStyle.Label(18,AshHudStyle.Gold,TextAnchor.MiddleRight,true));
            if (asyk.Started && !asyk.Finished)
            {
                DrawAsyk(x, y, width);
                return;
            }

            Row(0,player.SabreOwned?"Сменить оружие":SmithItem,player.SabreOwned?(player.SabreEquipped?SmithItem:DefaultItem):$"{asyk.Price(SabrePrice)} золота");
            Row(1,"Чары · +4 урона",player.WeaponBlessed?"Получено":$"{asyk.Price(BlessingPrice)} золота");
            Row(2,"Кумыс · +20 HP за глоток",player.FlaskImproved?"Получено":$"{asyk.Price(FlaskPrice)} золота");
            Row(3,"Асық ату",asyk.Finished?$"{asyk.Hits}/3 · скидка {asyk.Discount}%":"Выиграй скидку");
            Row(4,"Выйти","");
            GUI.Label(new Rect(x+20,y+323,width-40,29),feedback,body);
            GUI.Label(new Rect(x+20,y+363,width-40,28),"↑ ↓ выбор   Enter подтвердить   Esc закрыть",AshHudStyle.Label(15,AshHudStyle.Gold,TextAnchor.MiddleCenter));
            void Row(int i,string label,string detail)=>AshHudStyle.MenuRow(new Rect(x+20,y+56+i*52,width-40,45),label,detail,selection==i);
        }
        private void DrawAsyk(float x, float y, float width)
        {
            GUI.Label(new Rect(x + 18, y + 46, width - 36, 27), $"Асық ату · броски {asyk.Shots}/3 · попадания {asyk.Hits}", title);
            GUI.Label(new Rect(x + 18, y + 82, width - 36, 38), "Нажми Enter, когда метка в выделенной зоне.", body);

            var track = new Rect(x + 24, y + 172, width - 48, 13);
            var amber = new Color(.94f, .73f, .37f);
            var mint = new Color(.26f, .62f, .49f);
            Fill(track, new Color(.30f, .23f, .19f));
            Fill(new Rect(track.center.x - track.width * AsykMatch.HitWindow, track.y,
                track.width * AsykMatch.HitWindow * 2f, track.height), mint);
            float aim = asyk.InFlight ? asyk.LastAim : asyk.Marker(Time.unscaledTime);
            Fill(new Rect(track.x + track.width * aim - 2, track.y - 4, 4, track.height + 8), amber);

            float travel = asyk.InFlight ? asyk.Flight(Time.unscaledTime) : 0f;
            float stoneX = Mathf.Lerp(x + 34, AsykMatchPoint(track, asyk.LastAim), travel);
            float stoneY = y + 151 - 35f * Mathf.Sin(travel * Mathf.PI);
            if (asyk.InFlight)
            {
                var saved = GUI.matrix;
                var stone = new Rect(stoneX, stoneY, 15, 10);
                GUIUtility.RotateAroundPivot(460f * travel, stone.center);
                Fill(stone, amber);
                Fill(new Rect(stone.x + 2, stone.y + 2, 9, 3), new Color(.98f, .89f, .60f));
                GUI.matrix = saved;
            }

            string state = asyk.InFlight ? "Асық летит" : asyk.Shots == 0 ? "1 / 2 / 3 попадания · скидка 10 / 25 / 50%"
                : asyk.LastHit ? "Попадание!" : "Мимо";
            GUI.Label(new Rect(x + 18, y + 216, width - 36, 34), state, body);
            GUI.Label(new Rect(x + 18, y + 365, width - 36, 29), "Enter · Бросить     Esc · Закрыть", body);
        }

        private static float AsykMatchPoint(Rect track, float aim) => track.x + track.width * aim - 7;

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

    }
}
