using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildAbyssTrial(AssassinCombat player,FoundryEncounter boss,Transform exitGate,
            Material stone,Material paving,Material bronze,Material iron,Material soul,Material hazard)
        {
            var root=Zone("08 - Trial of the Abyss");
            var zone=root;
            var dash=Zone("01 - stepping stones");dash.SetParent(root,false);
            var shaft=Zone("02 - forward jumping ascent");shaft.SetParent(root,false);
            var bridge=Zone("03 - elevated pendulum viaduct");bridge.SetParent(root,false);
            var lower=Zone("04 - slam court and rebound tower");lower.SetParent(root,false);
            var exit=Zone("05 - falling bridge and gate");exit.SetParent(root,false);
            void Fold(Transform section,float start,float rotation)
            {
                section.rotation=Quaternion.Euler(0,rotation,0);
                section.position=AbyssTrial.PositionOnRoute(new Vector3(0,0,start))-section.rotation*new Vector3(0,0,start);
            }
            const float low=-2.6f, high=3.7f, pit=.0f;
            void Landing(string name,float x,float z0,float z1,float y,float width)
            {
                float half=width*.5f;
                Floor(zone,name,x-half,x+half,z0,z1,y,paving);
                for(int side=-1;side<=1;side+=2)
                {
                    Block(zone,"Bronze platform trim",x+side*(half-.08f),y-.08f,(z0+z1)*.5f,.12f,.12f,z1-z0,bronze);
                    if (!name.StartsWith("Ascent platform"))
                        Block(zone,"Supporting pier",x+side*half*.75f,y-8.5f,(z0+z1)*.5f,1.13f,16f,Mathf.Min(1.4f,z1-z0),stone);
                }
            }
            void Mark(float x,float y,float z)
            {
                var mark=Block(zone,"Emerald route inlay",x,y+.016f,z,.42f,.025f,.42f,soul);
                mark.transform.Rotate(0,45,0);
                DestroyImmediateSafe(mark.GetComponent<Collider>());
            }
            void Lamp(float x,float y,float z,string name)
            {
                AshBeacon(zone,new Vector3(x,y,z),name,stone,bronze);
            }

            Landing("Threshold causeway",0,103.6f,111.5f,low,6f);
            zone=dash;
            Landing("Dash stepping stone 1",0,113f,115.4f,low,2.8f);
            Landing("Dash stepping stone 2",0,118.4f,120.8f,low,2.8f);
            Landing("Wall trial staging terrace",0,123.8f,127.1f,low,6f);
            // A shorter first landing joins the final dash from the second platform.
            Landing("Wall trial safe approach",0,122.5f,124f,low,6f);
            Mark(0,low,109.45f);Mark(0,low,114.2f);Mark(0,low,119.6f);Mark(0,low,124.8f);
            AshBeacon(root,new Vector3(-2.4f,low,108.1f),"First chasm lamp",stone,bronze);
            Lamp(2.35f,low,124.9f,"Wall trial lamp");

            zone=shaft;
            // Seven ordinary jumps rise 6.3 metres along the existing approach.
            for(int step=1;step<=7;step++)
            {
                float start=127.1f+(step-1)*1.6f;
                float top=low+step*.9f;
                Landing("Ascent platform "+step,0,start,step==7?139.1f:start+1.4f,top,3.4f);
                Mark(0,top,start+.9f);
            }

            zone=bridge;
            BuildTrapGallery(bridge,player,high,stone,paving,bronze,iron,soul);
            var swings=System.Array.Empty<Transform>();
            var blades=System.Array.Empty<BoxCollider>();

            zone=lower;
            Landing("Slam receiving dais",0,160.3f,165.1f,pit,5.3f);
            Mark(0,pit,162.7f);
            var plate=Block(zone,"Slam impact plate",0,pit+.025f,162.8f,2.3f,.05f,2.3f,bronze);
            DestroyImmediateSafe(plate.GetComponent<Collider>());
            for(int ring=0;ring<2;ring++)
            for(int i=0;i<24;i++)
            {
                float angle=i*(Mathf.PI*2f)/24;
                float radius=ring==0?.88f:.67f;
                var stroke=Block(zone,"Slam circular inscription",radius*Mathf.Sin(angle),pit+.059f,
                    162.8f+radius*Mathf.Cos(angle),.23f,.025f,.055f,soul);
                stroke.transform.Rotate(0,angle*Mathf.Rad2Deg,0);
                DestroyImmediateSafe(stroke.GetComponent<Collider>());
            }
            Mark(0,pit+.065f,162.8f);
            Block(zone,"High rebound ledge fascia",0,1.58f,166.4f,5.0f,3.2f,.8f,stone);
            Landing("High rebound ledge",0,165.95f,173f,high,5.0f);
            var seal=Block(zone,"Slam locked ward",0,high+1.4f,168.7f,4.85f,2.8f,.26f,soul);
            seal.GetComponent<Renderer>().enabled=false;
            for(int i=0;i<13;i++)
            {
                var bar=Block(zone,"Ward rising green filament",-2.25f+i*.375f,high+1.4f,168.7f,.073f,2.8f,.11f,soul);
                bar.transform.SetParent(seal.transform,true);
                DestroyImmediateSafe(bar.GetComponent<Collider>());
            }
            Lamp(-2f,pit,162.8f,"Slam lantern");Lamp(1.95f,high,171.8f,"High landing lamp");

            // Curving lower scenic balcony around the impact court.
            for(int i=0;i<8;i++)
            {
                float a=(i+1)*Mathf.PI/9f;
                float x=4.05f*Mathf.Sin(a), z=162.7f+3.2f*Mathf.Cos(a);
                var ledge=Block(zone,"Lower curved recovery balcony",x,-1.45f,z,1.75f,.72f,1.55f,paving);
                ledge.transform.Rotate(0,a*Mathf.Rad2Deg,0);
                Block(zone,"Balcony bronze post",x+.65f,-.72f,z,.12f,.75f,.12f,bronze);
            }
            zone=exit;
            var tiles=new Transform[4];
            for(int i=0;i<tiles.Length;i++)
            {
                float z=176.65f+i*4.25f;
                var tile=Block(zone,"Fragile bridge slab",0,high-.36f,z,2.55f,.72f,2.35f,paving);
                tile.isStatic=false;
                tiles[i]=tile.transform;
                var inlay=Block(tile.transform,"Fragile rune",0,.515f,0,.18f,.036f,.18f,soul);
                inlay.transform.localRotation=Quaternion.Euler(0,45,0);
                DestroyImmediateSafe(inlay.GetComponent<Collider>());
            }
            Landing("Next dungeon threshold",0,191.75f,198.1f,high,6.0f);
            Arch(zone,0,197.65f,high,4.3f,6.2f,stone,bronze);

            Lamp(-2.3f,high,195.4f,"Next dungeon beacon A");
            Lamp(2.3f,high,195.4f,"Next dungeon beacon B");

            // Give the viaduct a visible set of massive arches instead of a straight, opaque corridor.
            zone=bridge;
            for(int bay=0;bay<4;bay++)
            {
                float z=141.7f+bay*5.1f;
                foreach(int side in new[]{-1,1})
                {
                    Block(zone,"Viaduct squared buttress",side*1.95f,high-5.5f,z-2.52f,1.12f,10.6f,1.3f,stone);
                    for(int i=0;i<15;i++)
                    {
                        float angle=(i+.5f)*Mathf.PI/15;
                        var arch=Block(zone,"Gothic bridge arch",side*1.95f,high-3.9f+Mathf.Sin(angle)*2.65f,z+Mathf.Cos(angle)*2.52f,
                            .85f,.52f,.64f,stone);
                        arch.transform.rotation=Quaternion.Euler(angle*Mathf.Rad2Deg-90f,0,0);
                    }
                    Block(zone,"Bronze parapet pillar",side*2.32f,high+.35f,z-2.18f,.32f,.68f,.35f,bronze);
                }
                PointLight(zone,"Pendulum amber edge light",new Vector3(-1.8f,high+2.05f,z),new Color(1,.63f,.32f),6.8f,10f);
            }
            zone=shaft;
            PointLight(zone,"Wall shaft green light",new Vector3(0,.5f,131.7f),new Color(.15f,.95f,.48f),8,13);
            zone=lower;
            PointLight(zone,"Slam court green light",new Vector3(0,2f,163),new Color(.14f,1f,.49f),7.5f,13);
            zone=exit;
            PointLight(zone,"Bridge rim light",new Vector3(0,7f,185),new Color(.32f,.85f,.56f),9f,19f);
            zone=dash;
            PointLight(zone,"First stepping stones",new Vector3(0,low+3f,116),new Color(.41f,.94f,.69f),7f,13f);

            // Put each part of the route into the matching position in the reference.
            Fold(dash,110f,90f);
            Fold(shaft,127.1f,0f);
            Fold(bridge,139.1f,90f);
            Fold(lower,160.3f,90f);
            Fold(exit,173f,90f);
            zone=root;
            // Shared cavern around the whole winding route; central space stays open.
            Block(root,"North cavern wall",34f,5f,135.7f,86f,34f,3.7f,stone);
            Block(root,"South cavern wall",36f,5f,100.4f,70f,34f,3.1f,stone);
            Block(root,"Eastern cliff south",81,5,110,3,34,18,stone);
            Block(root,"Eastern cliff north",81,5,131,3,34,12,stone);
            Block(root,"Passage lintel",81,15,122,3,9,6,stone);
            Block(root,"West cavern wall",-8f,5f,119f,3f,34f,36f,stone);
            Block(root,"Hidden cavern roof",35f,20f,119f,88f,2f,38f,stone);
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<13;i++)
            {
                float x=4f+i*5.6f;
                float z=side<0?103f:132.4f;
                PointLight(root,"Emerald light rising from abyss",new Vector3(x,-5.7f,z-side*3.7f),new Color(.12f,.94f,.53f),9f,16f);
            }
            var mist=GetMaterial("Abyss emerald vapour",Color.green);
            mist.shader=Shader.Find("ForgottenKhan/AbyssMist");
            UnityEditor.EditorUtility.SetDirty(mist);
            for(int layer=0;layer<3;layer++)
            {
                var fog=GameObject.CreatePrimitive(PrimitiveType.Quad);
                fog.name="Abyss mist sheet";
                fog.transform.SetParent(root,false);fog.transform.position=new Vector3(36,-11f+layer*1.22f,119);
                fog.transform.rotation=Quaternion.Euler(90,0,0);fog.transform.localScale=new Vector3(86,37,1);
                fog.GetComponent<Renderer>().sharedMaterial=mist;
                DestroyImmediateSafe(fog.GetComponent<Collider>());
            }
            for(int i=0;i<9;i++)
                PointLight(root,"Soft green cavern bounce",new Vector3(1+i*8.3f,10f,115.8f),
                    new Color(.35f,.80f,.58f),10f,21f);
            DressAbyss(root,stone,paving,bronze,iron,soul,hazard);
            BuildDragonPrison(player,stone,paving,bronze,iron,soul,hazard);
            var trial=root.gameObject.AddComponent<AbyssTrial>();
            trial.Configure(player.GetComponent<AssassinSurvival>(),boss,exitGate,swings,blades,tiles,seal.GetComponent<Collider>());
        }

        private static void DressAbyss(Transform root,Material stone,Material paving,Material bronze,
            Material iron,Material soul,Material flame)
        {
            var scenery=Zone("Cliffside necropolis");
            scenery.SetParent(root,false);
            var mesh=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(AshArt+"/Jagged basalt.asset");
            var wax=GetMaterial("Ossuary beeswax",Color.white);
            var patina=GetMaterial("Ossuary patina",Color.gray);
            var random=new System.Random(714);
            float Sample(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());

            // Interlocking rock faces in three depth bands expose ledges and deep fissures.
            for(int bank=0;bank<2;bank++)
            for(int i=0;i<64;i++)
            {
                float x=-5+i*1.34f;
                bool back=bank==1;
                float z=(back?134f:102f)+Sample(-1.2f,1.2f);
                if(!back && x<6)continue;
                var rock=new GameObject("Split basalt escarpment",typeof(MeshRenderer),typeof(MeshFilter));
                rock.transform.SetParent(scenery,false);
                rock.transform.SetPositionAndRotation(new Vector3(x,-13,z),Quaternion.Euler(Sample(-5,5),Sample(0,360),Sample(-8,8)));
                rock.transform.localScale=new Vector3(Sample(1.4f,2.8f),Sample(11,back?32:21),Sample(1.2f,2.45f));
                rock.GetComponent<MeshFilter>().sharedMesh=mesh;
                rock.GetComponent<Renderer>().sharedMaterial=stone;
                rock.isStatic=true;
            }

            // Continuous lower gallery across the gulf, with a parapet and recessed spans.
            for(int i=0;i<8;i++)
            {
                float x=20f+i*6.1f;
                Arch(scenery,x,130,-12f,5f,8.5f,stone,bronze);
                Block(scenery,"Gallery deck",x,-3.35f,130,6.14f,.6f,2.5f,paving);
                Block(scenery,"Gallery handrail",x,-2.28f,128.9f,6.15f,.12f,.13f,bronze);
                for(int post=0;post<3;post++)
                    Block(scenery,"Gallery baluster",x-2.7f+2*post,-2.65f,128.9f,.14f,.8f,.16f,iron);
            }

            // The rear cliff holds a row of funerary chapels looking onto the pendulum bridge.
            for(int bay=0;bay<5;bay++)
            {
                float x=19f+bay*5.7f;
                Block(scenery,"Chapel footing",x,1.5f,129,5.55f,5.6f,3.5f,stone);
                Arch(scenery,x,128.5f,4.3f,3.7f,5.8f,stone,bronze);
                Block(scenery,"Chapel rear slab",x,7.2f,130,4.8f,6f,.65f,iron);
                Block(scenery,"Chapel sill",x,4.45f,127.9f,4.5f,.32f,1.4f,paving);
                AshBeacon(scenery,new Vector3(x,4.61f,128.1f),"Votive lantern",stone,bronze);
                CandleCluster(scenery,new Vector3(x+1.32f,4.6f,127.8f),stone,wax,flame,bay);
            }

            var model=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(AshArt+"/Foundry/Keeper.fbx");
            void Monument(Vector3 foot,float height,float facing)
            {
                var figure=Object.Instantiate(model,scenery);
                figure.name="Stone effigy of the lantern keeper";
                figure.transform.SetPositionAndRotation(foot,Quaternion.Euler(0,facing,0));
                var parts=figure.GetComponentsInChildren<Renderer>();
                var bounds=parts[0].bounds;
                foreach(var part in parts)
                {
                    bounds.Encapsulate(part.bounds);
                    var surfaces=part.sharedMaterials;
                    for(int j=0;j<surfaces.Length;j++)surfaces[j]=patina;
                    part.sharedMaterials=surfaces;
                }
                float scale=height/bounds.size.y;
                figure.transform.localScale*=scale;
                figure.transform.position+=Vector3.up*((foot.y-bounds.min.y)*scale);
                var animator=figure.GetComponentInChildren<Animator>();
                if(animator)DestroyImmediateSafe(animator);
            }
            Block(scenery,"Reliquary cliff pedestal",-2.8f,.1f,118,6,5.8f,5,stone);
            Arch(scenery,-2.8f,119,3,5.8f,11.2f,stone,bronze);
            Monument(new Vector3(-2.8f,3,117.8f),7.8f,155);
            for(int side=-1;side<=1;side+=2)
            {
                float z=122+side*4.45f;
                Block(scenery,"Gate tower",78,-2,z,3.2f,16,3.2f,stone);
                Pillar(scenery,78,z,6,7,stone);
                ArenaCylinder(scenery,"Tower capital",new Vector3(78,12.9f,z),1.12f,.55f,bronze);
                Monument(new Vector3(76.9f,6,z),4.2f,-90);
                // A folded hanging standard with tapering tails and a gilded central emblem.
                for(int strip=-2;strip<=2;strip++)
                {
                    float length=4.3f+.39f*(2-Mathf.Abs(strip));
                    Block(scenery,"Patinated funeral standard",76.32f+.08f*Mathf.Abs(strip),4.8f-length*.5f,z+strip*.38f,.08f,length,.4f,patina);
                }
                var crest=Block(scenery,"Gilded diamond crest",76.24f,3.3f,z,.065f,.65f,.65f,bronze);
                crest.transform.Rotate(45,0,0);
                CandleCluster(scenery,new Vector3(76.8f,6,z+.8f),stone,wax,flame,4);
            }
            // Decorative galleries and monuments cannot catch a falling player or skip checkpoints.
            foreach(var collision in scenery.GetComponentsInChildren<Collider>())DestroyImmediateSafe(collision);
        }
    }
}
