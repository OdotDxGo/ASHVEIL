using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class DragonMotionPreview : MonoBehaviour
    {
        private static readonly Key[] Numbers={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,
            Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9};
        private static readonly string[] Names={
            "Стойка","Подъём корпуса","Взлёт","Полёт","Посадка",
            "Укус вперёд","Укус влево","Укус вправо","Широкий укус","Дыхание с земли",
            "Дыхание в полёте","Самонаводящиеся шары","Навесный залп","Попадание 1","Попадание 2","Особая атака (batr)","Гибель"
        };
        [SerializeField] private TextAsset data;
        [SerializeField] private SkinnedMeshRenderer combatModel;
        private MeshRenderer previewRenderer;
        private VertexMotionMesh playback;
        private float started;
        private int selection;
        private bool playing;
        private bool loop=true;
        private GUIStyle hud;

        public bool Active { get; private set; }

        public void Configure(TextAsset source,SkinnedMeshRenderer model)
        {
            data=source;
            combatModel=model;
        }

        public void Open()
        {
            if(playback==null)Load();
            Active=true;
            combatModel.enabled=false;
            previewRenderer.enabled=true;
            Play(0);
        }

        public void Close()
        {
            Active=false;
            previewRenderer.enabled=false;
            combatModel.enabled=true;
        }

        public void HandleKeys(Keyboard keyboard)
        {
            if(keyboard==null)return;
            bool shifted=keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            for(int i=0;i<Numbers.Length;i++){
                int index=shifted?(i==7?9:i+10):i;
                if(index<Names.Length && keyboard[Numbers[i]].wasPressedThisFrame)Play(index);
            }
            if(keyboard.rKey.wasPressedThisFrame)Play(selection);
            if(keyboard.lKey.wasPressedThisFrame)loop=!loop;
            if(keyboard.pKey.wasPressedThisFrame){
                if(playing)playing=false;
                else Play(selection);
            }
        }

        public void ShowBattlePose(int index,float progress)
        {
            if(Active)return;
            if(playback==null)Load();
            combatModel.enabled=false;
            previewRenderer.enabled=true;
            DrawPose(index,Mathf.Clamp01(progress));
        }

        private void Load()
        {
            playback=new VertexMotionMesh(data,"Dragon source motion preview");
            var display=new GameObject("Dragon motion display",typeof(MeshFilter),typeof(MeshRenderer));
            display.transform.SetParent(combatModel.transform,false);
            display.GetComponent<MeshFilter>().sharedMesh=playback.Mesh;
            previewRenderer=display.GetComponent<MeshRenderer>();
            previewRenderer.sharedMaterials=combatModel.sharedMaterials;
        }

        private void Play(int index)
        {
            selection=index;
            started=Time.unscaledTime;
            playing=true;
            DrawPose();
        }

        private void LateUpdate()
        {
            if(Active && playing)DrawPose();
        }

        private void DrawPose()
        {
            float duration=playback.Duration(selection);
            float elapsed=Time.unscaledTime-started;
            bool repeat=loop && selection!=Names.Length-1;
            float t=repeat?Mathf.Repeat(elapsed,duration)/duration:Mathf.Clamp01(elapsed/duration);
            DrawPose(selection,t);
        }

        private void DrawPose(int index,float progress) => playback.SetPose(index,progress);

        private void OnGUI()
        {
            if(!Active)return;
            hud??=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true,normal={textColor=new Color(.84f,1,.9f)}};
            var area=new Rect(20,20,Mathf.Min(Screen.width-40,660),198);
            GUI.Box(area,GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x+14,area.y+10,area.width-28,area.height-20));
            GUILayout.Label($"Дракон · {Names[selection]}",hud);
            GUILayout.Label("1–9 · стойка, полёт и укусы",hud);
            GUILayout.Label("Shift+1–7 · огонь в полёте, залпы, реакции, гибель\nShift+8 · дыхание с земли",hud);
            GUILayout.Label($"R · повтор   P · стоп   L · цикл {(loop?"вкл":"выкл")}   0 · выйти",hud);
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if(playback!=null)Destroy(playback.Mesh);
        }
    }
}
