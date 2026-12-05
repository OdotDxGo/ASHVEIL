using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ForgottenKhan
{
    // The FBX clips are authored on different stage positions and headings.
    // Normalize them to the gameplay root without modifying the imported asset.
    public sealed class MatrixMotionRig
    {
        private sealed class Profile
        {
            public Vector3[] offsets;
            public Quaternion rotation;
        }

        private readonly Transform art;
        private readonly GameObject model;
        private readonly Dictionary<AnimationClip, Profile> profiles = new();
        private readonly Transform pelvis, leftFoot, rightFoot;
        private readonly SkinnedMeshRenderer shoes;
        private readonly Vector3 frontAxis;
        private readonly float scale;
        public float RunStride { get; private set; } = 2f;
        public float Scale => scale;

        public MatrixMotionRig(Transform pivot, GameObject visual, AnimationClip idle, AnimationClip run,
            AnimationClip skill, AnimationClip[] attacks)
        {
            art=pivot; model=visual;
            var bones=model.GetComponentsInChildren<Transform>(true);
            pelvis=bones.FirstOrDefault(t=>t.name=="DEF-spine");
            leftFoot=bones.FirstOrDefault(t=>t.name=="DEF-foot.L");
            rightFoot=bones.FirstOrDefault(t=>t.name=="DEF-foot.R");
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            shoes=skins.FirstOrDefault(s=>s.name.ToLowerInvariant().Contains("shoe"));
            var screen=skins.FirstOrDefault(s=>s.name.ToLowerInvariant().Contains("ekran"));
            var back=skins.FirstOrDefault(s=>s.name.ToLowerInvariant().Contains("back"));
            art.localPosition=Vector3.zero; art.localRotation=Quaternion.identity; art.localScale=Vector3.one;
            if(idle)idle.SampleAnimation(model,0);
            var mesh=new Mesh();
            try
            {
                Bounds total=default; bool first=true;
                foreach(var skin in skins)
                {
                    Bounds b=BakedBounds(skin,mesh);
                    if(first){total=b;first=false;}else total.Encapsulate(b);
                }
                scale=3.15f/Mathf.Max(.1f,total.size.y);
                Vector3 facing=screen && back ? BakedBounds(screen,mesh).center-BakedBounds(back,mesh).center : Vector3.forward;
                facing=art.TransformDirection(Vector3.ProjectOnPlane(facing,Vector3.up).normalized);
                frontAxis=pelvis?pelvis.InverseTransformDirection(facing):Vector3.forward;
                foreach(var clip in new[]{idle,run,skill}.Concat(attacks).Where(c=>c).Distinct())
                    Calibrate(clip,run,mesh,clip==skill?.50f:clip==run?.35f:clip==idle?0f:.40f);
            }
            finally { if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh); }
            art.localScale=Vector3.one*scale;
            if(idle)Sample(idle,0);
        }

        // BakeMesh excludes renderer transform scale. This particular FBX's
        // skin nodes have a 100x import scale, already represented by the bake.
        private Bounds BakedBounds(SkinnedMeshRenderer skin, Mesh mesh)
        {
            skin.BakeMesh(mesh,false);
            var vertices=mesh.vertices;
            if(vertices.Length==0)return new Bounds(art.InverseTransformPoint(skin.transform.position),Vector3.zero);
            Vector3 Local(Vector3 v)=>art.InverseTransformPoint(skin.transform.position+skin.transform.rotation*v);
            var b=new Bounds(Local(vertices[0]),Vector3.zero);
            for(int i=1;i<vertices.Length;i++)b.Encapsulate(Local(vertices[i]));
            return b;
        }

        private void Calibrate(AnimationClip clip, AnimationClip run, Mesh mesh, float facingPhase)
        {
            clip.SampleAnimation(model,clip.length*facingPhase);
            Vector3 facing=pelvis?art.InverseTransformDirection(pelvis.TransformDirection(frontAxis)):Vector3.forward;
            facing.y=0;
            Quaternion rotation=facing.sqrMagnitude>.0001f?Quaternion.Euler(0,-Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg,0):Quaternion.identity;
            int count=Mathf.Max(2,Mathf.CeilToInt(clip.length*48)+1);
            var offsets=new Vector3[count];
            clip.SampleAnimation(model,0);
            Vector3 origin=pelvis?art.InverseTransformPoint(pelvis.position):Vector3.zero;
            float leftMin=float.PositiveInfinity,leftMax=float.NegativeInfinity,rightMin=float.PositiveInfinity,rightMax=float.NegativeInfinity;
            for(int i=0;i<count;i++)
            {
                clip.SampleAnimation(model,clip.length*i/(count-1));
                Vector3 root=pelvis?art.InverseTransformPoint(pelvis.position):origin;
                Vector3 shift=Vector3.ProjectOnPlane(root-origin,Vector3.up)*scale;
                Vector3 anchor=-Vector3.ProjectOnPlane(root,Vector3.up)*scale+Vector3.ClampMagnitude(shift,clip==run?.12f:.28f);
                float floor=shoes?BakedBounds(shoes,mesh).min.y:0f;
                anchor.y=-floor*scale;
                offsets[i]=rotation*anchor;
                if(clip==run && leftFoot && rightFoot)
                {
                    float l=(rotation*(art.InverseTransformPoint(leftFoot.position)-root)).z*scale;
                    float r=(rotation*(art.InverseTransformPoint(rightFoot.position)-root)).z*scale;
                    leftMin=Mathf.Min(leftMin,l);leftMax=Mathf.Max(leftMax,l);
                    rightMin=Mathf.Min(rightMin,r);rightMax=Mathf.Max(rightMax,r);
                }
            }
            if(clip==run && leftFoot && rightFoot)RunStride=Mathf.Clamp(leftMax-leftMin+rightMax-rightMin,1.2f,3.6f);
            profiles[clip]=new Profile{offsets=offsets,rotation=rotation};
            Debug.Log($"MATRIX MOTION CALIBRATED {clip.name} · yaw {rotation.eulerAngles.y:F1} · {count} samples · stride {RunStride:F2}m");
        }

        public void Sample(AnimationClip clip,float time)
        {
            if(!clip || !model)return;
            clip.SampleAnimation(model,time);
            if(!profiles.TryGetValue(clip,out var p))return;
            float index=Mathf.Clamp01(time/Mathf.Max(.001f,clip.length))*(p.offsets.Length-1);
            int a=Mathf.FloorToInt(index), b=Mathf.Min(a+1,p.offsets.Length-1);
            art.localRotation=p.rotation;
            Vector3 offset=Vector3.Lerp(p.offsets[a],p.offsets[b],index-a);
            // The imported SMD skin's runtime bounds have an additional
            // clip-dependent sole offset. Measured in the actual player at 3.15m.
            offset.y+=SoleCorrection(clip,Mathf.Clamp01(time/Mathf.Max(.001f,clip.length)));
            art.localPosition=offset;
        }

        private static readonly float[] RunSole={.190f,.160f,.159f,.165f,.190f,.190f,.190f,.190f,.190f};
        private static readonly float[] Attack2Sole={.145f,.145f,.018f,.183f,.015f,.148f,.146f,.147f,.116f,.174f,.173f,.174f,.174f,.146f,.145f,.145f,.145f};
        private static float SoleCorrection(AnimationClip clip,float phase)
        {
            string name=clip.name;
            float[] curve=name.EndsWith("@Run")?RunSole:name.EndsWith("@Attack 2")?Attack2Sole:null;
            if(curve!=null)
            {
                float k=phase*(curve.Length-1);int a=Mathf.FloorToInt(k);
                return Mathf.Lerp(curve[a],curve[Mathf.Min(a+1,curve.Length-1)],k-a);
            }
            if(name.EndsWith("@idle"))return .208f;
            if(name.EndsWith("@Attack 1"))return .154f;
            if(name.EndsWith("@Attack 3"))return .146f;
            if(name.EndsWith("@Attack 4"))return .111f;
            if(name.EndsWith("@Attack 5"))return .150f;
            if(name.EndsWith("@Attack 6"))return .086f;
            if(name.EndsWith("@Skill"))return .156f;
            return 0f;
        }
    }
}
