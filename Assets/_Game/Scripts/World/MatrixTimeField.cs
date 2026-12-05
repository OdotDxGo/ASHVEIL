using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ForgottenKhan
{
    public sealed class MatrixTimeField : MonoBehaviour
    {
        public static bool Active { get; private set; }
        private VolumeProfile profile;
        private Volume volume;
        private UniversalAdditionalCameraData cameraData;
        private bool previousPost;
        private LayerMask previousMask;
        private Transform wave;
        private Material waveMaterial;
        private float started, ends;
        private float cameraReachAt;
        private const float Expansion=2.15f;

        public static MatrixTimeField Create(Vector3 origin,float duration)
        {
            var root=new GameObject("Matrix · stopped time");
            root.transform.position=origin;
            var effect=root.AddComponent<MatrixTimeField>();
            effect.Initialize(duration);
            return effect;
        }

        private void Initialize(float duration)
        {
            Active=true;
            started=Time.unscaledTime;
            ends=started+duration;
            float cameraDistance=Camera.main?Vector3.Distance(Camera.main.transform.position,transform.position):0f;
            cameraReachAt=Mathf.Clamp01(cameraDistance/38f)*Expansion;
            if(Camera.main)
            {
                cameraData=Camera.main.GetUniversalAdditionalCameraData();
                previousPost=cameraData.renderPostProcessing;
                previousMask=cameraData.volumeLayerMask;
                cameraData.volumeLayerMask=~0;
                cameraData.renderPostProcessing=true;
            }
            volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=9999f;volume.weight=0f;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var colors=profile.Add<ColorAdjustments>(true);
            colors.saturation.Override(-100f);
            colors.contrast.Override(12f);
            volume.sharedProfile=profile;
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name="Expanding white time wave";
            sphere.transform.SetParent(transform,false);
            sphere.GetComponent<Collider>().enabled=false;
            var shader=Resources.Load<Shader>("MatrixKeeper/TimeWave");
            if(shader)
            {
                waveMaterial=new Material(shader);
                sphere.GetComponent<Renderer>().sharedMaterial=waveMaterial;
                wave=sphere.transform;
                wave.localScale=Vector3.one*.15f;
            }
            else Destroy(sphere);
        }

        private void Update()
        {
            float age=Time.unscaledTime-started;
            float radius=Mathf.Lerp(.075f,38f,Mathf.Clamp01(age/Expansion));
            Shader.SetGlobalVector("_MatrixTimeSphere",new Vector4(transform.position.x,transform.position.y,transform.position.z,radius));
            volume.weight=0f;
            if(wave)
            {
                wave.localScale=Vector3.one*Mathf.Lerp(.15f,76f,Mathf.Clamp01(age/Expansion));
                waveMaterial.SetFloat("_Opacity",.72f*(1f-Mathf.Clamp01((age-Expansion)/.45f)));
                if(age>Expansion+.45f){Destroy(wave.gameObject);wave=null;}
            }
            if(Time.unscaledTime>=ends)Destroy(gameObject);
        }

        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float age=Time.unscaledTime-started;
            float sinceReach=age-cameraReachAt;
            if(sinceReach>=0f && sinceReach<.50f)
                AshHudStyle.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(1,1,1,.48f*(1-Mathf.Clamp01(sinceReach/.50f))));
        }

        private void OnDestroy()
        {
            Active=false;
            Shader.SetGlobalVector("_MatrixTimeSphere",Vector4.zero);
            if(cameraData){cameraData.renderPostProcessing=previousPost;cameraData.volumeLayerMask=previousMask;}
            if(profile)Destroy(profile);
            if(waveMaterial)Destroy(waveMaterial);
        }
    }
}
