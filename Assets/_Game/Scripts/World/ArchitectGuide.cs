using UnityEngine;

namespace ForgottenKhan
{
    public sealed class ArchitectGuide : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform hologram;
        [SerializeField] private Transform[] rings;
        [SerializeField] private Material scanInk;
        private LineRenderer[] rays;
        private Light glow;
        private bool scanning;
        private bool introFinished;
        private bool finale;
        private Quaternion[] ringRest;
        private Transform openingCube;
        private float openingAt;
        private float openingLineDuration=7f;
        private AudioSource openingVoice;
        private int materialized;

        public void Configure(Transform target, Transform projection, Transform[] orbitRings, Material ink)
        {
            player = target;
            hologram = projection;
            rings = orbitRings;
            scanInk = ink;
        }

        private void Awake()
        {
            ringRest = new Quaternion[rings.Length];
            for (int i = 0; i < rings.Length; i++) ringRest[i] = rings[i].localRotation;
            glow = hologram.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 3.8f;
            glow.color = new Color(.12f,1f,.54f);
            glow.intensity = 2f;
            rays = new LineRenderer[4];
            for (int i = 0; i < rays.Length; i++)
            {
                var line = new GameObject("Architect scan light", typeof(LineRenderer));
                line.transform.SetParent(transform,false);
                rays[i] = line.GetComponent<LineRenderer>();
                rays[i].sharedMaterial = scanInk;
                rays[i].positionCount = 2;
                rays[i].startWidth = i == 3 ? .029f : .014f;
                rays[i].endWidth = i == 3 ? .029f : .006f;
                rays[i].enabled = false;
            }
        }

        private void Start()
        {
            player.GetComponent<AssassinCombat>().Overlay?.Track(hologram, .74f, () => "Архитектор");
            openingAt=Time.unscaledTime;
            openingVoice=gameObject.AddComponent<AudioSource>();
            openingVoice.playOnAwake=false;openingVoice.pitch=1f;openingVoice.spatialBlend=.25f;
            var clip=Resources.Load<AudioClip>("MatrixKeeper/ArchitectIntroDialogue");
            if(clip){openingLineDuration=clip.length+.15f;openingVoice.PlayOneShot(clip,.7f);}
            var cube=new GameObject("Architect materialization cube");
            openingCube=cube.transform;openingCube.SetParent(transform,false);
            for(int axis=0;axis<3;axis++)
            for(int i=0;i<4;i++)
            {
                var edge=new GameObject("Holographic edge").AddComponent<LineRenderer>();
                edge.transform.SetParent(openingCube,false);edge.useWorldSpace=false;
                edge.sharedMaterial=scanInk; edge.positionCount=2;
                edge.startWidth=edge.endWidth=.035f;
                float a=(i&1)==0?-.5f:.5f,b=(i&2)==0?-.5f:.5f;
                var from=axis==0?new Vector3(-.5f,a,b):axis==1?new Vector3(a,-.5f,b):new Vector3(a,b,-.5f);
                var to=axis==0?new Vector3(.5f,a,b):axis==1?new Vector3(a,.5f,b):new Vector3(a,b,.5f);
                edge.SetPosition(0,from);edge.SetPosition(1,to);
            }
        }

        private void LateUpdate()
        {
            float time = finale?Time.unscaledTime:Time.time;
            for (int i = 0; i < rings.Length; i++)
                rings[i].localRotation = ringRest[i] * Quaternion.AngleAxis(time * (i % 2 == 0 ? 24f : -31f), Vector3.forward);
            if (scanning || finale) return;
            introFinished |= player.position.z > 4f;
            hologram.gameObject.SetActive(!introFinished);
            if (introFinished) {if(openingCube)openingCube.gameObject.SetActive(false);return;}
            float fraction = Mathf.InverseLerp(-5.55f,3.9f,player.position.z);
            hologram.position = new Vector3(Mathf.Lerp(-1.05f,-.54f,fraction),
                1.57f + .11f*Mathf.Sin(time*2.4f),Mathf.Lerp(-2.6f,5.65f,fraction));
            hologram.rotation = Quaternion.Euler(9f,36f+time*23f,7f);
            hologram.localScale = Vector3.one * .78f;
            float age=Time.unscaledTime-openingAt;
            if(openingCube && age<3.1f)
            {
                float appear=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.45f)/2.25f));
                float jitter=Mathf.Sin(age*37f)*.035f*(1-appear);
                openingCube.position=hologram.position+new Vector3(jitter,0,0);
                openingCube.rotation=Quaternion.Euler(age*36,age*75,20);
                openingCube.localScale=Vector3.one*Mathf.Lerp(.40f,1.65f,appear);
                hologram.gameObject.SetActive(age>.45f && (age>2.35f || ((int)(age*13f))%5!=0));
                hologram.localScale=Vector3.one*Mathf.Lerp(.08f,.78f,appear);
                hologram.position+=new Vector3(jitter,0,0);
            }
            else if(openingCube && materialized==0){materialized=1;openingCube.gameObject.SetActive(false);}
        }

        public void ShowScan(Vector3 target, float progress)
        {
            if(openingCube)openingCube.gameObject.SetActive(false);
            scanning = true;
            introFinished = true;
            hologram.gameObject.SetActive(true);
            float approach = Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.25f,progress));
            float sweep = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1,progress));
            float x = Mathf.Lerp(-1.62f,1.22f,sweep);
            float y = Mathf.Lerp(1.48f,-1.38f,sweep);
            var start = target + new Vector3(-2.6f,-1.35f,-1.85f);
            var pass = target + new Vector3(x,y,-.80f);
            hologram.position = Vector3.Lerp(start,pass,approach);
            hologram.rotation = Quaternion.Euler(12f,48f+progress*280f,8f);
            hologram.localScale = Vector3.one * Mathf.Lerp(.48f,.64f,approach);
            for (int i = 0; i < rays.Length; i++) rays[i].enabled = progress >= .23f;
            for (int i = 0; i < 3; i++)
            {
                rays[i].SetPosition(0,hologram.position);
                rays[i].SetPosition(1,target + new Vector3((i-1)*1.53f,y,-.09f));
            }
            rays[3].SetPosition(0,target+new Vector3(-1.71f,y,-.10f));
            rays[3].SetPosition(1,target+new Vector3(1.71f,y,-.10f));
        }

        public void EndScan()
        {
            if (!scanning) return;
            scanning = false;
            hologram.gameObject.SetActive(false);
            foreach (var ray in rays) ray.enabled = false;
        }

        public void BeginFinale()
        {
            EndScan();introFinished=true;finale=true;
            if(openingCube)openingCube.gameObject.SetActive(false);
            hologram.gameObject.SetActive(true);
        }

        public void PoseFinale(Transform camera,float age)
        {
            if(!finale || !camera)return;
            float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/1.2f));
            hologram.position=camera.position+camera.forward*2.8f+camera.right*.68f+camera.up*(.08f+.06f*Mathf.Sin(age*2.4f));
            hologram.rotation=Quaternion.Euler(8f,age*32f,6f);
            hologram.localScale=Vector3.one*Mathf.Lerp(.12f,.9f,reveal);
        }

        public void EndFinale()
        {
            if(!finale)return;
            finale=false;hologram.gameObject.SetActive(false);
        }

        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || Time.unscaledTime-openingAt>openingLineDuration)return;
            const string line="АРХИТЕКТОР · Сигнал восстановлен. Ты здесь, вопреки системе. Слушай мой голос. Я проведу тебя.";
            var style=new GUIStyle(GUI.skin.label){wordWrap=true,alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/40,15,25),normal={textColor=new Color(.66f,1f,.86f)}};
            float width=Screen.width*.68f,pad=10f*AshHudStyle.Scale;
            float height=Mathf.Max(58f,style.CalcHeight(new GUIContent(line),width-pad*2)+pad*2);
            var rect=new Rect((Screen.width-width)*.5f,Screen.height*.72f,width,height);
            int depth=GUI.depth;GUI.depth=-130;
            AshHudStyle.Fill(rect,new Color(.015f,.035f,.032f,.88f));
            GUI.Label(new Rect(rect.x+pad,rect.y+pad,rect.width-pad*2,rect.height-pad*2),line,style);
            GUI.depth=depth;
        }
    }
}
