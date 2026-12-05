using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ForgottenKhan
{
    public sealed class MatrixTimeRenderer : FullScreenPassRendererFeature
    {
        public override void Create()
        {
            injectionPoint=InjectionPoint.BeforeRenderingPostProcessing;
            fetchColorBuffer=true;
            requirements=ScriptableRenderPassInput.Depth;
            var shader=Resources.Load<Shader>("MatrixKeeper/TimeDesaturate");
            if(shader && !passMaterial)passMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            base.Create();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if(MatrixTimeField.Active)base.AddRenderPasses(renderer,ref renderingData);
        }
    }
}
