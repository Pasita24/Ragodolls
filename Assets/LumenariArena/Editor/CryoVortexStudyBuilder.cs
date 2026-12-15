using System;
using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class CryoVortexStudyBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/";
        private const string VD=Root+"VisualDevelopment/";
        private const string Spear=Root+"GlacialSpear/";
        public const string BeamName="VFX_GlacialSpear_Beam_V5";
        public const string ImpactName="VFX_GlacialSpear_Impact_R2C";
        public const string First="VFX_GlacialSpear_ReleaseWave_V5";
        public const string Second="VFX_GlacialSpear_AccelerationWave_V5";

        private static T Asset<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path);
        public static GameObject Prefab(string name) => Asset<GameObject>(Root+"Prefabs/"+name+".prefab");

        public static void Build()
        {
            var waveInk=SaveMaterial("M_AnimeSpearAxialWave",new Material(
                Asset<Material>(Spear+"Materials/M_AnimeShockwave.mat")));
            waveInk.SetColor("_SecondaryColor",new Color(.10f,.74f,1.24f));
            waveInk.SetColor("_CoreColor",new Color(1.35f,1.55f,1.65f));
            waveInk.SetFloat("_CoreIntensity",1.32f);
            waveInk.SetFloat("_MaskThreshold",.13f);
            EditorUtility.SetDirty(waveInk);
            var release=Wave(First,1.23f,.29f,.19f,1.05f,waveInk);
            var acceleration=Wave(Second,.94f,.31f,.16f,.88f,waveInk);

            var beam=Revision("VFX_GlacialSpear_Beam_V4",BeamName,root=>
            {
                Transform body=root.Find("BeamGeometry");
                var span=new SerializedObject(root.GetComponent<AnimeSpearSpan>());
                span.FindProperty("axialWidth").floatValue=.71f;
                span.ApplyModifiedPropertiesWithoutUndo();
                var form=new SerializedObject(root.GetComponent<GlacialSpearBeamVfx>());
                form.FindProperty("thickness").animationCurveValue=new AnimationCurve(
                    new Keyframe(0,.64f),new Keyframe(.06f,1.23f),new Keyframe(.22f,1.08f),new Keyframe(1,.94f));
                form.ApplyModifiedPropertiesWithoutUndo();
                var burst=root.Find("ReleaseBurst");
                burst.Find("Release leading shockwave").gameObject.SetActive(false);
                burst.Find("Release trailing shockwave").gameObject.SetActive(false);
                burst.Find("ReleaseFlash").localScale*=.74f;
                var core=body.Find("BeamCore");
                core.localScale=new Vector3(.57f,.57f,1);
                var shell=body.Find("Sheared cyan shell");
                shell.localScale=new Vector3(1.07f,1.07f,1);
                Tint(shell,"M_AnimeSpearAccelerationShell",.58f,.93f,6.5f);
                for(int i=1;i<=2;i++)
                {
                    var rail=body.Find("Longitudinal ink plane "+(i+1));
                    rail.Find("Broken brush stroke").localScale=new Vector3(.255f,.60f,.64f);
                }
                Tint(body.Find("Longitudinal streaks"),"M_AnimeSpearFastStreak",.78f,.96f,8.5f);
                root.gameObject.AddComponent<SpearAccelerationWaves>().Configure(release,acceleration);
            });

            var surface=Ink("M_AnimeCryoVortexSurface","M_VD_EnergySphere",new Color(.029f,.33f,.65f),.75f,.51f,.11f,2.3f);
            var ribbon=Ink("M_AnimeCryoVortexRibbons","M_VD_EnergyBrush",new Color(.022f,.21f,.54f),.58f,.61f,.15f,4.9f);
            var coreInk=Ink("M_AnimeCryoVortexKnot","M_VD_EnergySphere",new Color(.15f,.77f,1.24f),.96f,1.65f,.10f,4.6f);
            var electric=Asset<Material>(Spear+"Materials/M_AnimeSpearLightning.mat");
            var vortex=NewPrefab(Root,"VFX_GlacialSpear_CryoVortex_V4",root=>
                AuthorVortex(root,surface,ribbon,coreInk,waveInk,electric)).GetComponent<AnimeCryoVortex>();
            var impact=Revision("VFX_GlacialSpear_Impact_V3",ImpactName,root=>
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(vortex.gameObject,root);
                var next=instance.GetComponent<AnimeCryoVortex>();
                next.gameObject.SetActive(false);
                root.GetComponentInChildren<CryoVortexVfx>(true).gameObject.SetActive(false);
                root.GetComponent<CryoImpactSequence>().ConfigureAnimeVortex(next);
            });
            var scene=EditorSceneManager.OpenScene(CombatScene);
            Object.FindAnyObjectByType<GlacialSpearVfx>().ConfigureVortexStudy(
                beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void AuthorVortex(Transform root,Material shell,Material ribbon,Material center,Material ringInk,Material lightning)
        {
            Transform ring=Node(root,"Surface gyre");
            ring.localPosition=Vector3.forward*.085f;
            Panel(ring,"Broken contact ring",Mesh(VD,"VD_Energy_Ring"),ringInk,
                Vector3.zero,Quaternion.identity,new Vector3(1,.87f,.14f));
            var mass=Node(root,"Collapsing energy volume");
            var spin=Node(mass,"Coherent main rotation");
            var globe=Mesh(VD,"VD_Energy_Sphere");
            Panel(spin,"Energy paint on curved bands",globe,shell,Vector3.zero,
                Quaternion.identity,new Vector3(.94f,.92f,.91f));
            Panel(spin,"Counterflow on inner orbit",globe,shell,Vector3.zero,
                Quaternion.Euler(71,30,11),Vector3.one*.77f);
            var knot=Panel(spin,"Compact white energy knot",globe,center,Vector3.zero,
                Quaternion.Euler(33,4,80),Vector3.one*.39f);
            knot.gameObject.AddComponent<EnergyStudyRotation>().Configure(new Vector3(.25f,.9f,.45f),-390);
            var streamers=new Transform[2];
            for(int i=0;i<streamers.Length;i++)
            {
                streamers[i]=Node(mass,"Sheared orbit "+(i+1));
                Panel(streamers[i],"Irregular edge stroke",Mesh(Spear,"VortexRibbon"),ribbon,Vector3.zero,Quaternion.Euler(i*13,27,0),
                    new Vector3(1.03f-i*.054f,.66f+i*.11f,.75f));
            }

            var arcs=new LightningPropagation[3];
            for(int i=0;i<arcs.Length;i++)
            {
                Transform a=Node(mass,"Arc launch anchor "+(i+1));
                Transform b=Node(mass,"Arc convergence anchor "+(i+1));
                var direction=Quaternion.Euler(i*35+19,i*86,i*73)*Vector3.right;
                a.localPosition=direction*(.90f+i*.043f);
                b.localPosition=Vector3.Cross(direction,Vector3.up)*.23f;
                arcs[i]=Fork(mass,"Propagating cryo fork "+(i+1),lightning,201+i*149,.42f+i*.051f,.67f);
                var bindings=new SerializedObject(arcs[i]);
                bindings.FindProperty("origin").objectReferenceValue=a;
                bindings.FindProperty("target").objectReferenceValue=b;
                bindings.ApplyModifiedPropertiesWithoutUndo();
            }

            var sparks=Particles(Node(mass,"Inward crystal motes"),8,.16f,-2.55f,.029f,65,0);
            var main=sparks.main;
            main.startLifetime=.16f;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.maxParticles=14;
            var shape=sparks.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.85f;shape.radiusThickness=.16f;
            var motion=sparks.velocityOverLifetime;motion.enabled=true;
            var emission=sparks.emission;
            emission.SetBursts(new[]{new ParticleSystem.Burst(.025f,5),new ParticleSystem.Burst(.17f,5),
                new ParticleSystem.Burst(.285f,8),new ParticleSystem.Burst(.365f,7)});
            Vapor(ring,"Minimal frozen vapor",Vector3.forward*.09f,.26f,true);

            var light=Node(mass,"Localized buildup light").gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(.24f,.79f,1f);light.range=4.2f;
            light.intensity=0;light.shadows=LightShadows.None;
            var sounds=Prefab("VFX_GlacialSpear_CryoVortex_V3").GetComponentsInChildren<AudioSource>(true);
            foreach(var source in sounds) Clone(source.transform,root);
            var renderers=root.GetComponentsInChildren<MeshRenderer>()
                .Where(r=>r.sharedMaterial && r.sharedMaterial.HasProperty("_CoreIntensity")).Cast<Renderer>().ToArray();
            root.gameObject.AddComponent<AnimeCryoVortex>().Configure(mass,spin,ring,streamers,arcs,sparks,light,renderers);
        }

        private static AnimeShockwave Wave(string name,float radius,float initial,float duration,float gain,Material ink)
        {
            return NewPrefab(Root,name,root=>
            {
                var animation=Ring(root,ink,radius,duration,gain);
                // Two discontinuous strokes in a single plane define one optical wave.
                root.GetChild(0).GetChild(1).localPosition=Vector3.zero;
                root.GetChild(0).localScale=new Vector3(1,1,.035f);
                var curve=new SerializedObject(animation);
                curve.FindProperty("width").floatValue=1.15f;
                curve.FindProperty("initialRadius").floatValue=initial;
                curve.FindProperty("expansionSpeed").floatValue=1.65f;
                curve.FindProperty("surfaceOffset").floatValue=0;
                curve.FindProperty("expansion").animationCurveValue=new AnimationCurve(
                    new Keyframe(0,0,5,5),new Keyframe(.21f,.68f,1.8f,1.8f),
                    new Keyframe(.58f,.93f,.42f,.42f),new Keyframe(1,1,0,0));
                curve.ApplyModifiedPropertiesWithoutUndo();
            }).GetComponent<AnimeShockwave>();
        }

        private static GameObject Revision(string from,string to,Action<Transform> author)
        {
            var root=Object.Instantiate(Prefab(from));
            root.name=to;
            try
            {
                author(root.transform);
                return PrefabUtility.SaveAsPrefabAsset(root,Root+"Prefabs/"+to+".prefab");
            }
            finally {Object.DestroyImmediate(root);}
        }

        private static void Tint(Transform layer,string name,float alpha,float core,float speed)
        {
            var renderer=layer.GetComponent<Renderer>();
            var material=new Material(renderer.sharedMaterial);
            material.SetFloat("_Opacity",alpha);
            material.SetFloat("_CoreIntensity",core);
            material.SetFloat("_FlowSpeed",speed);
            renderer.sharedMaterial=SaveMaterial(name,material);
        }
    }
}
