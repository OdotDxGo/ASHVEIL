using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class SecretRuneCache : MonoBehaviour
    {
        private AssassinSurvival player;
        private Transform relic;
        private bool collected;
        private Material glow;

        public static void Create(AssassinSurvival player)
        {
            var floor = GameObject.Find("Grip court flagstones");
            if (!floor || !player) return;
            var cache = new GameObject("Hidden shrine · steppe rune");
            cache.transform.position = new Vector3(-3.30f, .05f, 30.05f);
            var shrine = cache.AddComponent<SecretRuneCache>();
            shrine.player = player;
            var stone = floor.GetComponent<Renderer>().sharedMaterial;
            shrine.Part("Back wall",new Vector3(-.55f,.85f,0),new Vector3(.18f,1.7f,1.25f),stone);
            shrine.Part("Side wall",new Vector3(0,.65f,.65f),new Vector3(1.1f,1.3f,.18f),stone);
            shrine.Part("Side wall",new Vector3(0,.65f,-.65f),new Vector3(1.1f,1.3f,.18f),stone);
            shrine.Part("Altar",new Vector3(-.17f,.25f,0),new Vector3(.65f,.5f,.62f),stone);
            shrine.glow = new Material(stone);
            shrine.glow.SetColor("_BaseColor",new Color(.86f,.64f,.22f));
            if(shrine.glow.HasProperty("_EmissionColor"))
            {
                shrine.glow.EnableKeyword("_EMISSION");
                shrine.glow.SetColor("_EmissionColor",new Color(1f,.55f,.12f)*1.5f);
            }
            shrine.relic=shrine.Part("Lost rune",new Vector3(-.17f,.8f,0),new Vector3(.19f,.19f,.19f),shrine.glow);
            shrine.relic.GetComponent<Collider>().enabled=false;
            shrine.relic.localRotation=Quaternion.Euler(35,45,45);
        }

        private Transform Part(string label,Vector3 at,Vector3 size,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=label;part.transform.SetParent(transform,false);
            part.transform.localPosition=at;part.transform.localScale=size;
            part.GetComponent<Renderer>().sharedMaterial=material;
            return part.transform;
        }

        public bool Near()
        {
            if (collected || !player || player.ResolvingDeath || Cursor.lockState!=CursorLockMode.Locked) return false;
            var aim=player.GetComponent<AssassinCombat>().Aim;
            Vector3 delta=relic.position-aim.position;
            return delta.sqrMagnitude<2.25f && Vector3.Dot(aim.forward,delta.normalized)>.4f;
        }
        private void Update()
        {
            if (collected) return;
            relic.Rotate(0,55f*Time.deltaTime,0,Space.World);
            if (Near() && Keyboard.current?.tKey.wasPressedThisFrame==true)
            {
                collected=true;
                player.MarkInteraction();
                relic.gameObject.SetActive(false);
                player.GetComponent<Stamina>().IncreaseCapacity(10);
                GameJamPolish.For(player)?.PickupSound();
                GameJamPolish.For(player)?.Discover("Тайное святилище · руна ветра +10 выносливости",false);
            }
        }
        private void OnGUI()
        {
            if (Near()) GUI.Box(new Rect(Screen.width*.5f-130,Screen.height*.5f+30,260,27),"T · Забрать древнюю руну");
        }
        private void OnDestroy() { if(glow) Destroy(glow); }
    }
}
