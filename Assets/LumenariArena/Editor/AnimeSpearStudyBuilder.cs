using System;
using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace LumenariArena
{
    internal static class AnimeSpearStudyBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/";
        private const string VD=Root+"VisualDevelopment/";
        private const string Spear=Root+"GlacialSpear/";
        public const string VisualScene="Assets/LumenariArena/Scenes/Lumenari_VFXVisualDevelopment.unity";
        public const string CombatScene="Assets/LumenariArena/Scenes/Lumenari_VFXLab.unity";
        private static T Asset<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path);

        public static void Build()
        {
            Material wave=Ink("M_AnimeShockwave","M_VD_EnergyCrescent",new Color(.05f,.53f,.96f),.97f,1.15f,.16f,3.1f);
            Material dome=Ink("M_AnimeBlastDome","M_VD_EnergySphere",new Color(.016f,.30f,.68f),.58f,.68f,.23f,2.4f);
            Material shell=Ink("M_AnimeSpearShell","M_VD_EnergyBrush",new Color(.023f,.50f,.91f),.91f,.74f,.19f,4.6f);
            Material outer=Ink("M_AnimeSpearFringe","M_VD_EnergyBrush",new Color(.014f,.19f,.53f),.57f,.27f,.25f,2.75f);
            Material streak=Ink("M_AnimeSpearStreaks","M_VD_EnergyBrush",new Color(.035f,.59f,1.05f),.72f,.92f,.20f,5.8f);
            Material lightning=new Material(Asset<Material>(VD+"Materials/M_VD_PropagatingLightning.mat"));
            lightning.SetFloat("_Opacity",.61f);
            lightning=SaveMaterial("M_AnimeSpearLightning",lightning);

            var ring=NewPrefab(VD,"VFX_Study_EnergyShockwave",root=>Ring(root,wave,1.67f,.32f,1.09f));
            var blast=NewPrefab(VD,"VFX_Study_BlastDome",root=>
            {
                Transform front=Node(root,"Open front");
                Panel(front,"Lifted stroke bands",Mesh(VD,"VD_Energy_Sphere"),dome,
                    new Vector3(0,0,.39f),Quaternion.identity,new Vector3(1,1,.64f));
                Panel(front,"Crossed broken bands",Mesh(VD,"VD_Energy_Sphere"),dome,
                    new Vector3(0,0,.34f),Quaternion.Euler(0,0,63),new Vector3(.84f,1,.48f));
                Panel(front,"Irregular leading rim",Mesh(VD,"VD_Energy_Ring"),wave,Vector3.zero,
                    Quaternion.Euler(0,0,17),Vector3.one);
                root.gameObject.AddComponent<AnimeShockwave>().Configure(front,front.GetComponentsInChildren<Renderer>(),1.39f,.33f,.94f);
            });
            var ground=NewPrefab(VD,"VFX_Study_GroundShockwave",root=>
            {
                Ring(root,wave,1.9f,.34f,.94f);
                Transform debris=Node(root,"Radial ice fragments");
                debris.localRotation=Quaternion.Euler(0,0,13);
                Particles(debris,14,.40f,3.1f,.057f,84,0);
                Vapor(root,"Surface vapor",new Vector3(.2f,0,.29f),.68f,false);
                LowSmoke(root);
            });
            BindWaves(ring,blast,ground);

            var charge=NewPrefab(Root,"VFX_GlacialSpear_Charge_V4",root=>
            {
                CopyChargeAudio(root);
                Transform energy=Node(root,"EnergyCore");
                energy.localPosition=Vector3.forward*.13f;
                energy.localScale=Vector3.one*.35f;
                Transform core=Panel(energy,"White core",PrimitiveMesh(),Asset<Material>(Spear+"Materials/M_CryoWhiteCore_V3.mat"),
                    Vector3.zero,Quaternion.identity,Vector3.one*.69f);
                core.gameObject.AddComponent<EnergyStudyRotation>().Configure(new Vector3(0,1,1),180);
                var inkA=Panel(energy,"Orbital ink A",Mesh(VD,"VD_Energy_Sphere"),shell,Vector3.zero,Quaternion.identity,Vector3.one);
                var inkB=Panel(energy,"Orbital ink B",Mesh(VD,"VD_Energy_Sphere"),outer,Vector3.zero,
                    Quaternion.Euler(43,74,23),Vector3.one*1.16f);
                inkA.gameObject.AddComponent<EnergyStudyRotation>().Configure(new Vector3(1,1,.2f),300);
                inkB.gameObject.AddComponent<EnergyStudyRotation>().Configure(new Vector3(.5f,1,-.4f),-230);
                var forks=new LightningPropagation[3];
                for(int i=0;i<forks.Length;i++)
                {
                    Vector3 azimuth=Quaternion.Euler(i*69,i*117+21,i*48)*new Vector3(.69f,0,.15f);
                    Transform source=Node(root,"Convergence origin "+(i+1));
                    source.localPosition=azimuth+energy.localPosition;
                    var fork=Fork(root,"Inward fork "+(i+1),lightning,517+i*197,.51f+.09f*i,.76f);
                    var settings=new SerializedObject(fork);
                    settings.FindProperty("origin").objectReferenceValue=source;
                    settings.FindProperty("target").objectReferenceValue=energy;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    forks[i]=fork;
                }
                var pull=new AnimeShockwave[2];
                for(int i=0;i<pull.Length;i++)
                {
                    var node=Node(root,"Compression arc "+(i+1));
                    node.localPosition=energy.localPosition;
                    node.localRotation=Quaternion.Euler(48+i*74,34+i*30,19+i*44);
                    pull[i]=Ring(node,wave,.43f+i*.11f,.15f,.65f,true);
                }

                Converge(root);
                Vapor(root,"Subtle cold breath",new Vector3(0,-.095f,-.11f),.19f,true);
                var light=Node(root,"Localized charge light").gameObject.AddComponent<Light>();
                light.type=LightType.Point;
                light.color=new Color(.32f,.76f,1f);
                light.range=2.15f;
                light.intensity=0;
                light.shadows=LightShadows.None;
                light.transform.localPosition=energy.localPosition;
                root.gameObject.AddComponent<AnimeSpearCharge>().Configure(energy,light,forks,pull);
            });

            var beam=NewPrefab(Root,"VFX_GlacialSpear_Beam_V4",root=>
            {
                var v3=Asset<GameObject>(Root+"Prefabs/VFX_GlacialSpear_Beam_V3.prefab");
                Transform body=Node(root,"BeamGeometry");
                Panel(body,"BeamCore",Mesh(Spear,"BeamCore"),Asset<Material>(Spear+"Materials/M_CryoWhiteCore_V3.mat"),
                    Vector3.zero,Quaternion.identity,new Vector3(.52f,.52f,1));
                Panel(body,"Sheared cyan shell",Mesh(Spear,"CyanEnergyShell"),shell,
                    Vector3.zero,Quaternion.identity,new Vector3(.94f,.94f,1));
                Panel(body,"Separated outer strokes",Mesh(Spear,"BeamRibbon"),outer,
                    Vector3.zero,Quaternion.Euler(0,0,13),new Vector3(1.32f,1.18f,1));
                Panel(body,"Longitudinal streaks",Mesh(Spear,"EnergyStreaks"),streak,
                    Vector3.zero,Quaternion.identity,new Vector3(1.12f,1.12f,1));
                for(int i=0;i<3;i++)
                {
                    var rail=Node(body,"Longitudinal ink plane "+(i+1));
                    rail.localRotation=Quaternion.Euler(0,0,29+i*62);
                    Panel(rail,"Broken brush stroke",Mesh(VD,"VD_Energy_Ribbon"),i==0?streak:outer,
                        Vector3.back*.5f,Quaternion.Euler(0,90,0),new Vector3(.255f,.45f,.58f));
                }
                for(int i=0;i<4;i++)
                {
                    float angle=i*92+27;
                    var fork=Fork(body,"Sheath lightning "+(i+1),lightning,712+i*73,.61f+i*.065f,.67f);
                    var direction=Quaternion.Euler(0,0,angle);
                    fork.transform.localPosition=direction*Vector3.right*.32f+Vector3.back*(.22f+i*.17f);
                    fork.transform.localRotation=Quaternion.Euler(0,51+i*7,angle);
                    fork.transform.localScale=new Vector3(.22f,.20f,.116f);
                }
                Transform release=Clone(v3.transform.Find("ReleaseBurst"),root);
                release.Find("ReleaseRing")?.gameObject.SetActive(false);
                release.Find("ReleaseFlash").localScale*=.69f;
                var point=release.Find("ReleasePoint");
                if(point) point.localPosition=Vector3.zero;
                var lead=Node(release,"Release leading shockwave");
                Ring(lead,wave,.94f,.215f,.78f);
                var wake=Node(release,"Release trailing shockwave");
                wake.localPosition=Vector3.back*.13f;
                wake.localRotation=Quaternion.Euler(0,0,55);
                Ring(wake,dome,1.22f,.29f,.46f);
                Vapor(release,"Release vapor",new Vector3(0,-.21f,-.10f),.27f,true);
                var travel=v3.GetComponentsInChildren<AudioSource>(true).First(source=>source.name=="SFX_Travel");
                Clone(travel.transform,root);
                var component=root.gameObject.AddComponent<GlacialSpearBeamVfx>();
                component.Configure(body,release);
                var settings=new SerializedObject(component);
                settings.FindProperty("cinematic").boolValue=true;
                settings.FindProperty("thickness").animationCurveValue=new AnimationCurve(
                    new Keyframe(0,.55f),new Keyframe(.055f,1.11f),new Keyframe(.25f,.96f),new Keyframe(1,.86f));
                settings.ApplyModifiedPropertiesWithoutUndo();
                root.gameObject.AddComponent<AnimeSpearSpan>();
            });

            var scene=EditorSceneManager.OpenScene(CombatScene);
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            player.GetComponent<GlacialSpearVfx>().ConfigureAnimeStudy(charge,beam.GetComponent<GlacialSpearBeamVfx>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void BindWaves(params GameObject[] studies)
        {
            var scene=EditorSceneManager.OpenScene(VisualScene);
            var lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
            var data=new SerializedObject(lab);
            var stations=data.FindProperty("stations");
            Transform station=scene.GetRootGameObjects().SingleOrDefault(g=>g.name=="05 Shockwaves")?.transform;
            if(!station)
            {
                station=new GameObject("05 Shockwaves").transform;
                station.position=new Vector3(128,0,0);
                Transform smoke=(Transform)stations.GetArrayElementAtIndex(3).objectReferenceValue;
                var stage=smoke.Cast<Transform>().First(child=>child.GetComponent<MeshRenderer>() &&
                    child.localScale.x>5);
                Clone(stage,station);
            }
            foreach(Transform child in station.Cast<Transform>().Where(t=>t.name.StartsWith("VFX_Study_")).ToArray())
                Object.DestroyImmediate(child.gameObject);
            var instances=new GameObject[studies.Length];
            for(int i=0;i<studies.Length;i++)
            {
                instances[i]=(GameObject)PrefabUtility.InstantiatePrefab(studies[i],station);
                Transform node=instances[i].transform;
                node.localPosition=new Vector3(-3.15f+i*3.15f,i==0?1.35f:.16f,0);
                node.localRotation=i==0?Quaternion.Euler(0,-23,4):Quaternion.Euler(-90,0,0);
            }
            var player=station.GetComponent<ShockwaveExhibit>();
            if(!player) player=station.gameObject.AddComponent<ShockwaveExhibit>();
            player.Configure(instances);
            stations.arraySize=5;
            stations.GetArrayElementAtIndex(4).objectReferenceValue=station;
            var center=data.FindProperty("center");center.arraySize=5;
            center.GetArrayElementAtIndex(4).vector3Value=new Vector3(0,1f,0);
            var framing=data.FindProperty("framing");framing.arraySize=5;
            framing.GetArrayElementAtIndex(4).floatValue=3.05f;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        internal static AnimeShockwave Ring(Transform root,Material material,float radius,float duration,float strength,bool inward=false)
        {
            Transform shape=Node(root,"Broken ring ink");
            Mesh wave=Mesh(VD,"VD_Energy_Ring");
            Panel(shape,"Tapered primary stroke",wave,material,Vector3.zero,Quaternion.identity,Vector3.one);
            Panel(shape,"Offset secondary cuts",wave,material,Vector3.back*.048f,
                Quaternion.Euler(0,0,72),new Vector3(.83f,.85f,.63f));
            var wavePlayer=root.gameObject.AddComponent<AnimeShockwave>();
            wavePlayer.Configure(shape,shape.GetComponentsInChildren<Renderer>(),radius,duration,strength,inward);
            return wavePlayer;
        }

        private static void LowSmoke(Transform root)
        {
            var source=Asset<GameObject>(VD+"Prefabs/VFX_Study_DarkSmoke_V3.prefab");
            var original=source.transform.Find("Ground Roll");
            var dust=Clone(original,root);
            dust.name="Ground roll from Pyro V3";
            dust.localPosition=new Vector3(-.16f,0,.26f);
            dust.localRotation=Quaternion.Euler(90,0,4);
            dust.localScale=Vector3.one*.70f;
            var particle=dust.GetComponent<ParticleSystem>();
            var main=particle.main;main.loop=false;main.startLifetime=1.28f;
        }

        internal static void Vapor(Transform root,string label,Vector3 position,float size,bool sparse)
        {
            var source=Asset<GameObject>(VD+"Prefabs/VFX_Study_FrozenVapor_V3.prefab");
            var node=Node(root,label);
            node.localPosition=position;
            node.localScale=Vector3.one*size;
            foreach(var template in source.GetComponentsInChildren<ParticleSystem>())
            {
                Transform layer=Clone(template.transform,node);
                layer.localPosition*=.48f;
                if (Mathf.Abs(Vector3.Dot(root.forward,Vector3.up))>.8f) layer.localRotation=Quaternion.Euler(90,0,0);
                var particle=layer.GetComponent<ParticleSystem>();
                var main=particle.main;main.loop=false;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                if(sparse)
                {
                    main.startLifetime=.46f;main.startSpeed=.11f;
                    var burst=particle.emission;burst.SetBursts(new[]{new ParticleSystem.Burst(0,1)});
                    break;
                }
            }
            if(!sparse) node.localRotation=Quaternion.Euler(90,0,0);
        }

        private static void CopyChargeAudio(Transform root)
        {
            var v3=Asset<GameObject>(Root+"Prefabs/VFX_GlacialSpear_Charge_V3.prefab");
            var cue=v3.GetComponentsInChildren<AudioSource>(true).Single(audio=>audio.name=="SFX_Charge");
            Clone(cue.transform,root);
        }

        private static void Converge(Transform root)
        {
            Transform node=Node(root,"Crystal sparks pulled inward");
            var fx=Particles(node,11,.30f,-1.55f,.028f,90,.34f);
            var shape=fx.shape;
            shape.shapeType=ParticleSystemShapeType.Sphere;
            shape.radius=.59f;shape.radiusThickness=.16f;
            var emission=fx.emission;
            emission.SetBursts(new[]{new ParticleSystem.Burst(.34f,5),new ParticleSystem.Burst(.58f,8)});
        }

        internal static ParticleSystem Particles(Transform node,short count,float life,float speed,float size,float angle,float when)
        {
            var fx=node.gameObject.AddComponent<ParticleSystem>();
            fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=fx.main;main.loop=false;main.duration=1.12f;
            main.startLifetime=new ParticleSystem.MinMaxCurve(life*.69f,life);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.74f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.44f,size);
            main.startColor=new Color(.61f,.88f,1f);
            main.maxParticles=18;
            var emission=fx.emission;emission.rateOverTime=0;
            emission.SetBursts(new[]{new ParticleSystem.Burst(when,count)});
            var shape=fx.shape;shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=angle;shape.radius=.11f;
            var sizeOver=fx.sizeOverLifetime;sizeOver.enabled=true;
            sizeOver.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var renderer=fx.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Stretch;
            renderer.velocityScale=.10f;renderer.lengthScale=2.4f;
            renderer.sharedMaterial=Asset<Material>(Root+"Materials/M_VFX_IceGlint.mat");
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return fx;
        }

        internal static LightningPropagation Fork(Transform root,string label,Material material,int seed,float cadence,float gain)
        {
            var node=Node(root,label);
            var strokes=new[]{"Fork","Rupture"}.Select(n=>Mesh(VD,"VD_Lightning_"+n+"_Propagating")).ToArray();
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=strokes[0];
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            node.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var propagation=node.gameObject.AddComponent<LightningPropagation>();
            propagation.Configure(strokes,seed,cadence,gain);
            return propagation;
        }

        private static Mesh PrimitiveMesh()
        {
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh=primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            return mesh;
        }

        internal static Mesh Mesh(string folder,string name) =>
            AssetDatabase.LoadAllAssetsAtPath(folder+"Meshes/"+name+".obj").OfType<Mesh>().Single();

        internal static Material Ink(string name,string template,Color secondary,float opacity,float gloss,float threshold,float flow)
        {
            var m=new Material(Asset<Material>(VD+"Materials/"+template+".mat"));
            m.SetColor("_SecondaryColor",secondary);
            m.SetColor("_CoreColor",new Color(.9f,1.16f,1.30f));
            m.SetFloat("_Opacity",opacity);m.SetFloat("_CoreIntensity",gloss);
            m.SetFloat("_MaskThreshold",threshold);m.SetFloat("_FlowSpeed",flow);
            return SaveMaterial(name,m);
        }

        internal static Material SaveMaterial(string name,Material scratch)
        {
            string path=Spear+"Materials/"+name+".mat";
            var asset=Asset<Material>(path);
            if(asset)
            {
                asset.CopyPropertiesFromMaterial(scratch);
                Object.DestroyImmediate(scratch);
                EditorUtility.SetDirty(asset);
                return asset;
            }
            AssetDatabase.CreateAsset(scratch,path);
            return scratch;
        }

        internal static Transform Panel(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            Transform node=Node(parent,name);
            node.SetLocalPositionAndRotation(position,rotation);
            node.localScale=scale;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            return node;
        }

        internal static Transform Node(Transform parent,string name)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            return child;
        }

        internal static Transform Clone(Transform original,Transform parent)
        {
            Transform copy=Object.Instantiate(original,parent,false);
            copy.name=original.name;
            return copy;
        }

        internal static GameObject NewPrefab(string folder,string name,Action<Transform> author)
        {
            var root=new GameObject(name);
            try
            {
                author(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root,folder+"Prefabs/"+name+".prefab");
            }
            finally {Object.DestroyImmediate(root);}
        }
    }
}



