using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ForgottenKhan
{
    [RequireComponent(typeof(AssassinCombat))]
    public sealed class GuardianFirstPerson : MonoBehaviour
    {
        [SerializeField] private GameObject viewPrefab;
        private const int WeaponLayer = 29;
        private Animator animator;
        private Camera overlay;
        private Camera mainCamera;
        private float returnAt;
        private bool raiseToHold;
        private bool readingSeal;
        private AssassinCombat combat;
        private GameObject handCard,wardCard;
        private Material handMaterial;
        private GameObject weaponCard;
        private Material weaponMaterial;
        private Texture2D[] weaponFrames;
        private Texture2D[] maceStrikeFrames;
        private float strikeStarted, strikeContact, strikeEnds, strikeStrength;
        private Material[] runeMaterials;
        private Transform[] runeLayers;
        private static readonly float[] RuneSpeeds={-7f,9f,-12f,15f};
        private Texture2D[] shieldFrames,shieldHoldFrames;
        private static readonly int[] ShieldRaiseFrameOrder={
            0,0,0,1,1,1,2,2,3,3,4,5,6,7,8,9,10,11,12,13,14,14,15,16,17,18
        };
        private const float ShieldRaiseSeconds=1.7f;
        private const float ShieldHoldFrameRate=6f;
        private float shieldStarted,wardAmount;

        public void SetSealView(bool reading) => readingSeal = reading;

        public void Configure(GameObject prefab) => viewPrefab = prefab;

        private void Start()
        {
            combat = GetComponent<AssassinCombat>();
            mainCamera = combat.Aim.GetComponent<Camera>();
            mainCamera.cullingMask &= ~(1 << WeaponLayer);
            var cameraObject = new GameObject("Guardian view camera", typeof(Camera));
            cameraObject.transform.SetParent(mainCamera.transform, false);
            overlay = cameraObject.GetComponent<Camera>();
            overlay.cullingMask = 1 << WeaponLayer;
            overlay.orthographic = true;
            overlay.orthographicSize = 3.375f;
            overlay.nearClipPlane = .01f;
            overlay.farClipPlane = 8f;
            var data = overlay.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            mainCamera.GetUniversalAdditionalCameraData().cameraStack.Add(overlay);
            var graphic = Instantiate(viewPrefab, cameraObject.transform, false);
            graphic.transform.localPosition = Vector3.forward * 4f;
            foreach (var item in graphic.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer = WeaponLayer;
            graphic.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            animator = graphic.GetComponent<Animator>();
            graphic.transform.Find("Left").gameObject.SetActive(false);
            graphic.transform.Find("Right").gameObject.SetActive(false);
            var shader=Resources.Load<Shader>("VioletShield/VioletWard");
            if(shader){
                graphic.transform.Find("Shield").gameObject.SetActive(false);
                weaponFrames = new Texture2D[8];
                for (int i = 0; i < weaponFrames.Length; i++)
                    weaponFrames[i] = Resources.Load<Texture2D>($"VioletWeapon/Weapon{i:00}");
                maceStrikeFrames = new Texture2D[15];
                for (int i = 0; i < maceStrikeFrames.Length; i++)
                    maceStrikeFrames[i] = Resources.Load<Texture2D>($"VioletMaceStrike/Strike{i+13:00}");
                weaponCard = CreateCard("Illustrated violet weapon", shader, out weaponMaterial);
                weaponMaterial.renderQueue = 3235;
                weaponCard.SetActive(true);
                handCard=CreateCard("Violet shield activation",shader,out handMaterial);
                wardCard=new GameObject("Violet rotating rune shield");
                wardCard.transform.SetParent(overlay.transform,false);
                string[] layerNames={"01-Outer-CW","02-Middle-CCW","03-Geometry-CW","04-Core-CCW"};
                runeMaterials=new Material[layerNames.Length];
                runeLayers=new Transform[layerNames.Length];
                for(int i=0;i<layerNames.Length;i++){
                    var layer=CreateCard(layerNames[i],shader,out runeMaterials[i]);
                    runeLayers[i]=layer.transform;
                    layer.transform.SetParent(wardCard.transform,false);
                    runeMaterials[i].renderQueue=3210+i;
                    runeMaterials[i].mainTexture=Resources.Load<Texture2D>("VioletShield/"+layerNames[i]);
                    layer.SetActive(true);
                }
                wardCard.SetActive(false);
                handMaterial.renderQueue=3240;
                shieldFrames=new Texture2D[19];
                for(int i=0;i<shieldFrames.Length;i++)
                    shieldFrames[i]=Resources.Load<Texture2D>($"VioletShield/Frame{i:00}");
                shieldHoldFrames=new Texture2D[9];
                for(int i=0;i<shieldHoldFrames.Length;i++)
                    shieldHoldFrames[i]=Resources.Load<Texture2D>($"VioletShield/Flame{i:00}");
            }
        }

        private bool unscaledWeaponAction;
        public void Animate(string state, float duration, float windup = 0.19f, bool realtime = false)
        {
            if (animator == null) return;
            unscaledWeaponAction=realtime;
            float now=realtime?Time.unscaledTime:Time.time;
            animator.updateMode=realtime?AnimatorUpdateMode.UnscaledTime:AnimatorUpdateMode.Normal;
            animator.Play(state, 0, 0);
            strikeStrength = state switch
            {
                "LightStrike" => 0.78f,
                "DashStrike" => 0.94f,
                "HeavyStrike" => 1.18f,
                _ => 0f
            };
            strikeStarted = now;
            strikeContact = strikeStarted + windup;
            strikeEnds = strikeStarted + duration;
            if(state=="ShieldRaise")shieldStarted=Time.time;
            returnAt = now + duration;
            raiseToHold = state == "ShieldRaise";
        }

        public void ResetPose() => Animate("Idle", 0f);

        private void LateUpdate()
        {
            var survival = GetComponent<AssassinSurvival>();
            if (overlay != null)
                overlay.enabled = !readingSeal && survival?.ResolvingDeath != true && GameJamPolish.For(this)?.Opening != true;
            UpdateWeapon();
            UpdateVioletShield();
            float gray=MatrixTimeField.Active?1f:0f;
            if(weaponMaterial)weaponMaterial.SetFloat("_Grayscale",gray);
            if(handMaterial)handMaterial.SetFloat("_Grayscale",gray);
            if(runeMaterials!=null)foreach(var material in runeMaterials)if(material)material.SetFloat("_Grayscale",gray);
            if (animator == null || returnAt <= 0f || (unscaledWeaponAction?Time.unscaledTime:Time.time) < returnAt)
                return;

            animator.Play(raiseToHold ? "ShieldHold" : "Idle", 0, 0);
            returnAt = 0f;
        }

        private void UpdateWeapon()
        {
            if (!weaponCard) return;

            float time = unscaledWeaponAction?Time.unscaledTime:Time.time;
            float sweep = 0f;
            if (strikeStrength > 0f && time < strikeEnds)
            {
                const float swingSeconds = .09f;
                float release = Mathf.Max(strikeStarted, strikeContact - swingSeconds);
                if (time < release)
                    sweep = -.32f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(strikeStarted, release, time));
                else if (time < strikeContact)
                    sweep = Mathf.SmoothStep(-.32f, 1f, Mathf.InverseLerp(release, strikeContact, time));
                else
                    sweep = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(strikeContact, strikeEnds, time));
                sweep *= strikeStrength;
            }

            int frame = (int)(time * 9f) % weaponFrames.Length;
            weaponMaterial.mainTexture = weaponFrames[frame];

            // The illustrated strike already contains the swing and magic trail.
            // Keep its canvas registered to the idle artwork and time impact to combat.
            float recoveryDrop = 0f;
            if (strikeStrength > 0f && time < strikeEnds && maceStrikeFrames != null)
            {
                float drawnEnd = Mathf.Lerp(strikeContact, strikeEnds, .72f);
                if (time < drawnEnd)
                {
                    int strikeFrame = time < strikeContact
                        ? Mathf.Clamp((int)(Mathf.InverseLerp(strikeStarted, strikeContact, time) * 8f), 0, 7)
                        : 8 + Mathf.Clamp((int)(Mathf.InverseLerp(strikeContact, drawnEnd, time) * 7f), 0, 6);
                    if (maceStrikeFrames[strikeFrame])
                    {
                        weaponMaterial.mainTexture = maceStrikeFrames[strikeFrame];
                        sweep = 0f;
                    }
                }
                else
                {
                    recoveryDrop = .65f * (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(drawnEnd,strikeEnds,time)));
                    sweep = 0f;
                }
            }

            float height = overlay.orthographicSize * 2f;
            float width = height * mainCamera.aspect;
            float cardHeight = height * .82f;
            float cardWidth = cardHeight * 16f / 9f;
            var rotation = Quaternion.Euler(0f, 0f, 27f * sweep);
            var grip = new Vector3(width * .5f + height * (.025f - sweep * .13f),
                -height * (.61f + sweep * .075f + recoveryDrop + (combat.ShieldHeld ? .09f : 0f)), 2.9f);
            weaponCard.transform.localScale = new Vector3(cardWidth, cardHeight, 1f);
            weaponCard.transform.localRotation = rotation;
            weaponCard.transform.localPosition = grip + rotation * new Vector3(-cardWidth * .5f, cardHeight * .5f, 0f);
        }

        private GameObject CreateCard(string name,Shader shader,out Material material){
            var card=GameObject.CreatePrimitive(PrimitiveType.Quad);
            card.name=name;
            card.layer=WeaponLayer;
            card.transform.SetParent(overlay.transform,false);
            var collider=card.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            material=new Material(shader);
            material.SetFloat("_UseTexture",1);
            card.GetComponent<Renderer>().sharedMaterial=material;
            card.SetActive(false);
            return card;
        }

        private void UpdateVioletShield(){
            if(!wardCard)return;
            float elapsed=Time.time-shieldStarted;
            bool held=combat.ShieldHeld;
            bool activation=elapsed<ShieldRaiseSeconds;
            handCard.SetActive(held);
            float height=overlay.orthographicSize*2;
            float width=height*mainCamera.aspect;
            if(held){
                if(activation){
                    int step=Mathf.Clamp((int)(elapsed/ShieldRaiseSeconds*ShieldRaiseFrameOrder.Length),0,ShieldRaiseFrameOrder.Length-1);
                    handMaterial.mainTexture=shieldFrames[ShieldRaiseFrameOrder[step]];
                }else{
                    int index=(int)((elapsed-ShieldRaiseSeconds)*ShieldHoldFrameRate)%shieldHoldFrames.Length;
                    handMaterial.mainTexture=shieldHoldFrames[index];
                }
                handCard.transform.localScale=new Vector3(height*16/9,height,1);
                handCard.transform.localPosition=new Vector3((height*16/9-width)*.5f,0,2.8f);
            }
            float target=held?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.90f,ShieldRaiseSeconds,elapsed)):0;
            wardAmount=Mathf.MoveTowards(wardAmount,target,Time.deltaTime*12);
            wardCard.SetActive(wardAmount>.002f);
            float diameter=height*Mathf.Lerp(.28f,.83f,wardAmount);
            wardCard.transform.localScale=new Vector3(diameter,diameter,1);
            wardCard.transform.localPosition=new Vector3(-width*.14f,-height*.10f,3.1f);
            for(int i=0;i<runeLayers.Length;i++){
                runeLayers[i].localRotation=Quaternion.Euler(0,0,Time.time*RuneSpeeds[i]);
                runeMaterials[i].SetFloat("_Opacity",wardAmount);
            }
        }

        private void OnDestroy()
        {
            if (weaponMaterial) Destroy(weaponMaterial);
            if(handMaterial)Destroy(handMaterial);
            if(runeMaterials!=null)foreach(var material in runeMaterials)Destroy(material);
            if (overlay == null) return;
            if (mainCamera != null)
                mainCamera.GetUniversalAdditionalCameraData().cameraStack.Remove(overlay);
            Destroy(overlay.gameObject);
        }
    }
}
