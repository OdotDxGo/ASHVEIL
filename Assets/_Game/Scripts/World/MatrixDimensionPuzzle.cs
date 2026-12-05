using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class MatrixDimensionPuzzle : MonoBehaviour
    {
        private static readonly Vector3 Center=new(325f,3f,220f);
        private readonly Vector3[] sourcePositions={new(-3f,.65f,-4f),new(3f,.65f,-.5f),new(0,.65f,2f)};
        private readonly Vector3[] socketPositions={new(3f,.65f,6.6f),new(-3f,.65f,6.6f),new(0,.65f,6.6f)};
        private readonly Color[] colors={new(.65f,.11f,1f),new(.02f,.87f,1f),new(1f,.18f,.09f)};
        private readonly List<Material> materials=new();
        private readonly Transform[] blocks=new Transform[3],sockets=new Transform[3];
        private readonly bool[] inserted=new bool[3];
        private MatrixKeeper owner;
        private AssassinCombat combat;
        private AssassinMovement movement;
        private ArchitectGuide architect;
        private Transform portal;
        private int held=-1,count;
        private float started,noticeUntil;
        private string notice;
        private bool done;
        private GUIStyle text,heading;
        public bool Active {get;private set;}
        public Vector3 Objective => done?Center+new Vector3(0,1.1f,9.4f):Center+new Vector3(0,1.2f,6.6f);

        public static MatrixDimensionPuzzle Enter(MatrixKeeper keeper,AssassinCombat player)
        {
            var root=new GameObject("Matrix · isolated TV base dimension");
            root.transform.position=Center;
            var puzzle=root.AddComponent<MatrixDimensionPuzzle>();
            puzzle.owner=keeper;puzzle.combat=player;puzzle.movement=player.GetComponent<AssassinMovement>();
            puzzle.architect=FindFirstObjectByType<ArchitectGuide>();
            puzzle.Build();
            puzzle.started=Time.time;puzzle.Active=true;
            puzzle.movement.Respawn(Center+new Vector3(0,.06f,-8.8f),Quaternion.identity,false);
            return puzzle;
        }

        private Material Make(Color color,bool emissive=false,Texture2D texture=null)
        {
            var shader=Shader.Find(emissive?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
            var material=new Material(shader);
            material.SetColor("_BaseColor",color);
            if(texture)material.SetTexture("_BaseMap",texture);
            materials.Add(material);return material;
        }

        private Transform Part(string name,Vector3 local,Vector3 size,Material material, bool solid=true,Transform parent=null)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name=name;obj.transform.SetParent(parent?parent:transform,false);
            obj.transform.localPosition=local;obj.transform.localScale=size;
            obj.GetComponent<Renderer>().sharedMaterial=material;
            if(!solid)obj.GetComponent<Collider>().enabled=false;
            return obj.transform;
        }

        private void Build()
        {
            var dark=Make(new Color(.12f,.14f,.18f));
            var metal=Make(new Color(.76f,.8f,.85f),false,Resources.Load<Texture2D>("MatrixKeeper/FloorPanel"));
            var wall=Make(new Color(.63f,.68f,.74f),false,Resources.Load<Texture2D>("MatrixKeeper/WallPanel"));
            var cyan=Make(new Color(.025f,.9f,1f),true);
            LoadBase();
            // A continuous walkable platform inside the imported facility.
            Part("Puzzle floor",new Vector3(0,-.25f,0),new Vector3(10.2f,.5f,21.2f),dark);
            for(int x=-2;x<=2;x++)
            for(int z=-5;z<=5;z++)
            {
                Vector3 cell=new(x*2f,.014f,z*1.9f);
                Part("Technical floor module",cell,new Vector3(1.95f,.035f,1.85f),metal,false);
                Part("Floor conductor",cell+new Vector3(0,.026f,-.92f),new Vector3(1.95f,.014f,.035f),cyan,false);
            }
            foreach(int side in new[]{-1,1})
            {
                Part("Safety wall",new Vector3(side*5.2f,1.1f,0),new Vector3(.25f,2.2f,21.2f),wall);
                Part("Edge light",new Vector3(side*5.04f,1.55f,0),new Vector3(.045f,.055f,21.2f),cyan,false);
            }
            Part("Rear wall",new Vector3(0,1.25f,-10.65f),new Vector3(10.5f,2.5f,.3f),wall);
            Part("Exit wall",new Vector3(0,1.25f,10.65f),new Vector3(10.5f,2.5f,.3f),wall);
            for(int z=-8;z<=8;z+=5)
            {
                var lamp=new GameObject("Dimension cyan illumination",typeof(Light));
                lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(0,4.1f,z);
                var light=lamp.GetComponent<Light>();light.type=LightType.Point;light.color=new Color(.35f,.7f,1f);
                light.intensity=6;light.range=11;light.shadows=LightShadows.None;
            }
            for(int i=0;i<3;i++)
            {
                var glow=Make(colors[i],true);
                blocks[i]=Part("Transfer block "+i,sourcePositions[i],Vector3.one*.63f,metal,false);
                foreach(int side in new[]{-1,1})
                {
                    Part("Power core",new Vector3(side*.51f,0,0),new Vector3(.08f,.70f,.70f),glow,false,blocks[i]);
                    Part("Power core",new Vector3(0,0,side*.51f),new Vector3(.70f,.70f,.08f),glow,false,blocks[i]);
                    Part("Power core",new Vector3(0,side*.51f,0),new Vector3(.70f,.08f,.70f),glow,false,blocks[i]);
                }
                sockets[i]=Part("Receiver "+i,socketPositions[i]-Vector3.up*.53f,new Vector3(1.45f,.22f,1.45f),dark);
                for(int side=-1;side<=1;side+=2)
                {
                    Part("Receiver color",socketPositions[i]+new Vector3(side*.68f,-.34f,0),new Vector3(.11f,.14f,1.35f),glow,false);
                    Part("Receiver color",socketPositions[i]+new Vector3(0,-.34f,side*.68f),new Vector3(1.35f,.14f,.1f),glow,false);
                }
                Part("Receiver terminal",socketPositions[i]+new Vector3(0,.46f,.87f),new Vector3(.55f,.85f,.18f),glow,false);
            }
            portal=new GameObject("Return portal").transform;portal.SetParent(transform,false);portal.localPosition=new Vector3(0,0,9.1f);
            Part("Portal side",new Vector3(-1.25f,1.55f,0),new Vector3(.5f,3.1f,.55f),wall,true,portal);
            Part("Portal side",new Vector3(1.25f,1.55f,0),new Vector3(.5f,3.1f,.55f),wall,true,portal);
            Part("Portal lintel",new Vector3(0,3.15f,0),new Vector3(3,.4f,.55f),wall,true,portal);
            Part("Return field",new Vector3(0,1.55f,0),new Vector3(1.95f,2.7f,.04f),cyan,false,portal);
            portal.gameObject.SetActive(false);
        }

        private void LoadBase()
        {
            var prefab=Resources.Load<GameObject>("MatrixDimension/Base");
            if(!prefab)return;
            var pivot=new GameObject("Imported TV base").transform;pivot.SetParent(transform,false);
            var model=Instantiate(prefab,pivot,false);
            foreach(var anim in model.GetComponentsInChildren<Animator>(true))anim.enabled=false;
            foreach(var anim in model.GetComponentsInChildren<Animation>(true))anim.enabled=false;
            var renderers=model.GetComponentsInChildren<Renderer>(true);
            var floor=renderers.FirstOrDefault(r=>r.name=="Object_56");
            if(!floor)floor=renderers.FirstOrDefault(r=>r.name=="Object_65");
            if(floor)
            {
                if(floor.bounds.size.x>floor.bounds.size.z)pivot.localRotation=Quaternion.Euler(0,90,0);
                Bounds bounds=floor.bounds;
                float scale=23f/Mathf.Max(.1f,bounds.size.z);
                Vector3 center=transform.InverseTransformPoint(bounds.center);
                float bottom=bounds.max.y-transform.position.y;
                pivot.localScale=Vector3.one*scale;
                pivot.localPosition=new Vector3(-center.x*scale,-bottom*scale-.06f,-center.z*scale);
                Debug.Log("MATRIX DIMENSION FLOOR "+floor.name+" "+floor.bounds);
            }
            var mapped=new Dictionary<string,Material>();
            foreach(var renderer in renderers)
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var old=slots[i];if(!old)continue;
                    if(!mapped.TryGetValue(old.name,out var material))
                    {
                        var tex=Resources.Load<Texture2D>("MatrixDimension/"+old.name);
                        Color color=tex?Color.white:old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):new Color(.46f,.48f,.49f);
                        material=Make(color,false,tex);mapped.Add(old.name,material);
                    }
                    slots[i]=material;
                }
                renderer.sharedMaterials=slots;
            }
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
        }

        private void Update()
        {
            if(!Active || Time.timeScale<=0 || combat.GetComponent<AssassinSurvival>().ResolvingDeath)return;
            float age=Time.time-started;
            if(architect && age<3.2f)architect.ShowScan(Objective,Mathf.Clamp01(age/3.2f));
            else if(architect && age<3.35f)architect.EndScan();
            if(combat.transform.position.y<Center.y-3f)
            {movement.Respawn(Center+new Vector3(0,.06f,-8.8f),Quaternion.identity,false);return;}
            if(done)
            {
                if(Vector3.Distance(combat.transform.position,Center+new Vector3(0,.05f,9.1f))<1.6f)
                {Active=false;if(architect)architect.EndScan();owner.ReturnFromDimension();}
                return;
            }
            if(Cursor.lockState!=CursorLockMode.Locked)return;
            var key=Keyboard.current;
            if(key==null)return;
            if(key.eKey.wasPressedThisFrame && held<0)
            {
                float best=.83f;
                for(int i=0;i<3;i++)
                {
                    if(inserted[i])continue;
                    Vector3 delta=blocks[i].position-combat.Aim.position;
                    if(delta.magnitude>5.2f || delta.sqrMagnitude<.01f)continue;
                    float dot=Vector3.Dot(delta.normalized,combat.Aim.forward);
                    if(dot>best){best=dot;held=i;}
                }
                if(held>=0)GameJamPolish.For(combat)?.Pull();
            }
            if(held>=0 && key.eKey.isPressed)
            {
                Vector3 point=combat.Aim.position+combat.Aim.forward*2.35f;
                point.x=Mathf.Clamp(point.x,Center.x-4.35f,Center.x+4.35f);
                point.z=Mathf.Clamp(point.z,Center.z-9.5f,Center.z+9.4f);
                point.y=Mathf.Clamp(point.y,Center.y+.50f,Center.y+1.35f);
                blocks[held].position=Vector3.MoveTowards(blocks[held].position,point,Time.deltaTime*8.5f);
            }
            if(held>=0 && !key.eKey.isPressed)
            {
                int index=held;held=-1;
                Vector3 target=Center+socketPositions[index];
                if(Vector3.Distance(blocks[index].position,target)<1.05f)
                {
                    inserted[index]=true;count++;
                    blocks[index].position=target;
                    blocks[index].rotation=Quaternion.identity;
                    GameJamPolish.For(combat)?.Discover("Цепь восстановлена · "+count+"/3");
                    if(count==3){done=true;portal.gameObject.SetActive(true);GameJamPolish.For(combat)?.PortalSound(portal.position);}
                }
                else if(socketPositions.Where((p,i)=>i!=index).Any(p=>Vector3.Distance(blocks[index].position,Center+p)<1.15f))
                {notice="Несовместимый разъём · найди цвет блока";noticeUntil=Time.time+2.2f;}
                blocks[index].position=new Vector3(blocks[index].position.x,Center.y+.65f,blocks[index].position.z);
            }
        }

        private void OnGUI()
        {
            if(!Active || Event.current.type!=EventType.Repaint)return;
            float w=Screen.width,h=Screen.height;
            heading??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,normal={textColor=new Color(.44f,1f,.95f)}};
            text??=new GUIStyle(heading){wordWrap=true,fontStyle=FontStyle.Normal};
            heading.fontSize=Mathf.Clamp(Screen.height/34,17,29);
            text.fontSize=Mathf.Clamp(Screen.height/43,13,22);
            var panel=new Rect(w*.22f,h*.10f,w*.56f,72);
            AshHudStyle.Fill(panel,new Color(.01f,.035f,.055f,.92f));
            GUI.Label(new Rect(panel.x,panel.y+3,panel.width,30),done?"ЦЕПЬ ВОССТАНОВЛЕНА":"ИЗОЛИРОВАННОЕ ИЗМЕРЕНИЕ · "+count+"/3",heading);
            string message=Time.time<noticeUntil?notice:done?"Войди в портал, чтобы вернуться к Хранителю":
                held>=0?"Удерживай E и перенеси блок к разъёму того же цвета":"АРХИТЕКТОР · Наведи прицел на блок и удерживай E";
            GUI.Label(new Rect(panel.x+5,panel.y+34,panel.width-10,34),message,text);
        }

        private void OnDestroy()
        {
            if(architect)architect.EndScan();
            foreach(var material in materials)if(material)Destroy(material);
        }
    }
}
