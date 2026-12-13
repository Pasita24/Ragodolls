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
    internal static class LumenariGlacialSpearVfxBuilder
    {
        private const string Root=LumenariGameplayBuilder.Root+"/VFX/";
        private const string Spear=Root+"GlacialSpear/";
        private static readonly Color WhiteIce=new Color(.9f,.98f,1f);
        private static readonly Color Cyan=new Color(.28f,.88f,1f);
        private static readonly Color Pale=new Color(.66f,.86f,.96f);

        [MenuItem("Lumenari/Build Frozen Spear VFX")]
        public static void Build()
        {
            var frost=Material("M_VFX_CryoCrystal","Lumenari/VFX/Cryo Crystal",null);
            var core=Beam("M_VFX_SpearCore",new Color(.86f,1.12f,1.32f),.98f,.18f,.06f);
            var shell=Beam("M_VFX_SpearShell",new Color(.07f,.64f,.91f),.78f,.88f,.83f);
            var halo=Beam("M_VFX_SpearHalo",new Color(.07f,.30f,.72f),.13f,.46f,.92f);
            var streak=Beam("M_VFX_SpearStreak",new Color(.12f,.76f,1.15f),.73f,.48f,0f);
            var electric=Layer("M_VFX_CryoLightning","Falloff",Cyan,2.25f,.94f);
            bool newSmoke=!AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_CryoExplosionSmoke.mat");
            var smoke=Layer("M_VFX_CryoExplosionSmoke","ColdVapor",new Color(.034f,.055f,.09f),.95f,.96f,true);
            if (newSmoke)
            {
                smoke.SetFloat("_SoftEdges",.44f);
                smoke.SetFloat("_Dissolve",.035f);
                EditorUtility.SetDirty(smoke);
            }
            var inner=Layer("M_VFX_CryoIonVapor","ColdVapor",new Color(.12f,.61f,.89f),1.15f,.25f);
            var fog=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_ColdSmoke.mat");
            var glint=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_IceGlint.mat");
            var ring=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_IceWave.mat");
            var glow=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_VFX_AdditiveGlow.mat");
            var shard=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Materials/FrostShard.asset");
            var charge=LoadOrBuild("VFX_GlacialSpear_Charge_V2",root=>Charge(root,shard,frost,glow,glint,ring,fog,electric));
            var beam=LoadOrBuild("VFX_GlacialSpear_Beam_V2",root=>Travel(root,core,shell,halo,streak,electric,glint,ring,fog));
            var impact=LoadOrBuild("VFX_GlacialSpear_Impact_V2",root=>Impact(root,shard,frost,glint,ring,smoke,inner,electric,fog));
            Bind(Lab,charge,beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            Bind(LumenariArenaBuilder.ScenePath,charge,beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            AssetDatabase.SaveAssets();
        }

        private static Material Material(string name,string shaderName,Action<Material> setup)
        {
            string path=Spear+"Materials/"+name+".mat";
            var found=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (found)
                return found;
            var shader=Shader.Find(shaderName);
            if (!shader)
                throw new InvalidOperationException("Missing shader "+shaderName);
            var material=new Material(shader);
            setup?.Invoke(material);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static Material Beam(string name,Color tint,float opacity,float pulse,float rim) =>
            Material(name,"Lumenari/VFX/Frozen Beam",m=>
            {
                m.SetColor("_Tint",tint);
                m.SetFloat("_Opacity",opacity);
                m.SetFloat("_Pulse",pulse);
                m.SetFloat("_RimWeight",rim);
            });

        private static Mesh Mesh(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Spear+"Meshes/"+name+".obj").OfType<Mesh>().Single();

        private static void Audio(Transform parent,string stage,float gain,float min,float reach,float delay=0f,bool loop=false)
        {
            var child=Child(parent,"SFX_"+stage);
            var source=child.AddComponent<AudioSource>();
            source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Spear+"Audio/SFX_GlacialSpear_"+stage+".wav");
            source.volume=gain;
            source.spatialBlend=1f;
            source.minDistance=min;
            source.maxDistance=reach;
            source.rolloffMode=AudioRolloffMode.Logarithmic;
            source.dopplerLevel=.25f;
            source.priority=stage=="Impact" || stage=="Release" ? 70 : 108;
            source.loop=loop;
            source.playOnAwake=false;
            child.AddComponent<GlacialSpearTimedAudio>().Configure(delay);
        }

        private static void Delay(ParticleSystem particles,float seconds)
        {
            var main=particles.main;
            main.startDelay=seconds;
        }

        private static ParticleSystem Cloud(Transform root,string name,Material material,Vector2 lifetime,
            Vector2 size,Vector2 speed,int count,Color tint,float delay)
        {
            var cloud=Particles(root,name,material,lifetime,size,speed,count,0,tint,true);
            Cone(cloud,69f,.23f);
            var noise=cloud.noise;
            noise.enabled=true;
            noise.strength=.53f;
            noise.frequency=1.4f;
            noise.scrollSpeed=.34f;
            noise.quality=ParticleSystemNoiseQuality.Low;
            Delay(cloud,delay);
            Curves(cloud,1.04f,2.05f,.50f);
            return cloud;
        }

        private static void Charge(Transform root,Mesh shard,Material ice,Material glow,Material glint,
            Material rings,Material vapor,Material electric)
        {
            var core=Child(root,"EnergyCore");
            core.transform.localScale=Vector3.one*.41f;
            var aura=Particles(core.transform,"WhiteCore",glow,new Vector2(.08f,.125f),new Vector2(.74f,.98f),Vector2.zero,2,25,WhiteIce);
            Curves(aura,1.2f,.78f);
            var center=Particles(core.transform,"CoreStar",glint,new Vector2(.10f,.17f),new Vector2(.47f,.59f),Vector2.zero,1,15,WhiteIce);
            Curves(center,1.3f,.55f);

            var shards=Particles(root,"CrystalFormation",ice,new Vector2(.19f,.34f),new Vector2(.055f,.12f),Vector2.zero,4,24,WhiteIce);
            MeshParticles(shards,shard);
            Pull(shards,.47f,-2f);
            var inward=Particles(root,"InwardEnergy",glint,new Vector2(.14f,.24f),new Vector2(.042f,.095f),Vector2.zero,6,37,Cyan);
            Pull(inward,.58f,-2.5f);
            var capture=Particles(root,"EnergyRings",rings,new Vector2(.15f,.21f),new Vector2(.7f,.9f),Vector2.zero,1,8,Cyan);
            var size=capture.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1.5f),new Keyframe(.55f,.92f),new Keyframe(1,.20f)));
            Arcs(Child(root,"CryoLightning").transform,electric,3,.39f,.28f,.88f,-.2f,.2f);
            var steam=Particles(root,"ColdVapor",vapor,new Vector2(.18f,.36f),new Vector2(.19f,.33f),new Vector2(.08f,.22f),2,12,Pale);
            Curves(steam,1.02f,1.61f);
            Audio(root,"Charge",.38f,2f,23f);
        }

        private static void Pull(ParticleSystem swirls,float radius,float acceleration)
        {
            var shape=swirls.shape;
            shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Sphere;
            shape.radius=radius;
            shape.radiusThickness=.23f;
            var velocity=swirls.velocityOverLifetime;
            velocity.enabled=true;
            velocity.radial=new ParticleSystem.MinMaxCurve(acceleration,acceleration*.73f);
            Curves(swirls,1.18f,.06f);
        }

        private static void Travel(Transform root,Material core,Material shell,Material halo,Material streak,
            Material electric,Material glint,Material rings,Material fog)
        {
            var body=Child(root,"BeamGeometry").transform;
            var center=Mesh("BeamCore");
            var sheath=Mesh("CyanEnergyShell");
            CrystalMesh(body,"BeamCore",center,core,new Vector3(.63f,.63f,1),Quaternion.identity);
            CrystalMesh(body,"CyanEnergyShell",sheath,shell,new Vector3(.63f,.63f,1),Quaternion.identity);
            CrystalMesh(body,"OuterGlow",sheath,halo,new Vector3(.95f,.95f,1),Quaternion.identity);
            CrystalMesh(body,"EnergyStreaks",Mesh("EnergyStreaks"),streak,new Vector3(.64f,.64f,1),Quaternion.identity);
            Arcs(Child(body,"EnergyArcs").transform,electric,4,.68f,0,4.05f,-.91f,-.12f,true);
            var release=Child(root,"ReleaseBurst").transform;
            var spark=Particles(release,"ReleaseFlash",glint,new Vector2(.08f,.125f),new Vector2(1.0f,1.5f),Vector2.zero,1,0,WhiteIce);
            Curves(spark,1.32f,.17f,.19f);
            Ring(release,"ReleaseRing",rings,.92f,.29f);
            Cloud(release,"ReleaseVapor",fog,new Vector2(.26f,.55f),new Vector2(.18f,.38f),new Vector2(.4f,1.5f),6,Pale,0);
            Audio(release,"Release",.62f,2.7f,41f);
            Audio(root,"Travel",.25f,1.5f,27f,0f,true);
            root.gameObject.AddComponent<GlacialSpearBeamVfx>().Configure(body,release);
        }

        private static void Impact(Transform root,Mesh shard,Material crystal,Material glint,Material ring,
            Material smoke,Material inner,Material electric,Material frost)
        {
            var flash=Particles(root,"ImpactFlash",glint,new Vector2(.072f,.113f),new Vector2(1.8f,2.7f),
                Vector2.zero,1,0,WhiteIce);
            Curves(flash,1.24f,.14f,.14f);
            Ring(root,"Shockwave",ring,2.82f,.42f);
            var mainSmoke=Cloud(root,"ExplosionSmoke",smoke,new Vector2(.91f,1.78f),new Vector2(1.17f,1.98f),
                new Vector2(.85f,2.06f),19,Color.white,0);
            SmokeMass(mainSmoke);
            Cloud(root,"IonizedSmoke",inner,new Vector2(.30f,.71f),new Vector2(.69f,1.15f),new Vector2(.36f,1.31f),
                7,Cyan,.09f);
            Arcs(Child(root,"CryoLightning").transform,electric,9,1.7f,.08f,1.3f,.05f,1.58f);

            var primary=Child(root,"GiantIcePillars").transform;
            var small=Child(root,"SecondaryCrystals").transform;
            AddPillars(primary,crystal,9,true);
            AddPillars(small,crystal,12,false);
            var pieces=Particles(root,"IceFragments",crystal,new Vector2(.43f,1.12f),new Vector2(.105f,.30f),new Vector2(1.8f,4.6f),
                19,0,WhiteIce,true);
            MeshParticles(pieces,shard);
            Cone(pieces,67,.27f);
            Delay(pieces,.18f);
            var g=pieces.main;
            g.gravityModifier=.47f;
            var spin=pieces.rotationOverLifetime;
            spin.enabled=true;
            spin.z=new ParticleSystem.MinMaxCurve(-6f,6f);
            Curves(pieces,1.13f,.01f,.60f);
            Cloud(root,"FrozenMist",frost,new Vector2(1.3f,2.82f),new Vector2(.48f,1.1f),new Vector2(.21f,.59f),
                10,Pale,.10f);
            var melt=Particles(root,"Dissolution",ring,new Vector2(.31f,.55f),new Vector2(.065f,.135f),new Vector2(.39f,1.15f),
                7,0,Cyan,true);
            Cone(melt,66,.52f);
            Delay(melt,2.02f);
            Curves(melt,1,.04f,.38f);
            Audio(root,"Impact",.65f,3.0f,46f);
            Audio(root,"IceEruption",.51f,2.7f,39f,.19f);
            Audio(root,"Residual",.31f,2.2f,27f,1.88f);
            var eruption=root.Find("SFX_IceEruption").gameObject;
            eruption.SetActive(false);
            root.gameObject.AddComponent<GlacialSpearImpactVfx>().Configure(primary,small,eruption,pieces.gameObject);
        }

        private static void SmokeMass(ParticleSystem smoke)
        {
            var tint=smoke.colorOverLifetime;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.84f,0),new GradientAlphaKey(1f,.14f),
                    new GradientAlphaKey(.64f,.43f),new GradientAlphaKey(0f,1)});
            tint.color=gradient;
        }

        private static void AddPillars(Transform group,Material ice,int count,bool giant)
        {
            var rng=new System.Random(giant ? 743 : 962);
            for (int i=0;i<count;i++)
            {
                float angle=i*2.3999632f;
                float radius=giant ? (i==0 ? .20f : .85f + i*.19f) : 1.50f+i*.11f;
                float height=giant ? (i<2 ? 5.52f-i*.52f : 2.9f+(float)rng.NextDouble()*1.35f) :
                    .68f+(float)rng.NextDouble()*1.18f;
                float girth=giant ? 1.10f-(i*.045f) : .36f+(float)rng.NextDouble()*.28f;
                var local=new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,0);
                string name=$"CryoPillar_{i%6+1:00}";
                CrystalMesh(group,(giant ? "Pillar " : "Shard ")+(i+1),Mesh(name),ice,new Vector3(girth,height,girth*.82f),
                    Quaternion.Euler(-7*Mathf.Sin(angle),i*73f,11*Mathf.Cos(angle)));
                group.GetChild(i).localPosition=local;
            }
        }

        private static void Ring(Transform root,string name,Material material,float diameter,float seconds)
        {
            var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
            var mesh=plane.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(plane);
            var ring=Particles(root,name,material,new Vector2(seconds,seconds),new Vector2(diameter,diameter),
                Vector2.zero,1,0,Cyan);
            var m=ring.main;
            m.startRotation=0;
            var renderer=ring.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=mesh;
            Curves(ring,.50f,1.7f,.20f);
        }

        private static void Arcs(Transform parent,Material electric,int count,float radius,float starts,float ends,
            float near,float far,bool longitudinal=false)
        {
            var rng=new System.Random(799);
            for (int n=0;n<count;n++)
            {
                float theta=n*2.4f;
                var radial=new Vector3(Mathf.Cos(theta),Mathf.Sin(theta),0);
                var side=new Vector3(-radial.y,radial.x,0);
                Vector3 Point(int i) => radial*(radius*(.48f+(float)rng.NextDouble()*.52f)) +
                    side*(i%2==0 ? radius*.25f : -radius*.19f) + Vector3.forward*Mathf.Lerp(near,far,i/4f);
                var points=Enumerable.Range(0,5).Select(Point).ToArray();
                var node=Child(parent,"Arc "+(n+1));
                Line(node,electric,points,longitudinal ? .055f : radius*.064f,starts+n*.018f,ends,.56f);
                if (n%2==0)
                    Line(Child(node.transform,"Branch"),electric,new[]{points[2],points[2]+side*radius*.33f,
                        points[3]+side*radius*.60f},longitudinal ? .026f : radius*.036f,starts+.04f,ends*.87f,.47f);
            }
        }

        private static void Line(GameObject node,Material material,Vector3[] points,float width,float starts,float ends,float duty)
        {
            var line=node.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.positionCount=points.Length;
            line.SetPositions(points);
            line.sharedMaterial=material;
            line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.29f,1),new Keyframe(.78f,.59f),new Keyframe(1,0));
            line.widthMultiplier=width;
            line.startColor=WhiteIce;
            line.endColor=Cyan;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            node.AddComponent<GlacialSpearArcVfx>().Configure(starts,ends,duty);
        }

        private static void Bind(string path,GameObject charge,GlacialSpearBeamVfx beam,GlacialSpearImpactVfx impact)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            if (player.TryGetComponent<GlacialSpearVfx>(out _))
                return;

            player.gameObject.AddComponent<GlacialSpearVfx>().Configure(charge,beam,impact);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Cannot save "+path);
        }
    }
}
