using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ForgottenKhan
{
    public sealed class GameSettings : MonoBehaviour
    {
        public static float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("FK.volume",1f));
        public static float MouseSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat("FK.sensitivity",1f),.25f,2f);
        public static float Brightness => Mathf.Clamp(PlayerPrefs.GetFloat("FK.brightness",1f),.5f,1.5f);
        private VolumeProfile profile;
        private ColorAdjustments exposure;

        public void Configure(Camera camera)
        {
            if(camera)
            {
                var data=camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing=true;
                data.volumeLayerMask=~0;
            }
            var volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=100;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            exposure=profile.Add<ColorAdjustments>(false);
            volume.sharedProfile=profile;
            Apply();
        }

        public void Adjust(int row,int direction)
        {
            if(row==0)PlayerPrefs.SetFloat("FK.volume",Mathf.Clamp01(MasterVolume+direction*.1f));
            else if(row==1)PlayerPrefs.SetFloat("FK.sensitivity",Mathf.Clamp(MouseSensitivity+direction*.1f,.25f,2f));
            else if(row==2)PlayerPrefs.SetFloat("FK.brightness",Mathf.Clamp(Brightness+direction*.1f,.5f,1.5f));
            Apply();
            PlayerPrefs.Save();
        }

        public void ResetDefaults()
        {
            PlayerPrefs.SetFloat("FK.volume",1f);
            PlayerPrefs.SetFloat("FK.sensitivity",1f);
            PlayerPrefs.SetFloat("FK.brightness",1f);
            Apply();PlayerPrefs.Save();
        }

        private void Apply()
        {
            AudioListener.volume=MasterVolume;
            if(exposure!=null)exposure.postExposure.Override((Brightness-1f)*3f);
        }

        private void OnDestroy(){if(profile)Destroy(profile);}
    }
}
