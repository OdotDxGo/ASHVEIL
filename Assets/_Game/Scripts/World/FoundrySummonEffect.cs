using UnityEngine;

namespace ForgottenKhan
{
    public sealed class FoundrySummonEffect : MonoBehaviour
    {
        private readonly Transform[] fragments = new Transform[12];
        private readonly Vector3[] velocities = new Vector3[12];
        private Transform floorSeal;
        private Light pulse;
        private float burstAge = -1f;
        private float age;

        public void Configure(Material magic, Material rock)
        {
            floorSeal = new GameObject("Cracked summoning seal").transform;
            floorSeal.SetParent(transform,false);
            for (int band=0;band<2;band++)
            {
                var circle = Stroke(floorSeal, magic, band==0 ? .029f : .015f, 48);
                circle.loop=true;
                for (int k=0;k<48;k++)
                    circle.SetPosition(k,Quaternion.AngleAxis(k*7.5f,Vector3.up)*Vector3.forward*(band==0?1.02f:.78f)+Vector3.up*.026f);
            }
            for(int i=0;i<12;i++)
            {
                float angle=i*30f+11f;
                Vector3 outward=Quaternion.AngleAxis(angle,Vector3.up)*Vector3.forward;
                Vector3 sideways=Vector3.Cross(outward,Vector3.up);
                var crack=Stroke(floorSeal,magic,.021f,4);
                crack.SetPosition(0,outward*.12f+Vector3.up*.029f);
                crack.SetPosition(1,outward*.37f+sideways*.12f+Vector3.up*.029f);
                crack.SetPosition(2,outward*.72f-sideways*.065f+Vector3.up*.029f);
                crack.SetPosition(3,outward*(.98f+(i%4)*.16f)+Vector3.up*.029f);
                var shard=GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name="Dislodged floor stone";
                var collider=shard.GetComponent<Collider>();
                collider.enabled=false;
                Destroy(collider);
                shard.transform.SetParent(transform,false);
                shard.transform.localScale=new Vector3(.09f+i%4*.045f,.065f+i%3*.03f,.115f+i%5*.026f);
                shard.GetComponent<Renderer>().sharedMaterial=rock;
                shard.SetActive(false);
                fragments[i]=shard.transform;
                velocities[i]=outward*(.55f+i%5*.33f)+Vector3.up*(1.35f+i%4*.57f);
            }
            var lamp=new GameObject("Light under the stone",typeof(Light));
            lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=Vector3.up*.23f;
            pulse=lamp.GetComponent<Light>();
            pulse.type=LightType.Point;
            pulse.color=new Color(.14f,1f,.48f);
            pulse.range=4.3f;
        }

        private static LineRenderer Stroke(Transform root, Material material,float width,int count)
        {
            var obj=new GameObject("Glowing stone fracture",typeof(LineRenderer));
            obj.transform.SetParent(root,false);
            var line=obj.GetComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.positionCount=count;
            line.widthMultiplier=width;
            line.sharedMaterial=material;
            return line;
        }

        public void Burst() => burstAge=0f;

        private void Update() => Animate(Time.deltaTime);

        private void Animate(float elapsed)
        {
            age+=elapsed;
            float fraction=Mathf.Clamp01(age/.47f);
            floorSeal.localScale=new Vector3(Mathf.Lerp(.40f,1f,fraction),1f,Mathf.Lerp(.40f,1f,fraction));
            if(burstAge>=0f) burstAge+=elapsed;
            pulse.intensity=burstAge<0 ? Mathf.Lerp(1.2f,3.4f,fraction)*(1f+.14f*Mathf.Sin(age*12f))
                : Mathf.Lerp(7f,0f,Mathf.Clamp01(burstAge/1.75f));
            if(burstAge<0f) return;
            for(int i=0;i<fragments.Length;i++)
            {
                Vector3 velocity=velocities[i];
                float t=burstAge;
                float y=.08f+velocity.y*t-4.9f*t*t;
                var shard=fragments[i];
                shard.gameObject.SetActive(y>0f);
                shard.localPosition=new Vector3(velocity.x*(t+.12f),y,velocity.z*(t+.12f));
                shard.localRotation=Quaternion.Euler(i*29f+t*225f,i*47f+t*140f,i*73f-t*185f);
            }
        }
    }
}
