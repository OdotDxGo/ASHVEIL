using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string EncounterArt = AshArt + "/Foundry";

        private static void BuildFoundryArena(AssassinCombat player, Material paving, Material stone, Material bronze, Material iron)
        {
            const float ground = -2.6f;
            var arena = Zone("07 - Ossuary of the Lantern Keeper");
            var encounter = arena.gameObject.AddComponent<FoundryEncounter>();
            var fire = FoundryGlow("Foundry flame", new Color(1f,.25f,.045f), 3.3f);
            var fireball = GetMaterial("Keeper emerald flame",new Color(.1f,1f,.4f));
            fireball.shader=Shader.Find("ForgottenKhan/FoundryFire");
            EditorUtility.SetDirty(fireball);
            var soul = FoundryGlow("Foundry soul seal", new Color(.09f,.91f,.63f), 2.05f);
            var wax = GetMaterial("Ossuary beeswax",new Color(.66f,.53f,.31f));
            var black = GetMaterial("Ossuary recess",new Color(.042f,.027f,.023f));
            var bone = GetMaterial("Ossuary patina",new Color(.48f,.40f,.27f));
            Floor(arena,"Wet flagstone combat floor",-13,13,64.6f,104,ground,paving);
            Block(arena,"Deep masonry ceiling",0,12.6f,84.4f,27,1.2f,40.5f,stone);
            foreach(int side in new[]{-1,1})
                Block(arena,"Sanctuary back wall",side*8.3f,4.5f,103.85f,10.4f,16,.85f,stone);
            Block(arena,"Sanctuary lintel",0,8.3f,103.85f,6.2f,8.4f,.85f,stone);
            // Close the near end of the chamber around the existing vestibule passage.
            foreach (int side in new[]{-1,1})
            {
                Block(arena,"Solid entrance retaining wall",side*7.95f,4.9f,64.85f,10.3f,15f,1.1f,stone);
                for(int course=0;course<12;course++)
                for(int bay=0;bay<7;bay++)
                {
                    float x=side*(3.3f+bay*1.48f);
                    float y=-2.1f+course*1.12f;
                    Block(arena,"Entrance dressed basalt masonry",x,y,65.44f,1.44f,1.075f,.22f,stone);
                }
            }
            Block(arena,"Stone over entry vault",0,7.65f,64.85f,6.0f,9.2f,1.1f,stone);
            foreach (int side in new[] {-1,1})
            {
                Block(arena,"Structural crypt wall",side*13.25f,4.9f,84.2f,.8f,15,39.7f,stone);
                Floor(arena,"Upper ossuary gallery",side<0?-13f:10.1f,side<0?-10.1f:13f,83,103.5f,1.5f,paving);
                Steps(arena,"Stairs to the ossuary balcony",side*11.5f,71,83,2.6f,ground,1.5f,24,paving);
                for (int i=0;i<20;i++)
                {
                    float z=83.25f+i;
                    Block(arena,"Gallery rail post",side*10.08f,2.05f,z,.095f,1.14f,.095f,iron);
                }
                Block(arena,"Gallery handrail",side*10.08f,2.61f,93.25f,.155f,.145f,20.7f,bronze);
                for (int bay=0;bay<6;bay++)
                {
                    float z=69f+bay*6f;
                    for (int drum=0;drum<17;drum++)
                    {
                        float radius = drum<2 || drum>14 ? .71f : .53f;
                        ArenaCylinder(arena,"Dressed vault pier",new Vector3(side*9.5f,ground+.30f+drum*.59f,z),radius,.58f,stone);
                    }
                    for (int ring=0;ring<5;ring++)
                        ArenaCylinder(arena,"Carved pillar band",new Vector3(side*9.5f,ground+.35f+ring*2.14f,z),.67f,.14f,ring==4?bronze:stone);

                    for (int level=0;level<2;level++)
                    {
                        float y=ground+level*4.1f;
                        Block(arena,"Recessed cell",side*12.78f,y+1.50f,z+2.9f,.11f,3,3.25f,black);
                        for (int i=0;i<8;i++)
                            Block(arena,"Cell iron bar",side*12.64f,y+1.53f,z+1.37f+i*.44f,.073f,3.1f,.072f,iron);
                        for (int i=0;i<12;i++)
                        {
                            float angle=(i+.5f)*Mathf.PI/12;
                            var arch=Block(arena,"Cell arch voussoir",side*12.57f,y+2.87f+Mathf.Sin(angle)*.89f,
                                z+2.9f+Mathf.Cos(angle)*1.76f,.34f,.45f,.46f,stone);
                            arch.transform.Rotate(angle*Mathf.Rad2Deg-90f,0,0);
                        }
                        for (int tomb=0;tomb<3;tomb++)
                        {
                            float tz=z+4.9f;
                            float ty=y+.65f+tomb*.83f;
                            Block(arena,"Ossuary stone tablet",side*12.55f,ty,tz,.36f,.65f,.95f,stone);
                            Block(arena,"Tomb relief brow",side*12.31f,ty+.21f,tz,.18f,.095f,.87f,bone);
                            Block(arena,"Tomb relief lettering",side*12.34f,ty-.05f,tz,.07f,.062f,.63f,bronze);
                        }
                    }

                    CandleCluster(arena,new Vector3(side*9.02f,ground,z+.88f),stone,wax,fire,bay+side);
                    if (z>=83) CandleCluster(arena,new Vector3(side*10.8f,1.5f,z+1.35f),stone,wax,fire,bay+side+2);
                    PointLight(arena,"Amber lantern wash",new Vector3(side*9.4f,ground+3,z+1),new Color(1,.54f,.24f),8.4f,12);
                }
            }

            for (int bay=0;bay<7;bay++)
            {
                float z=67+bay*5.8f;
                for (int section=0;section<23;section++)
                {
                    float a=(section+.5f)*Mathf.PI/23;
                    var rib=Block(arena,"Segmented barrel-vault rib",9.55f*Mathf.Cos(a),6.1f+6f*Mathf.Sin(a),z,
                        1.52f,.47f,.62f,stone);
                    rib.transform.rotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
                }
            }

            const float cageZ=82.4f;
            for (int i=0;i<28;i++)
            {
                float a=i*Mathf.PI*2/28;
                float x=2.35f*Mathf.Cos(a);
                float z=cageZ+2.35f*Mathf.Sin(a);
                Block(arena,"Central soul lift · vertical iron shaft",x,4.9f,z,.11f,15.08f,.11f,iron);
                for (int ring=0;ring<5;ring++)
                {
                    var rim=Block(arena,"Central soul lift · bronze hoop",x,ground+.2f+ring*3.4f,z,.58f,.135f,.17f,bronze);
                    rim.transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg-90,0);
                }
            }
            for(int ring=0;ring<2;ring++)
            for(int i=0;i<14;i++)
            for(int j=0;j<7;j++)
            {
                float a=(i + (j+.5f)/7)*Mathf.PI*2/14;
                float local=(j+.5f)/7;
                float y=ground+2.1f+ring*4.9f+Mathf.Sin(local*Mathf.PI)*1.05f;
                var tracery=Block(arena,"Gothic cage tracery",2.39f*Mathf.Cos(a),y,cageZ+2.39f*Mathf.Sin(a),.25f,.074f,.079f,bronze);
                tracery.transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg-90,42f*Mathf.Cos(local*Mathf.PI));
                DestroyImmediateSafe(tracery.GetComponent<Collider>());
            }
            for(int side=-1;side<=1;side+=2)
            for(int link=0;link<16;link++)
            {
                float y=3f+link*.53f;
                var chain=Block(arena,"Lift hoist chain",side*.92f,y,cageZ+.23f,.16f,.39f,.14f,iron);
                chain.transform.Rotate(0,link%2*65,0);
                DestroyImmediateSafe(chain.GetComponent<Collider>());
            }
            for(int i=0;i<3;i++)
            {
                float z=74.8f+i*9.5f;
                PointLight(arena,"Amber reflected vaultlight",new Vector3(-3.4f,5.8f,z),new Color(1,.66f,.37f),10f,17f);
                PointLight(arena,"Amber reflected vaultlight",new Vector3(4.6f,5.5f,z+2),new Color(1,.60f,.32f),8f,15f);
            }
            PointLight(arena,"Warm entrance bounce",new Vector3(1.2f,2.2f,70f),new Color(1,.73f,.48f),7f,19f);

            // A solid stone core below the cage keeps the ring useful as cover.
            Block(arena,"Lift plinth cover",0,ground+.63f,cageZ,3.22f,1.26f,3.22f,stone);
            PointLight(arena,"Emerald cage interior",new Vector3(0,.55f,cageZ),new Color(.12f,1f,.63f),7f,14f);
            PointLight(arena,"Emerald shaft canopy",new Vector3(0,8.7f,cageZ),new Color(.12f,.83f,.58f),7f,17f);
            for (int i=0;i<4;i++)
            {
                int side=i<2?-1:1;
                float z=i%2==0?77.3f:92.3f;
                Block(arena,"Stone reliquary cover",side*7.1f,ground+.59f,z,2.2f,1.18f,1.18f,stone);
                Block(arena,"Reliquary engraved top",side*7.1f,ground+1.18f,z,2.34f,.14f,1.28f,bronze);
            }
            Arch(arena,0,102.85f,ground,6.2f,7.8f,stone,bronze);
            var exitGate=Zone("Sealed Keeper exit");
            for(int i=0;i<11;i++)
                Block(exitGate,"Rear soul gate grille",-2.7f+i*.54f,.14f,103.1f,.083f,5.3f,.091f,iron);
            var barrier=Block(exitGate,"Keeper exit barrier",0,.14f,103.1f,6.2f,5.3f,.10f,iron);
            DestroyImmediateSafe(barrier.GetComponent<Renderer>());
            PointLight(arena,"Keeper backlight",new Vector3(0,1.2f,100.7f),new Color(.14f,.94f,.65f),9.3f,20);
            PointLight(arena,"Arena ceiling bounce",new Vector3(0,8f,94),new Color(.8f,.64f,.43f),5.2f,24f);

            var rest=AshBeacon(arena,new Vector3(-1.75f,ground,67.25f),"Ossuary rest before the Keeper",stone,bronze);
            player.GetComponent<AssassinSurvival>().ConfigureBossRest(rest);
            encounter.Configure(player, FoundryEnemy("Keeper",.88f,"Hover","Flight"),
                FoundryEnemy("Swordsman",.84f,"CombatIdle","Walk","SwordAttack","Rise"), fire,soul,stone,fireball);
            BuildAbyssTrial(player,encounter,exitGate,stone,paving,bronze,iron,soul,fire);
            player.ConfigureFoundry(encounter);
            player.ConfigureSoulFire(fireball);
        }

        private static void ArenaCylinder(Transform parent, string label, Vector3 point, float radius, float height, Material surface)
        {
            var drum=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name=label;
            drum.transform.SetParent(parent,false);
            drum.transform.position=point;
            drum.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
            drum.GetComponent<Renderer>().sharedMaterial=surface;
            drum.isStatic=true;
        }

        private static void CandleCluster(Transform parent,Vector3 point,Material stone,Material wax,Material fire,int seed)
        {
            Block(parent,"Candle altar",point.x,point.y+.39f,point.z,.68f,.78f,.58f,stone);
            for(int i=0;i<5;i++)
            {
                float x=point.x+(i%3-1)*.14f;
                float z=point.z+(i/3-.5f)*.15f;
                float h=.11f+.034f*((seed+i+9)%4);
                Block(parent,"Dripping wax",x,point.y+.78f+h*.5f,z,.054f,h,.052f,wax);
                Block(parent,"Candle flame",x,point.y+.8f+h,z,.03f,.061f,.029f,fire);
            }
        }

        private static Material FoundryGlow(string name,Color color,float emission)
        {
            var m=GetMaterial(name,color);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color*emission);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject FoundryEnemy(string name,float scale,params string[] clips)
        {
            string path=$"{EncounterArt}/{name}.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.importAnimation=true;
            var config=importer.defaultClipAnimations;
            foreach(var clip in config)
            {
                clip.name=clip.name.Split('|').Last();
                clip.loopTime=clip.name!="SwordAttack" && clip.name!="Rise";
            }
            importer.clipAnimations=config;
            importer.SaveAndReimport();
            string controllerPath=$"{EncounterArt}/{name}.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            if (controller.layers.Length==0) controller.AddLayer("Base Layer");
            var root=controller.layers[0].stateMachine;
            var imported=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            foreach(string clip in clips)
            {
                var state=root.states.FirstOrDefault(item=>item.state.name==clip).state ?? root.AddState(clip);
                state.motion=imported.First(item=>item.name==clip);
                if(clip==clips[0]) root.defaultState=state;
            }
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            obj.transform.localScale=Vector3.one*scale;
            var animator=obj.GetComponent<Animator>();
            if (animator==null) animator=obj.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;
            animator.applyRootMotion=false;
            var spirit=FoundryGlow("Keeper lantern glass",new Color(.085f,.8f,.43f),1.45f);
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name.StartsWith("Hexagonal spirit glass") || renderer.name.StartsWith("Spectral iris"))
                    renderer.sharedMaterial=spirit;
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(obj,$"{EncounterArt}/{name}.prefab");
            Object.DestroyImmediate(obj);
            return prefab;
        }
    }
}
