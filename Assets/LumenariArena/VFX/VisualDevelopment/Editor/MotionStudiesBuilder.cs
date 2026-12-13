using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace LumenariArena.VisualDevelopment
{
    internal static class MotionStudiesBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/VisualDevelopment/";
        public const string ScenePath="Assets/LumenariArena/Scenes/Lumenari_VFXVisualDevelopment.unity";
        private static T Load<T>(string relative) where T:Object => AssetDatabase.LoadAssetAtPath<T>(Root+relative);

        public static void Build()
        {
            var lightning=Material("M_VD_PropagatingLightning","Lumenari/Visual Development/Propagating Lightning");
            var original=Load<Material>("Materials/M_VD_AnimeLightning.mat");
            foreach (var property in new[]{"_CoreColor","_Cyan","_Halo"})
                lightning.SetColor(property,original.GetColor(property));
            foreach (var property in new[]{"_CoreWidth","_Opacity","_Dissolve"})
                lightning.SetFloat(property,original.GetFloat(property));
            EditorUtility.SetDirty(lightning);

            var bolts=Save("VFX_Study_AnimeLightning_V2",root=>
            {
                Mesh arc=StrokeMesh("Arc");
                Mesh fork=StrokeMesh("Fork");
                Mesh rupture=StrokeMesh("Rupture");
                Bolt("Single leader",new Vector3(0,.96f,0),0,.78f,112,new[]{arc});
                Bolt("Forked lightning",new Vector3(.15f,.12f,0),7,.65f,351,new[]{fork,rupture});
                Bolt("Cluster leading",new Vector3(-.05f,-.68f,0),-9,.51f,692,new[]{rupture,fork});
                Bolt("Cluster ricochet",new Vector3(.24f,-.79f,.14f),22,.57f,534,new[]{fork,arc},.71f);
                Bolt("Cluster remnant",new Vector3(.05f,-.62f,.22f),-18,.70f,104,new[]{arc,rupture},.75f);

                void Bolt(string label,Vector3 position,float roll,float interval,int seed,Mesh[] variants,float scale=1)
                {
                    Transform node=Child(root,label,position);
                    node.localRotation=Quaternion.Euler(0,0,roll);
                    node.localScale=Vector3.one*scale;
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh=variants[0];
                    var renderer=node.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=lightning;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    node.gameObject.AddComponent<LightningPropagation>().Configure(variants,seed,interval,scale);
                }
            });

            var dark=SmokeMaterial(false);
            var vapor=SmokeMaterial(true);
            var lit=LitMaterial();
            var darkPrefab=Save("VFX_Study_DarkSmoke_V2",root=>DarkSmoke(root,dark,vapor));
            var vaporPrefab=Save("VFX_Study_FrozenVapor_V2",root=>
            {
                Particles(root,"Cold ground bank",vapor,new Vector3(0,.50f,0),2.81f,2.85f,1.91f,.10f,0,1,441,.91f);
                Particles(root,"Drifting residual vapor",vapor,new Vector3(.44f,.40f,.23f),2.84f,1.84f,1.22f,.43f,.13f,1,358,.48f);
            });
            var litPrefab=Save("VFX_Study_DarkSmoke_ParticlesLit",root=>
                Particles(root,"URP Particles Lit reference",lit,new Vector3(0,1.28f,0),2.64f,3.42f,3.25f,.02f,0,1,172,.94f,true));

            var scene=EditorSceneManager.OpenScene(ScenePath);
            Transform lightningStation=scene.GetRootGameObjects().Single(g=>g.name=="02 Anime Lightning").transform;
            Transform smokeStation=scene.GetRootGameObjects().Single(g=>g.name=="04 Cinematic Smoke").transform;
            Retire(lightningStation,"Left reference - V3 forks");
            Move(lightningStation,"VFX_Study_AnimeLightning",new Vector3(-2.53f,1.50f,0),true);
            Place(lightningStation,bolts,new Vector3(1.95f,1.50f,0));

            Retire(smokeStation,"Left reference - V3 smoke");
            Move(smokeStation,"VFX_Study_DarkSmoke",new Vector3(-3.05f,.48f,.34f),true);
            Retire(smokeStation,"VFX_Study_FrozenVapor");
            Place(smokeStation,darkPrefab,new Vector3(.12f,0,.15f));
            Place(smokeStation,vaporPrefab,new Vector3(3.10f,0,.40f));
            Place(smokeStation,litPrefab,new Vector3(.12f,0,.15f)).SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void DarkSmoke(Transform root,Material dark,Material vapor)
        {
            var core=Particles(root,"Core Smoke",dark,new Vector3(0,1.29f,0),2.48f,3.42f,3.25f,.02f,0,1,172,.98f);
            var outer=Particles(root,"Outer Billows",dark,new Vector3(-.52f,1.12f,.30f),2.40f,2.24f,2.42f,.11f,.21f,2,577,.48f);
            var roll=Particles(root,"Ground Roll",vapor,new Vector3(.32f,.44f,.40f),2.62f,2.90f,1.58f,.26f,.22f,2,719,.54f);
            var residual=Particles(root,"Residual",dark,new Vector3(.36f,1.26f,.12f),2.53f,2.19f,2.05f,.56f,.11f,1,377,.35f);
            var light=Child(root,"Temporary cyan point light",new Vector3(.01f,.93f,.24f)).gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.range=2.8f;
            light.intensity=0;
            light.color=new Color(.13f,.77f,1f);
            light.shadows=LightShadows.None;
            root.gameObject.AddComponent<SmokeStudyLight>().Configure(light,new[]{core,outer,roll,residual});
        }

        private static Material SmokeMaterial(bool vapor)
        {
            string name=vapor?"FrozenVapor":"DarkSmoke";
            var material=Material("M_VD_"+name+"_Mantaflow","Lumenari/Visual Development/Mantaflow Smoke");
            material.SetTexture("_Atlas",Atlas($"T_VD_{name}_Mantaflow",false));
            material.SetColor("_Shadow",vapor?new Color(.32f,.43f,.51f):new Color(.022f,.035f,.056f));
            material.SetColor("_Lit",vapor?new Color(.78f,.89f,.94f):new Color(.275f,.35f,.43f));
            material.SetColor("_Energy",new Color(.10f,.62f,.95f));
            material.SetFloat("_Density",vapor?1.85f:2.55f);
            material.SetFloat("_Interior",vapor?.35f:.76f);
            material.SetFloat("_Dissolve",.014f);
            material.SetFloat("_Edge",.083f);
            material.SetFloat("_Opacity",vapor?.71f:.96f);
            material.SetFloat("_SoftDistance",vapor?.18f:.22f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LitMaterial()
        {
            var m=Material("M_VD_DarkSmoke_ParticlesLit","Universal Render Pipeline/Particles/Lit");
            m.SetTexture("_BaseMap",Atlas("T_VD_DarkSmoke_LitComparison",true));
            m.SetColor("_BaseColor",Color.white);
            m.SetFloat("_BlendModePreserveSpecular",0);
            m.SetFloat("_Smoothness",0);
            m.SetFloat("_Surface",1); m.SetFloat("_Blend",0); m.SetFloat("_ZWrite",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_FlipbookBlending",1);
            m.SetFloat("_SoftParticlesEnabled",0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_FLIPBOOKBLENDING_ON");
            m.SetOverrideTag("RenderType","Transparent");
            m.renderQueue=(int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static ParticleSystemRenderer Particles(Transform root,string label,Material material,Vector3 position,
            float life,float width,float height,float offset,float velocity,short count,uint seed,float alpha,bool lit=false)
        {
            var ps=Child(root,label,position).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false;ps.randomSeed=seed;
            var main=ps.main;
            main.duration=3.25f;main.loop=true;main.playOnAwake=true;main.maxParticles=count;
            main.startLifetime=life;main.startSpeed=new ParticleSystem.MinMaxCurve(velocity*.58f,velocity);
            main.startSize3D=true;
            main.startSizeX=new ParticleSystem.MinMaxCurve(width*.93f,width);
            main.startSizeY=new ParticleSystem.MinMaxCurve(height*.95f,height);
            main.startSizeZ=1;
            main.startRotation=new ParticleSystem.MinMaxCurve(-.085f,.085f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=ps.shape;
            shape.enabled=velocity>0;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=33;
            shape.radius=.15f;
            var emission=ps.emission;
            emission.rateOverTime=0;
            emission.SetBursts(new[]{new ParticleSystem.Burst(offset,count)});
            var sheet=ps.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.984f));
            var size=ps.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.94f),new Keyframe(.34f,1),new Keyframe(1,1.06f)));
            var limit=ps.limitVelocityOverLifetime;
            limit.enabled=velocity>0;limit.limit=velocity*.40f;limit.dampen=.28f;
            var colour=ps.colorOverLifetime;
            colour.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.30f*alpha,0),new GradientAlphaKey(alpha,.12f),
                    new GradientAlphaKey(.86f*alpha,.55f),new GradientAlphaKey(0,1)});
            colour.color=gradient;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.sortMode=ParticleSystemSortMode.Distance;
            var streams=new System.Collections.Generic.List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position};
            if (lit) streams.Add(ParticleSystemVertexStream.Normal);
            streams.AddRange(new[]{ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.UV2,ParticleSystemVertexStream.AnimBlend});
            renderer.SetActiveVertexStreams(streams);
            return renderer;
        }

        private static Material Material(string name,string shader)
        {
            var material=Load<Material>("Materials/"+name+".mat");
            if (material) return material;
            var exact=Shader.Find(shader);
            if (!exact) throw new InvalidOperationException("Missing shader: "+shader);
            material=new Material(exact);
            AssetDatabase.CreateAsset(material,Root+"Materials/"+name+".mat");
            return material;
        }

        private static Texture2D Atlas(string name,bool srgb)
        {
            string path=Root+"Textures/"+name+".png";
            var settings=AssetImporter.GetAtPath(path) as TextureImporter;
            if (!settings) throw new InvalidOperationException("Missing atlas: "+path);
            settings.sRGBTexture=srgb;settings.wrapMode=TextureWrapMode.Clamp;
            settings.mipmapEnabled=false;settings.npotScale=TextureImporterNPOTScale.None;
            settings.textureCompression=TextureImporterCompression.Uncompressed;
            settings.alphaIsTransparency=false;
            settings.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Mesh StrokeMesh(string name)
        {
            string path=Root+"Meshes/VD_Lightning_"+name+"_Propagating.obj";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable)
            {
                importer.isReadable=true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Single();
        }

        private static GameObject Save(string name,Action<Transform> author)
        {
            var temporary=new GameObject(name);
            try
            {
                author(temporary.transform);
                return PrefabUtility.SaveAsPrefabAsset(temporary,Root+"Prefabs/"+name+".prefab");
            }
            finally { Object.DestroyImmediate(temporary); }
        }

        private static Transform Child(Transform parent,string name,Vector3 localPosition)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);child.localPosition=localPosition;
            return child;
        }

        private static GameObject Place(Transform parent,GameObject asset,Vector3 position)
        {
            Transform old=parent.Find(asset.name);
            if (old) Object.DestroyImmediate(old.gameObject);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            go.transform.localPosition=position;
            return go;
        }

        private static void Move(Transform parent,string child,Vector3 pos,bool visible)
        {
            var node=parent.Find(child);
            if (!node) return;
            node.localPosition=pos;node.gameObject.SetActive(visible);
        }

        private static void Retire(Transform parent,string child)
        {
            var node=parent.Find(child);
            if (node) node.gameObject.SetActive(false);
        }
    }
}
