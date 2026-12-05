using UnityEngine;

namespace ForgottenKhan
{
    public sealed class FoundryFireballVisual : MonoBehaviour
    {
        private Transform[] flames;
        private Transform[] embers;
        private Vector3 direction;
        private MaterialPropertyBlock properties;
        private Light glow;
        private float born;
        private float radius;
        private bool flying, burst;

        public void Configure(Material material, Vector3 flightDirection, float size, bool projectile, bool impact)
        {
            direction=flightDirection.normalized;
            radius=size;
            flying=projectile;
            burst=impact;
            born=Time.time;
            properties=new MaterialPropertyBlock();
            flames=new Transform[6];
            for(int i=0;i<flames.Length;i++) flames[i]=CreateCard("Soul fire tongue",material,i*1.7f);
            embers=new Transform[9];
            for(int i=0;i<embers.Length;i++) embers[i]=CreateCard("Flying ember",material,i*.81f+2f);
            glow=gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.color=material.GetFloat("_Blue")>.5f?new Color(.16f,.58f,1f):new Color(.12f,1f,.42f);
            glow.range=6.2f;
            glow.intensity=4.5f;
            Update();
        }

        public void Redirect(Vector3 heading) => direction=heading.normalized;

        private Transform CreateCard(string label,Material material,float phase)
        {
            var card=GameObject.CreatePrimitive(PrimitiveType.Quad);
            card.name=label;
            card.transform.SetParent(transform,false);
            card.layer=2;
            var collider=card.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            var renderer=card.GetComponent<Renderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            properties.SetFloat("_Phase",phase);
            renderer.SetPropertyBlock(properties);
            return card.transform;
        }

        private void Update()
        {
            Camera view=Camera.main;
            if (view==null) return;
            float age=Time.time-born;
            float charge=burst ? Mathf.Lerp(.42f,1.7f,Mathf.Clamp01(age/.38f))
                : flying ? 1f : Mathf.Lerp(.32f,1f,Mathf.Clamp01(age/.82f));
            float fade=burst ? 1f-Mathf.Clamp01(age/.42f) : 1f;
            Vector3 towards=(view.transform.position-transform.position).normalized;
            // Trail tongues point back against the shot's direction while remaining camera-readable.
            Vector3 up=flying ? Vector3.ProjectOnPlane(-direction,towards).normalized : Vector3.up;
            if(up.sqrMagnitude<.01f) up=view.transform.up;
            Quaternion facing=Quaternion.LookRotation(-towards,up);
            Vector3 side=facing*Vector3.right;
            for(int i=0;i<flames.Length;i++)
            {
                float phase=i*2.4f+age*8f;
                float movement=Mathf.Sin(phase);
                float tail=flying ? (i/5f)*1.18f : 0f;
                flames[i].position=transform.position-direction*tail+side*movement*radius*.29f+up*Mathf.Cos(phase)*radius*.09f;
                flames[i].rotation=facing*Quaternion.Euler(0,0,movement*(flying?15:35));
                float factor=radius*charge*(i==0?1.32f:1.04f-i*.071f)*fade;
                flames[i].localScale=new Vector3(factor,factor*(flying?1.9f:1.45f),1);
            }
            for(int i=0;i<embers.Length;i++)
            {
                float cycle=Mathf.Repeat(age*2.6f+i*.137f,1f);
                float spread=(.12f+cycle*.57f)*charge;
                float angle=i*2.4f+cycle*3.7f;
                embers[i].position=transform.position-direction*(flying?cycle*1.62f:0)
                    +side*Mathf.Cos(angle)*spread+up*(Mathf.Sin(angle)*spread+cycle*.26f);
                embers[i].rotation=facing;
                float size=(.09f+.07f*(1-cycle))*fade*charge;
                embers[i].localScale=new Vector3(size,size*1.6f,1);
            }
            glow.intensity=(3.8f+.7f*Mathf.Sin(age*32f))*charge*fade;
        }
    }
}
