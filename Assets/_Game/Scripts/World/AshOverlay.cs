using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(-100)]
    public sealed class AshOverlay : MonoBehaviour
    {
        private readonly List<(Transform body, float height, Func<string> label)> names = new();
        private AssassinCombat player;
        private AssassinSurvival survival;
        private Camera view;
        private bool paused;
        private bool settingsOpen;
        private int selection;
        private GameSettings settings;
        private float previousScale;
        private GUIStyle nameStyle, heading, button;
        public bool Paused => paused;

        public void Configure(AssassinCombat combat)
        {
            player = combat;
            survival = combat.GetComponent<AssassinSurvival>();
            view = combat.Aim.GetComponent<Camera>();
            settings=gameObject.AddComponent<GameSettings>();
            settings.Configure(view);
        }

        public void Track(Transform body, float height, Func<string> label)
        {
            names.Add((body, height, label));
        }

        private void Update()
        {
            var keys=Keyboard.current;
            if(keys==null || !survival)return;
            if(paused)
            {
                if(keys.escapeKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame ||
                    keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
                    (settingsOpen && selection<3 && (keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)))
                    GameJamPolish.For(player)?.ButtonSound();
                if(keys.escapeKey.wasPressedThisFrame)
                {
                    if(settingsOpen){settingsOpen=false;selection=1;}else Resume();
                    return;
                }
                int count=settingsOpen?5:3;
                if(keys.upArrowKey.wasPressedThisFrame)selection=(selection+count-1)%count;
                if(keys.downArrowKey.wasPressedThisFrame)selection=(selection+1)%count;
                if(settingsOpen && selection<3)
                {
                    if(keys.leftArrowKey.wasPressedThisFrame)settings.Adjust(selection,-1);
                    if(keys.rightArrowKey.wasPressedThisFrame)settings.Adjust(selection,1);
                }
                if(keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                {
                    if(settingsOpen)
                    {
                        if(selection==3)settings.ResetDefaults();
                        else if(selection==4){settingsOpen=false;selection=1;}
                    }
                    else if(selection==0)Resume();
                    else if(selection==1){settingsOpen=true;selection=0;}
                    else
                    {
                        paused=false;Time.timeScale=1;
                        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    }
                }
                return;
            }
            if(!keys.escapeKey.wasPressedThisFrame || survival.ResolvingDeath || Time.timeScale<=0 ||
                MerchantYurt.MenuOpen || GameJamPolish.For(player)?.Opening==true || GameJamPolish.For(player)?.ChoosingReward==true)return;
            player.GetComponent<CombatImpact>()?.Clear();
            GameJamPolish.For(player)?.ButtonSound();
            paused=true;settingsOpen=false;selection=0;
            previousScale=Time.timeScale;Time.timeScale=0;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
        }

        private void Resume()
        {
            paused = false;
            settingsOpen=false;
            Time.timeScale = previousScale;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDestroy()
        {
            if (paused) Time.timeScale = previousScale;
        }

        private void OnGUI()
        {
            if (paused) { if(Event.current.type==EventType.Repaint)DrawMenu(); return; }
            if (Event.current.type != EventType.Repaint || !view || survival.ResolvingDeath ||
                Cursor.lockState != CursorLockMode.Locked || MerchantYurt.MenuOpen || GameJamPolish.For(player)?.Opening==true || GameJamPolish.For(player)?.ChoosingReward==true) return;
            nameStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            nameStyle.fontSize = Mathf.Clamp(Screen.height / 54, 13, 21);
            for (int i = names.Count - 1; i >= 0; i--)
            {
                var (body, height, label) = names[i];
                if (!body) { names.RemoveAt(i); continue; }
                if (!body.gameObject.activeInHierarchy) continue;
                Vector3 at = body.position + Vector3.up * height;
                var screen = view.WorldToScreenPoint(at);
                if (screen.z <= 0 || screen.z > 25 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height) continue;
                string title = label();
                if (string.IsNullOrEmpty(title)) continue;
                if (Physics.Linecast(view.transform.position, at, out var wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !wall.transform.IsChildOf(body) && !wall.transform.IsChildOf(player.transform)) continue;
                float width = nameStyle.CalcSize(new GUIContent(title)).x + 20;
                var rect = new Rect(screen.x - width / 2, Screen.height - screen.y - 24, width, 23);
                var previous = GUI.color;
                GUI.color = new Color(.025f,.059f,.049f,.84f);
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
                GUI.color = previous;
                nameStyle.normal.textColor = new Color(.79f,1,.87f);
                GUI.Label(rect,title,nameStyle);
            }
        }

        private void DrawMenu()
        {
            GUI.depth = -120;
            AshHudStyle.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.008f,.015f,.025f,.91f));
            float width=Mathf.Min(Screen.width-32,520),height=settingsOpen?390:270;
            var panel=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
            AshHudStyle.Panel(panel,1f);
            GUI.Label(new Rect(panel.x,panel.y+14,width,43),settingsOpen?"НАСТРОЙКИ":"ПАУЗА",
                AshHudStyle.Label(28,AshHudStyle.Accent,TextAnchor.MiddleCenter,true));
            if(settingsOpen)
            {
                Row(0,"Громкость",$"{GameSettings.MasterVolume:P0}");
                Row(1,"Чувствительность",$"{GameSettings.MouseSensitivity:F1}×");
                Row(2,"Яркость",$"{GameSettings.Brightness:P0}");
                Row(3,"Сбросить настройки","");
                Row(4,"Назад","");
            }
            else {Row(0,"Продолжить","");Row(1,"Настройки","");Row(2,"Начать заново","");}
            GUI.Label(new Rect(panel.x+12,panel.yMax-39,width-24,28),
                settingsOpen?"↑ ↓ выбор   ← → изменить   Enter / Esc":"↑ ↓ выбор   Enter подтвердить   Esc выход",
                AshHudStyle.Label(14,AshHudStyle.Gold,TextAnchor.MiddleCenter));
            void Row(int i,string label,string value)=>AshHudStyle.MenuRow(new Rect(panel.x+25,panel.y+64+i*53,width-50,46),label,value,selection==i);
        }
    }
}
