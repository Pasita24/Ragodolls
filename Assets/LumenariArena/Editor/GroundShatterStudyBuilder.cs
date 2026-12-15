using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using LumenariArena.VisualDevelopment;
using Object=UnityEngine.Object;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class GroundShatterStudyBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/";
        private const string VD=Root+"VisualDevelopment/";
        private const string Spear=Root+"GlacialSpear/";
        private const string Arena="Assets/LumenariArena/Scenes/Lumenari_Arena.unity";
        public const string ImpactName="VFX_GlacialSpear_Impact_R2E";
        private static T Asset<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static GameObject Prefab(string name) => Asset<GameObject>(Root+"Prefabs/"+name+".prefab");
        public static GlacialSpearImpactVfx Impact => Prefab(ImpactName).GetComponent<GlacialSpearImpactVfx>();

        public static void Build()
        {
            var original=Asset<Material>(VD+"Materials/M_VD_SemiRealisticIce.mat");
            var ice=new Material(Shader.Find("Lumenari/Visual Development/Stylized Cryo Ice"));
            ice.CopyPropertiesFromMaterial(original);
            ice.SetFloat("_BandStrength",.69f);
            ice.SetFloat("_BandWidth",.081f);
            ice.SetFloat("_FresnelIntensity",.41f);
            ice=SaveMaterial("M_VFX_StylizedCryoIce",ice);
            var rock=Stone("M_VFX_StylizedGroundDebris",0,.84f);
            var frost=Stone("M_VFX_FrozenGroundDebris",.38f,.63f);
            const string profilePath=Spear+"GroundShatter_Radial.asset";
            var profile=Asset<GroundShatterProfile>(profilePath);
            if(!profile)
            {
                profile=ScriptableObject.CreateInstance<GroundShatterProfile>();
                AssetDatabase.CreateAsset(profile,profilePath);
            }
            var shatter=NewPrefab(Root,"VFX_GroundShatter_Radial",root=>
            {
                var slabs=new MeshFilter[4];
                for(int i=0;i<slabs.Length;i++)
                {
                    Transform slab=Panel(root,"Terrain slab "+(i+1),Mesh(Spear,$"Ground_Slab_{i+1:00}"),
                        i%2==0?frost:rock,Vector3.zero,Quaternion.identity,Vector3.one);
                    slabs[i]=slab.GetComponent<MeshFilter>();
                    slab.gameObject.SetActive(false);
                }
                ParticleSystem ordinary=ParticleDebris(root,"Radial stone",rock,"Debris",5,3);
                ParticleSystem frozen=ParticleDebris(root,"Frozen ballistic chips",frost,"Debris",8,2);
                ParticleSystem micro=ParticleDebris(root,"Micro debris",rock,"Chip",10,3);
                var sound=Node(root,"Spatial stone crack").gameObject.AddComponent<AudioSource>();
                sound.clip=Asset<AudioClip>(Spear+"Audio/SFX_CryoGroundShatter.wav");
                sound.playOnAwake=false;sound.spatialBlend=1;sound.minDistance=2.4f;sound.maxDistance=21;
                sound.rolloffMode=AudioRolloffMode.Linear;sound.volume=.59f;sound.priority=120;
                var approved=Asset<GameObject>(VD+"Prefabs/VFX_Study_FrozenVapor_V3.prefab");
                Transform dust=Clone(approved.transform.GetChild(0),root);
                dust.name="Shared landing vapor";
                dust.localPosition=new Vector3(-.44f,.23f,.37f);
                var effect=dust.GetComponent<ParticleSystem>();
                var smoke=effect.main;
                smoke.loop=false;smoke.playOnAwake=false;smoke.startLifetime=.83f;
                smoke.startSizeX=new ParticleSystem.MinMaxCurve(.94f,1.31f);
                smoke.startSizeY=new ParticleSystem.MinMaxCurve(.44f,.74f);
                smoke.startColor=new Color(.86f,.92f,.98f,.60f);
                smoke.maxParticles=2;
                var spawn=effect.emission;
                spawn.SetBursts(new[]{new ParticleSystem.Burst(.51f,2)});
                root.gameObject.AddComponent<GroundShatterVfx>().Configure(profile,slabs,ordinary,frozen,micro,sound,effect);
            });

            var edited=Object.Instantiate(Prefab(CryoDetonationStudyBuilder.Impact));
            edited.name=ImpactName;
            try
            {
                edited.GetComponent<CryoImpactSequence>().ConfigureGroundShatter(shatter.GetComponent<GroundShatterVfx>());
                foreach(var group in new[]{"GiantIcePillars","SecondaryCrystals"})
                    foreach(var renderer in edited.transform.Find(group).GetComponentsInChildren<MeshRenderer>(true))
                        renderer.sharedMaterial=ice;
                foreach(var renderer in edited.transform.Find("Ground Fractures").GetComponentsInChildren<MeshRenderer>(true))
                {
                    bool seams=renderer.name=="Selective cyan seams";
                    var fresh=new Material(Shader.Find("Lumenari/VFX/Stylized Ground Fracture"));
                    fresh.CopyPropertiesFromMaterial(renderer.sharedMaterial);
                    fresh.SetFloat("_Frost",seams?.52f:.23f);
                    renderer.sharedMaterial=SaveMaterial(seams?"M_VFX_StylizedFrostSeams":"M_VFX_StylizedGroundFracture",fresh);
                }
                Mix(edited);
                PrefabUtility.SaveAsPrefabAsset(edited,Root+"Prefabs/"+ImpactName+".prefab");
            }
            finally {Object.DestroyImmediate(edited);}
            BindStation(shatter.GetComponent<GroundShatterVfx>(),original,ice);
            Bind(CombatScene);
            AssetDatabase.SaveAssets();
        }

        public static void BindArena() { Bind(Arena,true); AssetDatabase.SaveAssets(); }

        private static void Bind(string path,bool includeDetonation=false)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var fx=Object.FindAnyObjectByType<GlacialSpearVfx>();
            if(includeDetonation)
            {
                fx.ConfigureAnimeStudy(Prefab("VFX_GlacialSpear_Charge_V4"),Prefab("VFX_GlacialSpear_Beam_V4").GetComponent<GlacialSpearBeamVfx>());
                fx.ConfigureVortexStudy(Prefab(CryoVortexStudyBuilder.BeamName).GetComponent<GlacialSpearBeamVfx>(),
                    Prefab(CryoVortexStudyBuilder.ImpactName).GetComponent<GlacialSpearImpactVfx>());
                fx.ConfigureDetonationStudy(Prefab(CryoDetonationStudyBuilder.Beam).GetComponent<GlacialSpearBeamVfx>(),
                    Prefab(CryoDetonationStudyBuilder.Impact).GetComponent<GlacialSpearImpactVfx>());
            }
            fx.ConfigureGameFeelStudy(Impact);
            var shake=fx.GetComponent<SpearCameraShake>();
            if(!shake) shake=fx.gameObject.AddComponent<SpearCameraShake>();
            shake.Configure(fx,Object.FindAnyObjectByType<LumenariThirdPersonCamera>().GetComponent<Camera>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BindStation(GroundShatterVfx shatter,Material old,Material stylized)
        {
            var scene=EditorSceneManager.OpenScene(VisualScene);
            var lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
            var settings=new SerializedObject(lab);
            var stations=settings.FindProperty("stations");
            var station=scene.GetRootGameObjects().SingleOrDefault(g=>g.name=="06 Ground Shatter")?.transform;
            if(station)Object.DestroyImmediate(station.gameObject);
            station=new GameObject("06 Ground Shatter").transform;
            station.position=new Vector3(160,0,0);
            var previous=(Transform)stations.GetArrayElementAtIndex(3).objectReferenceValue;
            var platform=previous.Cast<Transform>().First(c=>c.GetComponent<MeshRenderer>() && c.localScale.x>5);
            var floor=Clone(platform,station);
            var surface=floor.GetComponent<Collider>();
            if(!surface)surface=floor.gameObject.AddComponent<BoxCollider>();
            var exhibit=station.gameObject.AddComponent<GroundShatterExhibit>();
            var groove=Panel(station,"Ground fracture template",Asset<Mesh>(Spear+"Meshes/CryoDarkFractures_R2D.asset"),
                Asset<Material>(Spear+"Materials/M_VFX_StylizedGroundFracture.mat"),Vector3.zero,Quaternion.identity,Vector3.one);
            var template=groove.gameObject.AddComponent<CryoGroundFracture>();
            groove.gameObject.SetActive(false);
            exhibit.Configure(shatter,surface,template);
            var glacier=Mesh(VD,"VD_Ice_MainGlacier");
            Panel(station,"Semirealistic reference",glacier,old,new Vector3(-3.95f,.14f,.75f),
                Quaternion.Euler(0,25,0),Vector3.one*.84f);
            Panel(station,"Stylized ice comparison",glacier,stylized,new Vector3(3.95f,.14f,.75f),
                Quaternion.Euler(0,25,0),Vector3.one*.84f);
            stations.arraySize=6;stations.GetArrayElementAtIndex(5).objectReferenceValue=station;
            var center=settings.FindProperty("center");center.arraySize=6;center.GetArrayElementAtIndex(5).vector3Value=new Vector3(0,1.04f,0);
            var framing=settings.FindProperty("framing");framing.arraySize=6;framing.GetArrayElementAtIndex(5).floatValue=3.42f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static ParticleSystem ParticleDebris(Transform root,string name,Material material,string kind,int start,int count)
        {
            var node=Node(root,name);
            var system=node.gameObject.AddComponent<ParticleSystem>();
            system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;main.loop=false;main.playOnAwake=false;main.startRotation3D=true;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=60;
            var emission=system.emission;emission.enabled=false;
            var shape=system.shape;shape.enabled=false;
            var collision=system.collision;
            collision.type=ParticleSystemCollisionType.Planes;collision.SetPlane(0,root);
            collision.enableDynamicColliders=false;collision.sendCollisionMessages=false;
            collision.dampen=.48f;collision.lifetimeLoss=.12f;collision.radiusScale=.34f;
            var colors=system.colorOverLifetime;colors.enabled=true;
            var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.72f),new GradientAlphaKey(0,1)});
            colors.color=fade;
            var renderer=system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.SetMeshes(Enumerable.Range(start,count).Select(i=>Mesh(Spear,$"Ground_{kind}_{i:00}")).ToArray());
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
            return system;
        }

        private static Material Stone(string name,float frost,float roughness)
        {
            var m=new Material(Shader.Find("Lumenari/VFX/Stylized Ground Debris"));
            m.SetFloat("_Frost",frost);m.SetFloat("_Roughness",roughness);
            return SaveMaterial(name,m);
        }

        private static void Mix(GameObject impact)
        {
            foreach(var source in impact.GetComponentsInChildren<AudioSource>(true))
            {
                float volume=source.name.Contains("Impact")?.78f:source.name.Contains("Eruption")?.65f:source.name.Contains("Residual")?.38f:.55f;
                source.volume=Mathf.Min(source.volume,volume);
                source.spatialBlend=1;
                source.minDistance=Mathf.Clamp(source.minDistance,1.8f,4f);
                source.maxDistance=Mathf.Clamp(source.maxDistance,12,32);
                source.priority=source.name.Contains("Impact")?88:120;
                var timed=source.GetComponent<GlacialSpearTimedAudio>();
                if(timed && source.name.Contains("Impact")) timed.Configure(0, .94f);
            }
        }
    }
}
