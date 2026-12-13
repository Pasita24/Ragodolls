using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace LumenariArena.VisualDevelopment
{
    internal static class VisualDevelopmentBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/VisualDevelopment/";
        private const string V3="Assets/LumenariArena/VFX/GlacialSpear/";
        internal const string ScenePath="Assets/LumenariArena/Scenes/Lumenari_VFXVisualDevelopment.unity";
        private static readonly Color Slate=new Color(.18f,.216f,.264f);
        private static readonly Color Base=new Color(.23f,.26f,.28f);

        [MenuItem("Lumenari/Visual Development/Build Study Lab")]
        public static void Build()
        {
            ImportMaps();
            var ice=Material("M_VD_SemiRealisticIce","Semi Realistic Ice",m=>
            {
                m.SetTexture("_Fractures",Texture("Ice_InternalFractures"));
                m.SetTexture("_Surface",Texture("Ice_SurfacePack"));
                m.SetTexture("_Normal",Texture("Ice_SurfaceNormal"));
            });
            var flash=Material("M_VD_AnimeLightning","Anime Lightning",null);
            var ribbon=EnergyMaterial("M_VD_EnergyBrush","SharpRibbon",1.2f,.80f);
            var ring=EnergyMaterial("M_VD_EnergyCrescent","ImpactSlash",1.06f,.70f,.18f,.91f);
            var sphere=EnergyMaterial("M_VD_EnergySphere","FlameEdge",1.32f,.67f,.16f,.86f);
            var dark=Material("M_VD_DarkSmoke","Cinematic Smoke",m=>
            {
                m.SetTexture("_Atlas",Texture("Smoke_DarkFlipbook"));
                m.SetColor("_Lit",new Color(.26f,.32f,.40f));
                m.SetFloat("_Interior",1.88f);
            });
            var frozen=Material("M_VD_FrozenVapor","Cinematic Smoke",m=>
            {
                m.SetTexture("_Atlas",Texture("Smoke_FrozenFlipbook"));
                m.SetColor("_Shadow",new Color(.61f,.73f,.80f));
                m.SetColor("_Lit",new Color(.84f,.91f,.95f));
                m.SetColor("_Energy",new Color(.21f,.66f,.83f));
                m.SetFloat("_Interior",.48f);m.SetFloat("_Density",2.1f);m.SetFloat("_Opacity",.89f);m.SetFloat("_SoftDistance",.27f);m.SetFloat("_Dissolve",.015f);
            });
            var neutral=Material("M_VD_StageNeutral",null,m=>m.SetColor("_BaseColor",Slate));
            var slab=Material("M_VD_StageSlabs",null,m=>m.SetColor("_BaseColor",Base));
            var cube=Material("M_VD_ScaleMeter",null,m=>m.SetColor("_BaseColor",new Color(.46f,.47f,.46f)));
            var icePrefab=Prefab("VFX_Study_SemiRealisticIce",root=>
            {
                Exhibit(root,"A Main Glacier","VD_Ice_MainGlacier",ice,new Vector3(-1.68f,0,0),0);
                Exhibit(root,"B Broken Ice","VD_Ice_BrokenIce",ice,new Vector3(0,0,.06f),19);
                Exhibit(root,"C Secondary Shard","VD_Ice_SecondaryShard",ice,new Vector3(1.61f,0,.04f),-23);
            });
            var bolts=Prefab("VFX_Study_AnimeLightning",root=>BuildBolts(root,flash));
            var ribbonPrefab=Prefab("VFX_Study_EnergyRibbon",root=>Ribbon(root,"VD_Energy_Ribbon",ribbon,Vector3.forward,5.5f));
            var ringPrefab=Prefab("VFX_Study_EnergyRing",root=>Ribbon(root,"VD_Energy_Ring",ring,Vector3.forward,75));
            var spherePrefab=Prefab("VFX_Study_EnergySphere",root=>Ribbon(root,"VD_Energy_Sphere",sphere,new Vector3(.31f,1,.21f),62));
            var darkPrefab=Prefab("VFX_Study_DarkSmoke",root=>Smoke(root,dark,false));
            var frozenPrefab=Prefab("VFX_Study_FrozenVapor",root=>Smoke(root,frozen,true));
            if(System.IO.File.Exists(ScenePath))
                return;

            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.64f,.69f,.75f);
            RenderSettings.ambientEquatorColor=new Color(.39f,.42f,.49f);
            RenderSettings.ambientGroundColor=new Color(.20f,.24f,.30f);
            RenderSettings.ambientIntensity=1.1f;
            RenderSettings.fog=false;
            var key=Directional("Neutral Key",new Vector3(48,-36,0),new Color(.96f,.98f,1),1.28f,true);
            Directional("Soft Rim",new Vector3(26,150,0),new Color(.74f,.86f,1),.58f,false);
            Directional("Soft Fill",new Vector3(28,36,0),new Color(1,.94f,.88f),.31f,false);
            var camera=new GameObject("Study Camera").AddComponent<Camera>();
            camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.064f,.081f,.111f);
            camera.farClipPlane=45;
            camera.allowHDR=true;
            camera.GetUniversalAdditionalCameraData().requiresDepthOption=CameraOverrideOption.On;
            var glow=CreateBloom();
            var station=new Transform[4];
            station[0]=Station("01 Semi-Realistic Ice",0,neutral);
            station[1]=Station("02 Anime Lightning",32,neutral);
            station[2]=Station("03 Energy Surfaces",64,neutral);
            station[3]=Station("04 Cinematic Smoke",96,neutral);

            var oldIce=AssetDatabase.LoadAssetAtPath<Material>(V3+"Materials/M_CryoCrystal_V3.mat");
            Exhibit(station[0],"Left Reference - same mesh V3 material","VD_Ice_MainGlacier",oldIce,new Vector3(-3.4f,.13f,.02f),0);
            Primitive(station[0],"Reference Plinth",new Vector3(-3.4f,.035f,0),new Vector3(1.38f,.16f,1.50f),slab);
            var current=Instance(station[0],icePrefab,new Vector3(1.1f,.13f,0));
            foreach(var part in current.Cast<Transform>())
                Primitive(station[0],"Study Plinth",new Vector3(part.localPosition.x+1.1f,.035f,.02f),
                    new Vector3(1.38f,.16f,1.50f),slab);
            Primitive(station[0],"One Meter Scale",new Vector3(3.75f,.49f,.76f),new Vector3(.24f,1,.24f),cube);

            var oldImpact=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/LumenariArena/VFX/Prefabs/VFX_GlacialSpear_Impact_V3.prefab");
            Reference(oldImpact,"Detonation/Explosion Branches",station[1],new Vector3(-2.53f,1.38f,0),.63f,"Left reference - V3 forks");
            Instance(station[1],bolts,new Vector3(1.95f,1.50f,0));
            Primitive(station[1],"Reference Deck",new Vector3(-2.55f,.022f,.1f),new Vector3(3.1f,.11f,1.6f),slab);
            Primitive(station[1],"Study Deck",new Vector3(1.75f,.022f,.1f),new Vector3(3.6f,.11f,1.6f),slab);

            var oldVortex=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/LumenariArena/VFX/Prefabs/VFX_GlacialSpear_CryoVortex_V3.prefab");
            Reference(oldVortex,"ConcentratedSphere/EnergySphere",station[2],new Vector3(-3.58f,1.26f,.35f),.86f,"Left reference - V3 shell");
            Instance(station[2],ribbonPrefab,new Vector3(-1.10f,1.44f,.09f)).localScale=Vector3.one*.68f;
            Instance(station[2],ringPrefab,new Vector3(1.70f,1.31f,.06f)).localScale=Vector3.one*.75f;
            Instance(station[2],spherePrefab,new Vector3(3.67f,1.36f,0)).localScale=Vector3.one*.79f;

            var oldSmoke=Reference(oldImpact,"Detonation/ExplosionSmoke",station[3],new Vector3(-3.4f,.79f,.5f),
                .86f,"Left reference - V3 smoke");
            var reference=oldSmoke.GetComponent<ParticleSystem>();
            var legacyMain=reference.main;
            legacyMain.loop=true;legacyMain.duration=3.2f;
            Instance(station[3],darkPrefab,new Vector3(-.20f,.52f,.34f));
            Instance(station[3],frozenPrefab,new Vector3(3.0f,.19f,.11f));
            Primitive(station[3],"One Meter Scale",new Vector3(4.1f,.49f,1.4f),new Vector3(.24f,1,.24f),cube);

            var lab=new GameObject("Visual Development | 1-4 / arrows / L / B").AddComponent<VisualDevelopmentLab>();
            lab.Configure(camera,key,glow,station,
                new[]{new Vector3(0,1.08f,0),new Vector3(0,1.25f,0),new Vector3(0,1.33f,0),new Vector3(0,1.31f,.16f)},
                new[]{2.46f,2.65f,2.72f,2.81f});
            lab.SetLight(0);lab.SetBloom(false);lab.Show(0);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("Could not save Visual Development Lab");
            AssetDatabase.SaveAssets();
        }

        private static void ImportMaps()
        {
            foreach(string path in AssetDatabase.FindAssets("t:Texture2D",new[]{Root+"Textures"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var i=(TextureImporter)AssetImporter.GetAtPath(path);
                bool normal=path.EndsWith("SurfaceNormal.png",StringComparison.Ordinal);
                var type=normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var wrap=path.Contains("LongitudinalFlow") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if(i.textureType==type && i.wrapMode==wrap && !i.sRGBTexture && !i.mipmapEnabled) continue;
                i.textureType=type;i.sRGBTexture=false;i.wrapMode=wrap;i.mipmapEnabled=false;
                i.textureCompression=TextureImporterCompression.Uncompressed;
                i.SaveAndReimport();
            }
        }

        private static Material Material(string name,string shader,Action<Material> setup)
        {
            string path=Root+"Materials/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing) return existing;
            var resource=Shader.Find(shader==null ? "Universal Render Pipeline/Lit" : "Lumenari/Visual Development/"+shader);
            if(!resource) throw new InvalidOperationException("Missing shader "+shader);
            var result=new Material(resource);
            setup?.Invoke(result);
            AssetDatabase.CreateAsset(result,path);
            return result;
        }
        private static Material EnergyMaterial(string name,string ink,float speed,float gain,float threshold=.23f,float opacity=.91f) =>
            Material(name,"Anime Energy",m=>
            {
                m.SetTexture("_Mask",Texture("Energy_"+ink));
                m.SetTexture("_Flow",Texture("Energy_LongitudinalFlow"));
                m.SetFloat("_FlowSpeed",speed);m.SetFloat("_CoreIntensity",gain);
                m.SetFloat("_MaskThreshold",threshold);m.SetFloat("_Opacity",opacity);
            });
        private static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Textures/T_VD_"+name+".png");
        private static Mesh Mesh(string name) => AssetDatabase.LoadAllAssetsAtPath(Root+"Meshes/"+name+".obj").OfType<Mesh>().Single();
        private static Transform Child(Transform parent,string name,Vector3 location)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);child.localPosition=location;
            return child;
        }
        private static GameObject Prefab(string name,Action<Transform> author)
        {
            string path=Root+"Prefabs/"+name+".prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(existing) return existing;
            var node=new GameObject(name);
            try
            {
                author(node.transform);
                return PrefabUtility.SaveAsPrefabAsset(node,path);
            }
            finally {Object.DestroyImmediate(node);}
        }
        private static Transform Instance(Transform root,GameObject prefab,Vector3 location)
        {
            var node=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root)).transform;
            node.localPosition=location;
            return node;
        }
        private static Transform Reference(GameObject from,string path,Transform parent,Vector3 location,float scale,string label)
        {
            var node=Object.Instantiate(from.transform.Find(path).gameObject,parent,false).transform;
            node.name=label;node.localPosition=location;node.localRotation=Quaternion.identity;node.localScale=Vector3.one*scale;
            node.gameObject.SetActive(true);
            return node;
        }
        private static void Exhibit(Transform root,string label,string file,Material material,Vector3 location,float yaw)
        {
            var node=Child(root,label,location);
            node.localRotation=Quaternion.Euler(0,yaw,0);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=Mesh(file);
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private static void Primitive(Transform root,string name,Vector3 pos,Vector3 dimensions,Material material)
        {
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name=name;cube.transform.SetParent(root,false);
            cube.transform.localPosition=pos;cube.transform.localScale=dimensions;
            cube.GetComponent<MeshRenderer>().sharedMaterial=material;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
        }
        private static Transform Station(string name,float x,Material material)
        {
            var station=Child(null,name,new Vector3(x,0,0));
            Primitive(station,"Neutral Floor",new Vector3(0,-.08f,0),new Vector3(12,.15f,8.4f),material);
            return station;
        }
        private static Light Directional(string name,Vector3 angle,Color tint,float value,bool shadows)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(angle);
            light.color=tint;light.intensity=value;light.shadows=shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }
        private static Volume CreateBloom()
        {
            string path=Root+"Materials/VD_OptionalBloom.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(!profile)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,path);
                var bloom=profile.Add<Bloom>();
                bloom.threshold.Override(1.10f);bloom.intensity.Override(.23f);
                AssetDatabase.AddObjectToAsset(bloom,profile);
            }
            var volume=new GameObject("Moderate Bloom | Off by default").AddComponent<Volume>();
            volume.isGlobal=true;volume.sharedProfile=profile;volume.weight=0;
            return volume;
        }

        private static void BuildBolts(Transform root,Material material)
        {
            var arc=Mesh("VD_Lightning_Arc");
            var fork=Mesh("VD_Lightning_Fork");
            var branch=Mesh("VD_Lightning_Rupture");
            Stroke("Single flash",new Vector3(0,.96f,0),0,new[]{arc},112,.69f,.102f,1.05f);
            Stroke("Forked lightning",new Vector3(.15f,.12f,0),7,new[]{fork,branch},351,.53f,.133f,1.18f);
            Stroke("Cluster leading",new Vector3(-.05f,-.68f,0),-9,new[]{branch,fork},692,.36f,.116f,1.0f);
            Stroke("Cluster ricochet",new Vector3(.24f,-.79f,.14f),22,new[]{fork,arc},534,.43f,.095f,.77f);
            Stroke("Cluster remnant",new Vector3(.05f,-.62f,.22f),-18,new[]{arc,branch},104,.38f,.082f,.72f);
            void Stroke(string name,Vector3 p,float roll,Mesh[] variants,int seed,float interval,float duration,float gain)
            {
                var node=Child(root,name,p);
                node.localRotation=Quaternion.Euler(0,0,roll);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh=variants[0];
                var renderer=node.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
                node.gameObject.AddComponent<LightningStudyPulse>().Configure(variants,seed,interval,duration,gain);
            }
        }
        private static void Ribbon(Transform root,string name,Material material,Vector3 axis,float speed)
        {
            Exhibit(root,"Directional ink",name,material,Vector3.zero,0);
            root.GetChild(0).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            root.GetChild(0).gameObject.AddComponent<EnergyStudyRotation>().Configure(axis,speed);
        }
        private static void Smoke(Transform root,Material material,bool vapor)
        {
            var ps=Child(root,vapor ? "Low drifting sheet" : "Rising turbulent lobes",Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false;ps.randomSeed=vapor?701u:192u;
            var main=ps.main;
            main.duration=3.2f;main.loop=true;main.playOnAwake=true;main.maxParticles=12;
            main.startLifetime=new ParticleSystem.MinMaxCurve(vapor?2.38f:1.52f,vapor?2.91f:2.47f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(vapor?.43f:.64f,vapor?.87f:1.35f);
            main.startSize3D=true;
            main.startSizeX=new ParticleSystem.MinMaxCurve(vapor?1.48f:1.23f,vapor?2.55f:1.94f);
            main.startSizeY=new ParticleSystem.MinMaxCurve(vapor?.48f:1.1f,vapor?.81f:1.84f);
            main.startSizeZ=1;
            main.startRotation=new ParticleSystem.MinMaxCurve(vapor?-.26f:-.56f,vapor?.26f:.56f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=ps.shape;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.rotation=new Vector3(vapor?-13f:-73f,vapor?44f:0,0);
            shape.angle=vapor?17f:29f;shape.radius=vapor?.39f:.21f;
            var emission=ps.emission;
            emission.rateOverTime=0;
            emission.SetBursts(new[]{new ParticleSystem.Burst(.04f,(short)(vapor?5:6)),new ParticleSystem.Burst(.28f,(short)(vapor?3:2))});
            var sheet=ps.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesX=4;sheet.numTilesY=4;
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.014f),new Keyframe(.32f,.37f),new Keyframe(1,.928f)));
            sheet.startFrame=new ParticleSystem.MinMaxCurve(0,.054f);
            var grow=ps.sizeOverLifetime;
            grow.enabled=true;
            grow.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,vapor?.69f:.39f),
                new Keyframe(vapor?.49f:.23f,1.03f),new Keyframe(1,vapor?1.63f:1.79f)));
            var tint=ps.colorOverLifetime;
            tint.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.72f,.83f,.93f),1)},
                new[]{new GradientAlphaKey(.12f,0),new GradientAlphaKey(.94f,.10f),new GradientAlphaKey(.68f,.47f),new GradientAlphaKey(0,1)});
            tint.color=gradient;
            var motion=ps.limitVelocityOverLifetime;
            motion.enabled=true;motion.limit=.79f;motion.dampen=.40f;
            var noise=ps.noise;
            noise.enabled=true;noise.strength=vapor?.16f:.29f;noise.frequency=1.22f;noise.scrollSpeed=.36f;
            noise.quality=ParticleSystemNoiseQuality.Low;
            var roll=ps.rotationOverLifetime;
            roll.enabled=true;
            roll.z=new ParticleSystem.MinMaxCurve(vapor?-.18f:-.62f,vapor?.19f:.74f);
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;renderer.sortMode=ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.UV2,ParticleSystemVertexStream.AnimBlend});
        }
    }
}
