using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static LumenariArena.LumenariIceBoltVfxBuilder;
using Object=UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariCinematicSpearBuilder
    {
        private const string Root=LumenariGameplayBuilder.Root+"/VFX/";
        private const string Spear=Root+"GlacialSpear/";
        private static readonly Color Cold=new Color(.24f,.79f,1);
        private static readonly Color White=new Color(.90f,.98f,1);
        private static readonly Quaternion Across=Quaternion.Euler(65,28,17);

        [MenuItem("Lumenari/Build Cinematic Glacial Spear V3")]
        public static void Build()
        {
            var fractureSource=(ModelImporter)AssetImporter.GetAtPath(Spear+"Meshes/CryoGroundFracture.obj");
            if(!fractureSource.isReadable)
            {
                fractureSource.isReadable=true;
                fractureSource.SaveAndReimport();
            }
            var gloss=Material("M_CryoCrystal_V3","Lumenari/VFX/Cinematic Cryo Crystal",m=>
            {
                m.SetColor("_Deep",new Color(.016f,.090f,.21f));
                m.SetColor("_Ice",new Color(.13f,.48f,.73f));
                m.SetColor("_Edge",new Color(.19f,.76f,1.15f));
                m.SetFloat("_Rim",.28f);m.SetFloat("_Veins",.18f);
            });
            var core=Energy("M_CryoWhiteCore_V3",new Color(.91f,1.10f,1.19f),.99f,.23f,0,.03f);
            var shell=Energy("M_CryoShear_V3",new Color(.07f,.53f,.91f),.91f,.96f,.86f,.90f);
            var fringe=Energy("M_CryoFringe_V3",new Color(.037f,.25f,.74f),.20f,.93f,.98f,.63f);
            var ribbon=Energy("M_CryoRibbons_V3",new Color(.22f,.78f,1.28f),.80f,.92f,.10f,.95f,true);
            var white=Stamp("M_CryoRupture_V3","Rupture",new Color(1.36f,1.54f,1.69f),1,.94f,false);
            var ring=Stamp("M_CryoTornWave_V3","TornWave",new Color(.33f,.90f,1.26f),1,.79f,false);
            var mass=Stamp("M_CryoDarkChurn_V3","Churn",new Color(.031f,.057f,.104f),.96f,.93f,true);
            var lit=Stamp("M_CryoIonChurn_V3","Churn",new Color(.11f,.53f,.90f),1,.30f,false);
            var mist=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_ColdSmoke.mat");
            var arc=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_CryoLightning.mat");
            var crack=Material("M_CryoGroundFracture_V3","Lumenari/VFX/Cryo Fracture",null);
            var shard=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Materials/FrostShard.asset");
            var sphere=PrimitiveMesh(PrimitiveType.Sphere);
            var vortex=LoadOrBuild("VFX_GlacialSpear_CryoVortex_V3",root=>
                Vortex(root,sphere,core,shell,ribbon,ring,white,arc,gloss,shard));
            var charge=Revision("Charge",root=>Charge(root,sphere,shell,ribbon,white,arc));
            var beam=Revision("Beam",root=>Beam(root,core,shell,fringe,ribbon,white,ring,arc,gloss,shard));
            var impact=Revision("Impact",root=>Impact(root,vortex,gloss,white,ring,mass,lit,mist,arc,crack));
            Bind(Lab,charge,beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            Bind(LumenariArenaBuilder.ScenePath,charge,beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            AssetDatabase.SaveAssets();
        }

        private static GameObject Revision(string stage,Action<Transform> modify)
        {
            string prefix=Root+"Prefabs/VFX_GlacialSpear_"+stage;
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+"_V3.prefab");
            if(existing) return existing;
            var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefix+"_V2.prefab"));
            root.name="VFX_GlacialSpear_"+stage+"_V3";
            try
            {
                modify(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root,prefix+"_V3.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material Material(string name,string shader,Action<Material> values)
        {
            string path=Spear+"Materials/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing) return existing;
            var material=new Material(Shader.Find(shader));
            values?.Invoke(material);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static Material Energy(string name,Color tint,float opacity,float pulse,float rim,float shred,bool twoSided=false) =>
            Material(name,"Lumenari/VFX/Cinematic Cryo Energy",m=>
            {
                m.SetColor("_Tint",tint);m.SetFloat("_Opacity",opacity);
                m.SetFloat("_Pulse",pulse);m.SetFloat("_RimWeight",rim);
                m.SetFloat("_Shred",shred);m.SetFloat("_Taper",.44f);
                m.SetFloat("_Speed",twoSided?22f:16.5f);
                if(twoSided) m.SetFloat("_Cull",0);
            });

        private static Material Stamp(string name,string texture,Color tint,float intensity,float alpha,bool smoke) =>
            Material(name,smoke ? "Lumenari/VFX/Soft Cryo Vapor" : "Lumenari/VFX/Layered Ice",m=>
            {
                m.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Spear+"Textures/T_Cryo"+texture+".png"));
                m.SetTexture("_NoiseTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Textures/T_Ice_FlowNoise.png"));
                m.SetColor("_Tint",tint);m.SetFloat("_Intensity",intensity);m.SetFloat("_Opacity",alpha);
                m.SetFloat("_DstBlend",smoke?10:1);m.SetFloat("_SoftEdges",smoke?.58f:.68f);
                if(smoke) m.SetFloat("_SoftDistance",.62f);
            });

        private static Mesh Model(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Spear+"Meshes/"+name+".obj").OfType<Mesh>().Single();

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var temporary=GameObject.CreatePrimitive(type);
            var mesh=temporary.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temporary);
            return mesh;
        }

        private static void Charge(Transform root,Mesh sphere,Material shell,Material ribbon,Material flash,Material arc)
        {
            var core=root.Find("EnergyCore");
            CrystalMesh(core,"UnstableCryoShell",sphere,shell,Vector3.one*1.12f,Quaternion.identity);
            var streamers=Child(root,"OrbitingEnergyRibbons").transform;
            CrystalMesh(streamers,"Orbit East",Model("VortexRibbon"),ribbon,Vector3.one*.63f,Quaternion.identity);
            CrystalMesh(streamers,"Orbit West",Model("VortexRibbon"),ribbon,Vector3.one*.53f,Across);
            var pulse=streamers.gameObject.AddComponent<CryoVortexVfx>();
            pulse.Configure(streamers,streamers.Cast<Transform>().ToArray());
            var timing=new SerializedObject(pulse);
            timing.FindProperty("duration").floatValue=.8f;timing.ApplyModifiedPropertiesWithoutUndo();
            root.Find("CryoLightning").gameObject.SetActive(false);
            Lightning(Child(root,"ForkedChargeLightning").transform,flash,arc,4,.40f,.17f,.80f,-.12f,.17f);
            Lightning(Child(root,"ChargeCrescendo").transform,flash,arc,3,.52f,.58f,.83f,-.27f,.22f);
            Light(root,"ChargePoint",Cold,3.6f,3.6f,.82f,new AnimationCurve(
                new Keyframe(0,.03f),new Keyframe(.42f,.22f),new Keyframe(.81f,.69f),new Keyframe(1,1)));
        }

        private static void Beam(Transform root,Material core,Material shell,Material fringe,Material ribbon,
            Material white,Material wave,Material arc,Material crystal,Mesh shard)
        {
            var body=root.Find("BeamGeometry");
            var release=root.Find("ReleaseBurst");
            Set(body,"BeamCore",core);
            Set(body,"CyanEnergyShell",shell);
            Set(body,"OuterGlow",fringe);
            Set(body,"EnergyStreaks",ribbon);
            body.Find("EnergyArcs").gameObject.SetActive(false);
            CrystalMesh(body,"HelicalShear",Model("BeamRibbon"),ribbon,new Vector3(.86f,.86f,1),Quaternion.Euler(0,0,15));
            Lightning(Child(body,"ForkedBeamLightning").transform,white,arc,5,.63f,0,4.05f,-.89f,-.14f,true);
            Set(release,"ReleaseFlash",white);
            Set(release,"ReleaseRing",wave);
            var expelled=Particles(release,"ReleaseNeedles",crystal,new Vector2(.14f,.33f),new Vector2(.07f,.12f),
                new Vector2(1.4f,3.0f),9,0,White,true);
            MeshParticles(expelled,shard);Cone(expelled,54,.08f);Curves(expelled,1.05f,0);
            Light(release,"ReleasePoint",Cold,6.1f,6.6f,.23f,Spike(.09f));
            var settings=new SerializedObject(root.GetComponent<GlacialSpearBeamVfx>());
            settings.FindProperty("cinematic").boolValue=true;
            settings.FindProperty("thickness").animationCurveValue=new AnimationCurve(
                new Keyframe(0,.52f),new Keyframe(.054f,1.18f),new Keyframe(.17f,.94f),new Keyframe(1,.83f));
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Vortex(Transform root,Mesh globe,Material core,Material shell,Material ribbon,
            Material wave,Material white,Material arc,Material crystal,Mesh shard)
        {
            var shape=Child(root,"ConcentratedSphere").transform;
            shape.localPosition=Vector3.forward*.93f;
            CrystalMesh(shape,"InnerCore",globe,core,Vector3.one*.84f,Quaternion.identity);
            CrystalMesh(shape,"EnergySphere",globe,shell,Vector3.one*1.73f,Quaternion.identity);
            var east=Child(shape,"RotatingEnergyRibbons East").transform;
            var west=Child(shape,"RotatingEnergyRibbons West").transform;
            CrystalMesh(east,"TornCurl",Model("VortexRibbon"),ribbon,Vector3.one*1.48f,Across);
            CrystalMesh(west,"TornCurl",Model("VortexRibbon"),ribbon,Vector3.one*1.36f,Quaternion.Euler(104,23,49));
            var ground=Child(root,"GroundVortex").transform;
            ground.localPosition=Vector3.forward*.032f;
            Ring(ground,"InkedGroundSpiral",wave,2.68f,.45f,2,.83f,1.30f);
            Lightning(Child(shape,"CryoLightning").transform,white,arc,5,.91f,0,.46f,-.51f,.54f);
            var pulled=Particles(shape,"InwardParticles",crystal,new Vector2(.14f,.23f),new Vector2(.067f,.17f),Vector2.zero,8,22,White);
            MeshParticles(pulled,shard);
            var ps=pulled.shape;
            ps.enabled=true;ps.shapeType=ParticleSystemShapeType.Sphere;ps.radius=1.08f;ps.radiusThickness=.19f;
            var velocity=pulled.velocityOverLifetime;
            velocity.enabled=true;velocity.radial=new ParticleSystem.MinMaxCurve(-5.8f,-4.1f);
            Curves(pulled,1,0);
            Light(shape,"VortexPoint",Cold,6.6f,7.8f,.45f,new AnimationCurve(
                new Keyframe(0,.13f),new Keyframe(.35f,.39f),new Keyframe(.76f,.65f),new Keyframe(.94f,1f),new Keyframe(1,.18f)));
            root.gameObject.AddComponent<CryoVortexVfx>().Configure(shape,new[]{east,west,ground});
            Audio(root,"Contact","Travel",.24f,0,.67f,false);
            Audio(root,"Tension","Charge",.30f,.04f,1.77f,false);
        }

        private static void Impact(Transform root,GameObject vortexPrefab,Material crystal,Material flash,Material wave,Material smoke,
            Material inner,Material mist,Material arc,Material crack)
        {
            var cortex=(GameObject)PrefabUtility.InstantiatePrefab(vortexPrefab,root);
            cortex.transform.localPosition=Vector3.zero;
            var detonation=Child(root,"Detonation").transform;
            foreach(string node in new[]{"ImpactFlash","ExplosionSmoke","IonizedSmoke","IceFragments","FrozenMist",
                "Dissolution","SFX_Impact","SFX_Residual"})
                root.Find(node).SetParent(detonation,false);
            root.Find("Shockwave").gameObject.SetActive(false);
            root.Find("CryoLightning").gameObject.SetActive(false);
            Set(detonation,"ImpactFlash",flash);
            var glint=detonation.Find("ImpactFlash").GetComponent<ParticleSystem>();
            var burst=glint.main;
            burst.startSize=new ParticleSystem.MinMaxCurve(3.30f,4.12f);
            burst.startLifetime=.085f;
            Curves(glint,1.12f,0,.14f);
            glint.transform.localPosition=Vector3.forward*.70f;
            Set(detonation,"ExplosionSmoke",smoke);
            var plume=detonation.Find("ExplosionSmoke").GetComponent<ParticleSystem>();
            var main=plume.main;
            main.startSize=new ParticleSystem.MinMaxCurve(1.65f,2.62f);
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.30f,2.20f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(1.80f,3.52f);
            var turbulence=plume.noise;
            turbulence.strength=new ParticleSystem.MinMaxCurve(.42f,.91f);
            turbulence.scrollSpeed=.75f;
            Set(detonation,"IonizedSmoke",inner);
            Set(detonation,"IceFragments",crystal);
            Delay(detonation,"IceFragments",.105f);
            Set(detonation,"FrozenMist",mist);
            Delay(detonation,"FrozenMist",.14f);
            foreach(var name in new[]{"GiantIcePillars","SecondaryCrystals"})
                foreach(var renderer in root.Find(name).GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial=crystal;

            Ring(detonation,"Detonation Shockfront",wave,3.96f,.24f,1,1.02f,2.16f);
            Ring(detonation,"Surface Ice Breaker",wave,4.9f,.57f,1,.4f,2.06f,.072f);
            Ring(detonation,"Vapor Wake",mist,4.7f,.64f,1,.48f,1.90f,.13f);
            Lightning(Child(detonation,"Explosion Branches").transform,flash,arc,9,2.10f,.018f,1.17f,.21f,2.43f);
            Lightning(Child(detonation,"Fracture Sparks").transform,flash,arc,4,2.42f,.095f,.63f,.04f,.24f);
            Light(detonation,"DetonationPoint",new Color(.50f,.86f,1f),11.5f,15f,.49f,Spike(.08f));
            var eruption=root.Find("SFX_IceEruption");
            eruption.GetComponent<GlacialSpearTimedAudio>().Configure(0);
            Light(eruption,"IceEruptionPoint",Cold,9.35f,5.8f,.64f,Spike(.14f));

            CrystalMesh(root,"Ground Fractures",Model("CryoGroundFracture"),crack,Vector3.one,Quaternion.identity);
            var ground=root.Find("Ground Fractures").gameObject.AddComponent<CryoGroundFracture>();
            ground.gameObject.SetActive(false);
            detonation.gameObject.SetActive(false);
            var sequence=root.gameObject.AddComponent<CryoImpactSequence>();
            sequence.Configure(cortex.GetComponent<CryoVortexVfx>(),detonation.gameObject,ground);
            var config=new SerializedObject(root.GetComponent<GlacialSpearImpactVfx>());
            config.FindProperty("growthDuration").floatValue=.21f;
            config.FindProperty("stagger").floatValue=.017f;
            config.FindProperty("growth").animationCurveValue=new AnimationCurve(
                new Keyframe(0,0),new Keyframe(.31f,.69f),new Keyframe(.58f,.98f),new Keyframe(1,1));
            config.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Transform parent,string node,Material m) => parent.Find(node).GetComponent<Renderer>().sharedMaterial=m;
        private static void Delay(Transform parent,string name,float time)
        {
            var main=parent.Find(name).GetComponent<ParticleSystem>().main;
            main.startDelay=time;
        }

        private static AnimationCurve Spike(float attack) => new AnimationCurve(new Keyframe(0,.08f),
            new Keyframe(attack,1),new Keyframe(.31f,.46f),new Keyframe(1,0));

        private static void Light(Transform root,string name,Color color,float range,float peak,float duration,AnimationCurve envelope)
        {
            var node=Child(root,name);
            node.transform.localPosition=Vector3.forward*.4f;
            var light=node.AddComponent<Light>();
            light.type=LightType.Point;light.color=color;light.range=range;light.shadows=LightShadows.None;
            node.AddComponent<CryoLightPulse>().Configure(duration,peak,envelope);
        }

        private static void Ring(Transform root,string name,Material material,float diameter,float lifetime,int count,
            float initial,float final,float delay=0f)
        {
            var ps=Particles(root,name,material,new Vector2(lifetime,lifetime),new Vector2(diameter,diameter),Vector2.zero,count,0,White);
            var m=ps.main;
            m.startRotation=0;m.startDelay=delay;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=PrimitiveMesh(PrimitiveType.Quad);
            Curves(ps,1,1,.14f);
            var size=ps.sizeOverLifetime;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,initial),new Keyframe(.24f,Mathf.Lerp(initial,final,.62f)),new Keyframe(1,final)));
        }

        private static void Audio(Transform root,string name,string wave,float gain,float delay,float pitch,bool loop)
        {
            var audio=Child(root,"SFX_"+name).AddComponent<AudioSource>();
            audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Spear+"Audio/SFX_GlacialSpear_"+wave+".wav");
            audio.volume=gain;audio.pitch=pitch;audio.spatialBlend=1;audio.minDistance=2;audio.maxDistance=38;
            audio.dopplerLevel=0;audio.loop=loop;audio.playOnAwake=false;
            audio.gameObject.AddComponent<GlacialSpearTimedAudio>().Configure(delay,pitch);
        }

        private static void Lightning(Transform parent,Material white,Material cyan,int count,float radius,float start,float end,
            float z0,float z1,bool elongated=false)
        {
            var random=new System.Random(7215);
            for(int n=0;n<count;n++)
            {
                float axis=n*2.39996f;
                var normal=new Vector3(Mathf.Cos(axis),Mathf.Sin(axis),0);
                var side=new Vector3(-normal.y,normal.x,0);
                var points=new Vector3[7];
                for(int i=0;i<points.Length;i++)
                {
                    float along=i/6f;
                    points[i]=normal*(radius*(.40f+(float)random.NextDouble()*.58f))+
                        side*(radius*(i%2==0 ? .34f : -.29f)*(float)random.NextDouble())+
                        Vector3.forward*Mathf.Lerp(z0,z1,along);
                }
                var line=Child(parent,"Fork "+(n+1));
                Stroke(line,white,cyan,points,elongated?.029f:radius*.061f,start+n*.017f,end,.57f);
                var branch=new[]{points[2],points[3]+side*radius*.36f,points[4]+side*radius*.57f,points[5]+side*radius*.63f};
                if(n%3!=2)
                    Stroke(Child(line.transform,"Secondary fork"),white,cyan,branch,elongated?.013f:radius*.026f,
                        start+.035f,end*.96f,.51f);
            }
        }

        private static void Stroke(GameObject node,Material white,Material cyan,Vector3[] points,float width,
            float start,float end,float duty)
        {
            var line=Line(node,white,points,width,White);
            var halo=Line(Child(node.transform,"Cyan halo"),cyan,points,width*2.65f,Cold*.60f);
            var spark=node.AddComponent<GlacialSpearArcVfx>();
            spark.Configure(start,end,duty);
            spark.ConfigureCinematic(halo);
        }

        private static LineRenderer Line(GameObject node,Material material,Vector3[] points,float width,Color color)
        {
            var line=node.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);
            line.sharedMaterial=material;line.widthMultiplier=width;
            line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.16f,1),
                new Keyframe(.47f,.52f),new Keyframe(.69f,.79f),new Keyframe(1,0));
            line.startColor=color;line.endColor=Cold;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            return line;
        }

        private static void Bind(string path,GameObject charge,GlacialSpearBeamVfx beam,GlacialSpearImpactVfx impact)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var fx=player.GetComponent<GlacialSpearVfx>();
            if(!player.TryGetComponent<CryoSubjectGlow>(out _))
                player.gameObject.AddComponent<CryoSubjectGlow>();
            fx.ConfigureCinematic(charge,beam,impact);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save "+path);
        }
    }
}
