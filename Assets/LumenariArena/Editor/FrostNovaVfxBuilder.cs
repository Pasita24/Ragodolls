using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LumenariArena.VisualDevelopment;
using Object=UnityEngine.Object;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class FrostNovaVfxBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/";
        private const string VD=Root+"VisualDevelopment/";
        private const string Shared=Root+"GlacialSpear/";
        private static T Asset<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(path);

        public static void Build()
        {
            var ink=Ink("M_FrostNovaRadialInk","M_VD_EnergyBrush",new Color(.14f,.72f,1.03f),.97f,1.48f,.14f,4.3f);
            var wave=Asset<Material>(Shared+"Materials/M_AnimeSpearAxialWave.mat");
            var lightning=Asset<Material>(Shared+"Materials/M_AnimeSpearLightning.mat");
            var ice=Asset<Material>(Shared+"Materials/M_VFX_StylizedCryoIce.mat");
            var radial=Shatter();
            var cooledSeams=new Material(Asset<Material>(Shared+"Materials/M_VFX_StylizedFrostSeams.mat"));
            cooledSeams.SetColor("_Edge",new Color(.04f,.37f,.51f));
            cooledSeams.SetFloat("_Frost",.27f);
            cooledSeams=SaveMaterial("M_FrostNovaColdSeams",cooledSeams);
            var charge=NewPrefab(Root,"VFX_FrostNova_Charge_V2",root=>
            {
                var spiral=Panel(root,"Charge ink",Mesh(VD,"VD_Energy_Sphere"),ink,Vector3.zero,Quaternion.identity,Vector3.one*.25f);
                spiral.gameObject.AddComponent<EnergyStudyRotation>().Configure(new Vector3(.13f,1,.53f),240);
                var converge=Node(root,"Inward crystal flecks");
                var sparks=Particles(converge,10,.24f,-.94f,.022f,88,.28f);
                var shape=sparks.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.26f;shape.radiusThickness=.31f;
                sparks.emission.SetBursts(new[]{new ParticleSystem.Burst(.25f,5),new ParticleSystem.Burst(.48f,7)});
                for(int i=0;i<2;i++)
                {
                    var arc=Fork(root,"Staff frost arc "+(i+1),lightning,316+i*76,.54f+i*.07f,.56f);
                    arc.transform.localRotation=Quaternion.Euler(33+i*51,52+i*35,i*82);
                    arc.transform.localScale=Vector3.one*.23f;
                }
                var p=Node(root,"Charge localized light").gameObject.AddComponent<Light>();
                p.type=LightType.Point;p.range=1.9f;p.color=new Color(.32f,.75f,1);p.intensity=0;p.shadows=LightShadows.None;
                var trail=Node(root,"Staff butt swing ribbon").gameObject.AddComponent<TrailRenderer>();
                trail.time=.11f;trail.minVertexDistance=.018f;
                trail.widthCurve=AnimationCurve.EaseInOut(0,1,1,0);trail.widthMultiplier=.12f;
                trail.sharedMaterial=Asset<Material>(Root+"Materials/M_VFX_EnergyTrail.mat");
                trail.startColor=new Color(.66f,.90f,1,.63f);trail.endColor=new Color(.12f,.35f,.63f,0);
                Audio(root,"Crystalline anticipation","SFX_GlacialSpear_Charge",.40f);
                var sweep=Node(root,"Staff sweep audio");
                Audio(sweep,"Descending sweep","SFX_GlacialSpear_Travel",.23f).GetComponent<GlacialSpearTimedAudio>().Configure(.56f,1.14f);
            });

            var impact=NewPrefab(Root,"VFX_FrostNova_Impact_V2",root=>
            {
                var clock=Node(root,"Radial timing");
                var disc=Node(clock,"Damage footprint alignment");
                var layers=new List<CryoDetonationVfx.Layer>();
                void Schedule(Transform node,float delay,float life=0)
                {
                    node.gameObject.SetActive(false);
                    layers.Add(new CryoDetonationVfx.Layer{visual=node.gameObject,delay=delay,lifetime=life});
                }

                var flash=Node(clock,"01 Staff contact flash");
                flash.localPosition=Vector3.forward*.08f;
                for(int i=0;i<7;i++)
                {
                    Quaternion q=Quaternion.Euler(0,i%2==0?16:-12,i*51.4f+(i%2)*6);
                    Panel(flash,"Radial thrust "+(i+1),Mesh(VD,"VD_Energy_Ribbon"),ink,q*Vector3.right*.67f,
                        q,new Vector3(.46f+i%3*.09f,.34f,.39f));
                }
                Schedule(flash,0,.071f);
                var p=Node(clock,"02 Contact flash light").gameObject.AddComponent<Light>();
                p.type=LightType.Point;p.range=7.2f;p.color=new Color(.68f,.89f,1);p.shadows=LightShadows.None;
                p.transform.localPosition=Vector3.forward*.54f;
                p.gameObject.AddComponent<CryoLightPulse>().Configure(.29f,5.25f,
                    new AnimationCurve(new Keyframe(0,1),new Keyframe(.18f,.61f),new Keyframe(.55f,.19f),new Keyframe(1,0)));
                Schedule(p.transform,0,.30f);
                var lead=Node(disc,"03 Leading 4.5 meter cryo front");
                lead.localPosition=Vector3.forward*.065f;
                var ring=Ring(lead,wave,3.50f,.27f,.94f);
                Set(ring,"expansionSpeed",1.58f);
                Set(ring,"alphaOverLifetime",new AnimationCurve(new Keyframe(0,.86f),new Keyframe(.44f,.90f),new Keyframe(.70f,.51f),new Keyframe(1,0)));
                Schedule(lead,0,.28f);
                var wake=Clone(Asset<GameObject>(Root+"Prefabs/VFX_GlacialSpear_AccelerationWave_R2D.prefab").transform,disc);
                wake.name="04 Broad vapor wake";
                wake.localPosition=Vector3.forward*.12f;
                var delayed= wake.GetComponent<AnimeShockwave>();
                Set(delayed,"radius",3.96f);Set(delayed,"intensity",.37f);Set(delayed,"duration",.39f);
                wake.Find("Residual radial vapor").localScale=Vector3.one*1.18f;
                var vaporShape=wake.Find("Residual radial vapor").GetComponent<ParticleSystem>().shape;
                vaporShape.radius=2.65f;
                Schedule(wake,.108f,.74f);

                var seams=new List<CryoGroundFracture>();
                var names=new[]{"CryoDarkFractures_R2D","CryoSelectiveSeams_R2D"};
                for(int i=0;i<2;i++)
                {
                    var layer=Panel(root,i==0?"Ground cavity":"Ground frost seams",Asset<Mesh>(Shared+"Meshes/"+names[i]+".asset"),
                        i==0?Asset<Material>(Shared+"Materials/M_VFX_StylizedGroundFracture.mat"):cooledSeams,
                        Vector3.zero,Quaternion.identity,new Vector3(1.52f,1.52f,1));
                    var fracture=layer.gameObject.AddComponent<CryoGroundFracture>();
                    Set(fracture,"spreadTime",.215f);Set(fracture,"lift",.012f+i*.008f);
                    Set(fracture,"fadeBegins",.92f);Set(fracture,"fadeEnd",2.45f);
                    layer.gameObject.SetActive(false);seams.Add(fracture);
                }

                Transform band=Node(disc,"05 Ice rim / broken arcs");
                var iceSpikes=new List<Transform>();
                float[] angles={17,42,83,119,156,202,231,267,310,332};
                for(int i=0;i<angles.Length;i++)
                {
                    float a=angles[i]*Mathf.Deg2Rad;
                    Vector3 at=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(2.1f+(i*7%5)*.39f);
                    var mesh=Mesh(VD,i%4==0?"VD_Ice_BrokenIce":"VD_Ice_SecondaryShard");
                    float height=.37f+(i*3%7)*.107f;
                    float width=.20f+(i*7%3)*.08f;
                    iceSpikes.Add(Panel(band,"Outward shard "+(i+1),mesh,ice,at,Quaternion.identity,
                        new Vector3(width/mesh.bounds.size.x,height/mesh.bounds.size.y,width/mesh.bounds.size.z)));
                }
                for(int i=0;i<4;i++)
                {
                    var arc=Node(disc,"06 Traveling fracture arc "+(i+1));
                    Transform a=Node(arc,"Near origin");a.localPosition=new Vector3(.08f,-.08f,.15f);
                    Transform b=Node(arc,"Rim endpoint");
                    float angle=(i*94+18)*Mathf.Deg2Rad;b.localPosition=new Vector3(Mathf.Cos(angle)*3.50f,Mathf.Sin(angle)*3.24f,.28f+i*.07f);
                    var f=Fork(arc,"Radial lightning",lightning,353+i*139,.90f,.69f);
                    Set(f,"origin",a);Set(f,"target",b);Schedule(arc,.047f+i*.037f,.42f);
                }

                var approved=Asset<GameObject>(VD+"Prefabs/VFX_Study_DarkSmoke_V3.prefab");
                var smoke=Clone(approved.transform.Find("Explosion Core"),clock);
                smoke.name="07 Low contact plume";
                smoke.localPosition=new Vector3(0,-.31f,.28f);smoke.localRotation=Quaternion.Euler(90,0,0);
                smoke.localScale=Vector3.one*.39f;
                var m=smoke.GetComponent<ParticleSystem>().main;m.loop=false;m.startLifetime=1.11f;
                m.startColor=new Color(.76f,.83f,.92f,.40f);m.scalingMode=ParticleSystemScalingMode.Hierarchy;
                Schedule(smoke,.028f,1.33f);

                var bank=Node(disc,"08 Frozen vapor banks");
                for(int i=0;i<4;i++)
                {
                    var bankOrigin=Quaternion.Euler(0,0,89*i+18)*new Vector3(1.71f,0,.11f);
                    var turn=Node(bank,"Cold perimeter "+(i+1));
                    turn.localPosition=bankOrigin;turn.localRotation=Quaternion.Euler(90,0,0);
                    Vapor(turn,"Thin vapor crest",Vector3.zero,.59f,true);
                    var mist=turn.GetComponentInChildren<ParticleSystem>();
                    var settings=mist.main;settings.startDelay=.042f*i;
                    settings.startLifetime=1.62f+i*.17f;settings.startSpeed=.52f;
                }
                Schedule(bank,.20f,2.75f);
                Audio(clock,"Cold staff strike","SFX_GlacialSpear_Impact",.55f);
                Audio(clock,"Ice fractures","SFX_GlacialSpear_IceEruption",.43f).GetComponent<GlacialSpearTimedAudio>().Configure(.095f,1.16f);
                Audio(clock,"Cold residue","SFX_GlacialSpear_Residual",.27f).GetComponent<GlacialSpearTimedAudio>().Configure(.51f,1.1f);
                var scheduler=clock.gameObject.AddComponent<CryoDetonationVfx>();scheduler.Configure(layers.ToArray());
                clock.gameObject.SetActive(false);
                root.gameObject.AddComponent<FrostNovaRadialImpact>().Configure(scheduler,disc,radial,seams.ToArray(),iceSpikes.ToArray());
            });

            var scene=EditorSceneManager.OpenScene(CombatScene);
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var rig=player.GetComponentInChildren<Animator>().GetComponentsInChildren<Transform>(true);
            var nova=player.GetComponent<FrostNovaVfx>();
            if(!nova)nova=player.gameObject.AddComponent<FrostNovaVfx>();
            var shaft=rig.Single(x=>x.name.StartsWith("Part_062_Asta_facetada")).GetComponent<SkinnedMeshRenderer>();
            nova.Configure(charge,impact.GetComponent<FrostNovaRadialImpact>(),shaft,rig.Single(x=>x.name=="staff"),player.GetComponent<SpearCameraShake>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static GroundShatterVfx Shatter()
        {
            const string path=Shared+"GroundShatter_FrostNova.asset";
            var profile=Asset<GroundShatterProfile>(path);
            if(!profile)
            {
                profile=Object.Instantiate(Asset<GroundShatterProfile>(Shared+"GroundShatter_Radial.asset"));
                AssetDatabase.CreateAsset(profile,path);
            }
            profile.impactRadius=4.2f;profile.clearCore=1.55f;profile.propagationDelayPerMeter=.022f;
            profile.radialForce=3.4f;profile.verticalForce=2.35f;profile.debrisCount=17;
            profile.minimumSize=.078f;profile.maximumSize=.24f;profile.eruptionDelay=.071f;
            profile.lifetime=1.36f;profile.frostAmount=.42f;
            EditorUtility.SetDirty(profile);
            var stones=Object.Instantiate(Asset<GameObject>(Root+"Prefabs/VFX_GroundShatter_Radial.prefab"));
            stones.name="VFX_GroundShatter_FrostNova";
            try
            {
                Set(stones.GetComponent<GroundShatterVfx>(),"profile",profile);
                return PrefabUtility.SaveAsPrefabAsset(stones,Root+"Prefabs/VFX_GroundShatter_FrostNova.prefab").GetComponent<GroundShatterVfx>();
            }
            finally{Object.DestroyImmediate(stones);}
        }

        private static AudioSource Audio(Transform root,string title,string clip,float volume)
        {
            var node=Node(root,title);
            var source=node.gameObject.AddComponent<AudioSource>();
            source.clip=Asset<AudioClip>(Shared+"Audio/"+clip+".wav");source.volume=volume;source.spatialBlend=1;
            source.playOnAwake=false;source.minDistance=1.8f;source.maxDistance=22;
            source.rolloffMode=AudioRolloffMode.Linear;
            node.gameObject.AddComponent<GlacialSpearTimedAudio>();
            return source;
        }

        private static void Set(Object component,string name,object value)
        {
            var data=new SerializedObject(component);var field=data.FindProperty(name);
            if(value is float number)field.floatValue=number;
            else if(value is AnimationCurve c)field.animationCurveValue=c;
            else field.objectReferenceValue=(Object)value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
