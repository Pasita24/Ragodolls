using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariIceBoltVfxBuilder
    {
        private const string Root = LumenariGameplayBuilder.Root;
        private const string Fx = Root + "/VFX/";
        internal const string Lab = Root + "/Scenes/Lumenari_VFXLab.unity";
        private static readonly Color Core = new Color(.90f,.98f,1f);
        private static readonly Color Ice = new Color(.57f,.85f,.95f);
        private static readonly Color Deep = new Color(.28f,.50f,.71f);
        private static readonly Color Vapor = new Color(.71f,.79f,.86f);

        [MenuItem("Lumenari/Build Ice Bolt VFX Lab")]
        public static void Build()
        {
            var shard = AssetDatabase.LoadAssetAtPath<Mesh>(Fx + "Materials/FrostShard.asset");
            var crystal = Crystal();
            var glow = Layer("M_VFX_AdditiveGlow","Falloff",Ice,1.25f,.74f);
            var trail = Layer("M_VFX_EnergyTrail","Stretch",new Color(.55f,.88f,1),1.42f,.86f);
            var vapor = Layer("M_VFX_ColdSmoke","ColdVapor",Vapor,1f,.54f,true);
            var glint = Layer("M_VFX_IceGlint","Glint",Core,1.55f,.94f);
            var wave = Layer("M_VFX_IceWave","Ring",Ice,1.30f,.72f);
            var formation = LoadOrBuild("VFX_IceBolt_Charge_V2", root => Charge(root,shard,crystal,glow,glint));
            var travel = LoadOrBuild("VFX_IceBolt_Travel_V2", root => Travel(root,shard,crystal,glow,trail,vapor,glint));
            var impact = LoadOrBuild("VFX_IceBolt_Impact_V2", root => Impact(root,shard,crystal,glint,wave,vapor,glow));
            Bind(Lab,formation,travel.GetComponent<IceBoltTravelVfx>(),impact,true);
            Bind(LumenariArenaBuilder.ScenePath,formation,travel.GetComponent<IceBoltTravelVfx>(),impact,false);
            AssetDatabase.SaveAssets();
        }

        private static Material Crystal()
        {
            string path=Fx+"Materials/M_VFX_IceCrystal.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            material=new Material(AssetDatabase.LoadAssetAtPath<Material>(Fx+"Materials/M_FrostCrystal.mat"));
            material.SetColor("_BaseColor",Ice);
            material.SetColor("_HighlightColor",Core);
            material.SetColor("_ShadowColor",Deep * .64f);
            material.SetColor("_RimColor",Ice);
            material.SetColor("_EmissionColor",new Color(.26f,.62f,.82f));
            material.SetFloat("_Emission",.15f);
            material.SetFloat("_Rim",.17f);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        internal static Material Layer(string name,string map,Color tint,float intensity,float opacity,bool alpha=false)
        {
            string path=Fx+"Materials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            material=new Material(Shader.Find("Lumenari/VFX/Layered Ice"));
            material.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Fx+"Textures/T_Ice_"+map+".png"));
            material.SetTexture("_NoiseTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Fx+"Textures/T_Ice_FlowNoise.png"));
            material.SetColor("_Tint",tint);
            material.SetFloat("_DstBlend",alpha ? 10 : 1);
            material.SetFloat("_Intensity",intensity);
            material.SetFloat("_Opacity",opacity);
            material.SetFloat("_SoftEdges",alpha ? .88f : .55f);
            material.SetFloat("_Dissolve",alpha ? .15f : 0f);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        internal static GameObject LoadOrBuild(string name,Action<Transform> layout)
        {
            string path=Fx+"Prefabs/"+name+".prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
                return existing;
            var root=new GameObject(name);
            try
            {
                layout(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static GameObject Child(Transform root,string name)
        {
            var node=new GameObject(name);
            node.transform.SetParent(root,false);
            return node;
        }

        internal static void CrystalMesh(Transform root,string name,Mesh mesh,Material material,Vector3 scale,Quaternion rotation)
        {
            var shape=Child(root,name);
            shape.transform.localScale=scale;
            shape.transform.localRotation=rotation;
            shape.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=shape.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        internal static ParticleSystem Particles(Transform root,string name,Material material,Vector2 lifetime,
            Vector2 size,Vector2 speed,int count,float rate,Color color,bool world=false)
        {
            var particles=Child(root,name).AddComponent<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;
            main.duration=.31f;
            main.loop=rate>0;
            main.playOnAwake=true;
            main.maxParticles=Mathf.Max(6,count+Mathf.CeilToInt(rate*lifetime.y)+2);
            main.startLifetime=new ParticleSystem.MinMaxCurve(lifetime.x,lifetime.y);
            main.startSize=new ParticleSystem.MinMaxCurve(size.x,size.y);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed.x,speed.y);
            main.simulationSpace=world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            main.startColor=color;
            var shape=particles.shape;
            shape.enabled=false;
            var emission=particles.emission;
            emission.rateOverTime=rate;
            emission.SetBursts(count>0 ? new[] {new ParticleSystem.Burst(0,(short)count)} : Array.Empty<ParticleSystem.Burst>());
            var renderer=particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sortMode=ParticleSystemSortMode.Distance;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
            return particles;
        }

        internal static void Curves(ParticleSystem particles,float peak,float end,float fadeStart=.24f)
        {
            var size=particles.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.53f),new Keyframe(.17f,peak),new Keyframe(1,end)));
            var tint=particles.colorOverLifetime;
            tint.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.68f,.80f,.96f),1)},
                new[] {new GradientAlphaKey(.28f,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.70f,fadeStart),new GradientAlphaKey(0,1)});
            tint.color=gradient;
        }

        internal static void MeshParticles(ParticleSystem particles,Mesh mesh)
        {
            var main=particles.main;
            main.startRotation3D=true;
            main.startRotationX=new ParticleSystem.MinMaxCurve(-2.7f,2.7f);
            main.startRotationY=new ParticleSystem.MinMaxCurve(-2.7f,2.7f);
            var renderer=particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=mesh;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
        }

        private static void Charge(Transform root,Mesh shard,Material crystal,Material glow,Material glint)
        {
            CrystalMesh(root,"CrystalFormation",shard,crystal,new Vector3(.24f,.205f,.24f),Quaternion.Euler(18,12,17));
            var inward=Particles(root,"InwardParticles",glint,new Vector2(.10f,.145f),new Vector2(.027f,.063f),
                Vector2.zero,6,32,Ice);
            var shell=inward.shape;
            shell.enabled=true;
            shell.shapeType=ParticleSystemShapeType.Sphere;
            shell.radius=.30f;
            shell.radiusThickness=.16f;
            var velocity=inward.velocityOverLifetime;
            velocity.enabled=true;
            velocity.radial=new ParticleSystem.MinMaxCurve(-2.4f,-1.85f);
            Curves(inward,1,.16f);
            var aura=Particles(root,"ChargeGlow",glow,new Vector2(.14f,.18f),new Vector2(.33f,.38f),Vector2.zero,1,11,Core);
            Curves(aura,1,.32f,.21f);
        }

        private static void Travel(Transform root,Mesh shard,Material crystal,Material glow,Material trail,Material vapor,Material glint)
        {
            CrystalMesh(root,"CrystalCore",shard,crystal,new Vector3(.24f,.30f,.24f),Quaternion.Euler(90,0,0));
            var point=Particles(root,"Glow",glow,new Vector2(.055f,.067f),new Vector2(.30f,.38f),Vector2.zero,1,23,Ice);
            Curves(point,1,.7f);
            var flash=Particles(root,"ReleaseGlint",glint,new Vector2(.062f,.083f),new Vector2(.42f,.49f),Vector2.zero,1,0,Core,true);
            Curves(flash,1,.42f,.19f);

            var ribbon=Child(root,"EnergyTrail").AddComponent<TrailRenderer>();
            ribbon.sharedMaterial=trail;
            ribbon.time=.092f;
            ribbon.minVertexDistance=.075f;
            ribbon.widthMultiplier=.205f;
            ribbon.widthCurve=new AnimationCurve(new Keyframe(0,1),new Keyframe(.37f,.62f),new Keyframe(1,0));
            var gradient=new Gradient();
            gradient.SetKeys(new[] {new GradientColorKey(Core,0),new GradientColorKey(Ice,.26f),new GradientColorKey(Deep,1)},
                new[] {new GradientAlphaKey(1,0),new GradientAlphaKey(.75f,.28f),new GradientAlphaKey(0,1)});
            ribbon.colorGradient=gradient;
            ribbon.textureMode=LineTextureMode.Stretch;
            ribbon.numCapVertices=2;
            ribbon.shadowCastingMode=ShadowCastingMode.Off;
            ribbon.receiveShadows=false;

            var smoke=Particles(root,"ColdSmoke",vapor,new Vector2(.26f,.49f),new Vector2(.13f,.245f),
                new Vector2(.05f,.18f),1,19,Vapor,true);
            smoke.transform.localPosition=Vector3.back*.16f;
            var noise=smoke.noise;
            noise.enabled=true;
            noise.strength=.25f;
            noise.frequency=1.85f;
            noise.quality=ParticleSystemNoiseQuality.Low;
            Curves(smoke,.92f,1.65f);
            var shards=Particles(root,"IceShards",crystal,new Vector2(.14f,.27f),new Vector2(.047f,.103f),
                new Vector2(.18f,.66f),1,14,Ice,true);
            Cone(shards,43f,.055f);
            MeshParticles(shards,shard);
            Curves(shards,.85f,0);
            root.gameObject.AddComponent<IceBoltTravelVfx>().Configure(new[] { ribbon.transform,flash.transform,smoke.transform,shards.transform });
        }

        private static void Impact(Transform root,Mesh shard,Material crystal,Material glint,Material wave,Material vapor,Material glow)
        {
            var flash=Particles(root,"ImpactFlash",glint,new Vector2(.054f,.083f),new Vector2(.49f,.66f),
                Vector2.zero,1,0,Core);
            Curves(flash,1.17f,0,.20f);
            var fragments=Particles(root,"CrystalBurst",crystal,new Vector2(.25f,.54f),new Vector2(.07f,.18f),
                new Vector2(1.25f,3.25f),11,0,Ice,true);
            Cone(fragments,49,.08f);
            MeshParticles(fragments,shard);
            var main=fragments.main;
            main.gravityModifier=.36f;
            var spin=fragments.rotationOverLifetime;
            spin.enabled=true;
            spin.z=new ParticleSystem.MinMaxCurve(-5.4f,5.4f);
            Curves(fragments,1.06f,0,.65f);

            var ring=Particles(root,"SmallShockwave",wave,new Vector2(.175f,.245f),new Vector2(.8f,.95f),
                Vector2.zero,1,0,Ice);
            // A local XY quad follows the actual surface normal instead of facing the view.
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            var plane=quad.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(quad);
            var ringMain=ring.main;
            ringMain.startRotation=0;
            var waveRenderer=ring.GetComponent<ParticleSystemRenderer>();
            waveRenderer.renderMode=ParticleSystemRenderMode.Mesh;
            waveRenderer.mesh=plane;
            Curves(ring,.63f,1.66f,.16f);

            var smoke=Particles(root,"ColdSmoke",vapor,new Vector2(.52f,.92f),new Vector2(.25f,.42f),
                new Vector2(.23f,.70f),6,0,Vapor,true);
            Cone(smoke,62,.08f);
            var air=smoke.noise;
            air.enabled=true;
            air.strength=.37f;
            air.frequency=1.65f;
            air.quality=ParticleSystemNoiseQuality.Low;
            Curves(smoke,1.03f,2.12f);
            var motes=Particles(root,"ResidualParticles",glow,new Vector2(.31f,.66f),new Vector2(.038f,.080f),
                new Vector2(.49f,1.48f),9,0,Ice,true);
            Cone(motes,60,.06f);
            Curves(motes,.84f,0,.35f);
        }

        internal static void Cone(ParticleSystem particles,float angle,float radius)
        {
            var shape=particles.shape;
            shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=angle;
            shape.radius=radius;
        }

        private static void Bind(string path,GameObject charge,IceBoltTravelVfx travel,GameObject impact,bool laboratory)
        {
            bool create=laboratory && !System.IO.File.Exists(path);
            if (create)
            {
                var source=EditorSceneManager.OpenScene(LumenariCharacterPolishBuilder.Lab);
                if (!EditorSceneManager.SaveScene(source,path,true))
                    throw new InvalidOperationException("Could not create VFX Lab.");
            }
            var scene=EditorSceneManager.OpenScene(path);
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            if (player.TryGetComponent<IceBoltVfx>(out _))
                return;

            player.gameObject.AddComponent<IceBoltVfx>().Configure(charge,travel,impact);
            if (create)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Combat/Targets/PF_LumenariTrainingTarget.prefab");
                var used=new RagdollTarget[3];
                var origin=player.transform.position;
                for (int i=0; i<used.Length; i++)
                {
                    var target=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    target.name="Ice Bolt Target "+(i+1);
                    target.transform.position=new Vector3(origin.x+(i-1)*2.15f,0,origin.z+5.25f);
                    used[i]=target.GetComponent<RagdollTarget>();
                }
                var combat=new SerializedObject(player.GetComponent<LumenariCombat>());
                var targets=combat.FindProperty("targets");
                targets.arraySize=used.Length;
                for(int i=0;i<used.Length;i++)
                    targets.GetArrayElementAtIndex(i).objectReferenceValue=used[i];
                combat.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save "+path);
        }
    }
}
