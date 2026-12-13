using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace LumenariArena.VisualDevelopment
{
    internal static class PyroStudiesBuilder
    {
        public const string Root="Assets/LumenariArena/VFX/VisualDevelopment/";
        public const string ScenePath="Assets/LumenariArena/Scenes/Lumenari_VFXVisualDevelopment.unity";
        public const string Dark="VFX_Study_DarkSmoke_V3";
        public const string Vapor="VFX_Study_FrozenVapor_V3";

        public static void Build()
        {
            Material soot=MantaflowMaterial("M_VD_PyroDark_V3","Pyro",new Color(.30f,.282f,.260f),.105f,2.34f,.65f);
            Material ice=MantaflowMaterial("M_VD_FrozenDrift_V3","Vapor",new Color(.62f,.665f,.705f),.23f,1.10f,.11f);
            Material roll=MantaflowMaterial("M_VD_PyroGroundRoll_V3","Vapor",new Color(.22f,.24f,.25f),.23f,1.21f,.27f);
            GameObject dark=Save(Dark,root=>
            {
                var main=Layer(root,soot,"Explosion Core",new Vector3(0,1.12f,.08f),Vector3.zero,0,1,2.62f,4.07f,3.98f,0,1,501);
                var left=Layer(root,soot,"Secondary Billow L",new Vector3(-.44f,.90f,.05f),new Vector3(-25,-62,0),.05f,1,2.19f,2.58f,2.65f,1.32f,.82f,673);
                var right=Layer(root,soot,"Secondary Billow R",new Vector3(.43f,1.15f,.27f),new Vector3(-48,61,0),.10f,1,2.34f,2.55f,2.43f,1.25f,.78f,408);
                var ground=Layer(root,roll,"Ground Roll",new Vector3(.14f,.59f,.50f),new Vector3(0,130,0),.09f,2,2.47f,2.54f,1.67f,.66f,.55f,771);
                var residual=Layer(root,soot,"Residual Smoke",new Vector3(-.29f,1.46f,-.19f),new Vector3(-69,-46,0),.67f,1,2.48f,2.13f,2.01f,.37f,.35f,853);
                var light=Child(root,"Local cyan / disable for white-light comparison",new Vector3(-.33f,1.16f,.55f)).gameObject.AddComponent<Light>();
                light.type=LightType.Point;
                light.color=new Color(.12f,.54f,.88f);
                light.range=2.1f; light.intensity=0;
                light.shadows=LightShadows.None;
                root.gameObject.AddComponent<SmokeStudyLight>().Configure(light,new[]{main,left,right,ground,residual});
            });
            GameObject vapor=Save(Vapor,root=>
            {
                Layer(root,ice,"Dense leading bank",new Vector3(-.18f,.59f,.12f),new Vector3(0,78,0),.07f,1,2.82f,2.81f,1.96f,.56f,.76f,126);
                Layer(root,ice,"Low lateral billows",new Vector3(.28f,.49f,.23f),new Vector3(0,101,0),.29f,2,2.70f,2.43f,1.71f,.50f,.55f,421);
                Layer(root,ice,"Residual above ground",new Vector3(-.33f,.85f,-.17f),new Vector3(-9,-63,0),.57f,1,2.59f,2.43f,1.82f,.38f,.40f,258);
            });

            var scene=EditorSceneManager.OpenScene(ScenePath);
            Transform station=scene.GetRootGameObjects().Single(obj=>obj.name=="04 Cinematic Smoke").transform;
            SetReference(station,"VFX_Study_DarkSmoke",false);
            SetReference(station,"VFX_Study_DarkSmoke_V2",true,new Vector3(-3.12f,0,.15f));
            SetReference(station,"VFX_Study_FrozenVapor_V2",false);
            SetReference(station,"VFX_Study_DarkSmoke_ParticlesLit",false);
            Place(station,dark,new Vector3(.08f,0,.15f));
            Place(station,vapor,new Vector3(3.24f,0,.31f));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static ParticleSystemRenderer Layer(Transform root,Material material,string title,Vector3 position,
            Vector3 direction,float delay,short count,float life,float width,float height,float velocity,float opacity,uint seed)
        {
            var particle=Child(root,title,position).gameObject.AddComponent<ParticleSystem>();
            particle.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.useAutoRandomSeed=false;
            particle.randomSeed=seed;
            var main=particle.main;
            main.duration=3.65f;main.loop=true;main.playOnAwake=true;main.maxParticles=count;
            main.startLifetime=life;
            main.startSpeed=new ParticleSystem.MinMaxCurve(velocity*.77f,velocity);
            main.startSize3D=true;
            main.startSizeX=new ParticleSystem.MinMaxCurve(width*.89f,width);
            main.startSizeY=new ParticleSystem.MinMaxCurve(height*.92f,height);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=particle.shape;
            shape.enabled=velocity>0;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.radius=count>1?.32f:.07f;
            shape.angle=count>1?23:13;
            shape.rotation=direction;
            var emission=particle.emission;
            emission.rateOverTime=0;
            emission.SetBursts(new[]{new ParticleSystem.Burst(delay,count)});
            var sheet=particle.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesX=6;sheet.numTilesY=6;
            AnimationCurve schedule=Curve((0,0),(.15f,.26f),(.38f,.54f),(.70f,.80f),(1,.9718f));
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,schedule);
            var size=particle.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,Curve((0,.82f),(.13f,1),(.46f,1.095f),(1,1.12f)));
            var speed=particle.limitVelocityOverLifetime;
            speed.enabled=velocity>0;speed.limit=new ParticleSystem.MinMaxCurve(velocity,
                Curve((0,1),(.23f,.49f),(.57f,.24f),(1,.12f)));
            speed.dampen=.47f;
            var colour=particle.colorOverLifetime;
            colour.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(opacity*.74f,0),new GradientAlphaKey(opacity,.092f),
                    new GradientAlphaKey(opacity*.94f,.47f),new GradientAlphaKey(opacity*.58f,.73f),new GradientAlphaKey(0,1)});
            colour.color=gradient;

            var renderer=particle.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.sortMode=ParticleSystemSortMode.Distance;
            renderer.alignment=ParticleSystemRenderSpace.View;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.UV2,ParticleSystemVertexStream.AnimBlend});
            return renderer;
        }

        private static AnimationCurve Curve(params (float t,float v)[] values)
        {
            var curve=new AnimationCurve(values.Select(key=>new Keyframe(key.t,key.v)).ToArray());
            for(int i=0;i<curve.length;i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
            }
            return curve;
        }

        private static Material MantaflowMaterial(string name,string atlas,Color color,float ambient,float key,float cyan)
        {
            string path=Root+"Materials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            {
                var shader=Shader.Find("Lumenari/Visual Development/Pyro Six Way");
                if(!shader) throw new InvalidOperationException("Pyro Six Way shader missing.");
                material=new Material(shader);
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetTexture("_Positive",Atlas($"T_VD_{atlas}_SixWay_Positive_V3"));
            material.SetTexture("_Negative",Atlas($"T_VD_{atlas}_SixWay_Negative_V3"));
            material.SetColor("_Soot",color);
            material.SetFloat("_Ambient",ambient);
            material.SetFloat("_KeyGain",key);
            material.SetFloat("_Interior",cyan);
            material.SetFloat("_Density",atlas=="Pyro"?1.17f:.94f);
            material.SetFloat("_SoftDistance",atlas=="Pyro"?.15f:.19f);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Texture2D Atlas(string name)
        {
            string path=Root+"Textures/"+name+".png";
            if(AssetImporter.GetAtPath(path) is not TextureImporter settings)
                throw new InvalidOperationException("Missing pyro texture: "+path);
            if(settings.sRGBTexture || settings.mipmapEnabled || settings.npotScale!=TextureImporterNPOTScale.None ||
                settings.textureCompression!=TextureImporterCompression.Uncompressed || settings.wrapMode!=TextureWrapMode.Clamp ||
                settings.alphaIsTransparency)
            {
                settings.sRGBTexture=false;
                settings.mipmapEnabled=false;
                settings.npotScale=TextureImporterNPOTScale.None;
                settings.textureCompression=TextureImporterCompression.Uncompressed;
                settings.wrapMode=TextureWrapMode.Clamp;
                settings.filterMode=FilterMode.Bilinear;
                settings.alphaIsTransparency=false;
                settings.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Transform Child(Transform parent,string title,Vector3 position)
        {
            var child=new GameObject(title).transform;
            child.SetParent(parent,false);child.localPosition=position;
            return child;
        }

        private static GameObject Save(string name,Action<Transform> author)
        {
            var root=new GameObject(name);
            try {author(root.transform);return PrefabUtility.SaveAsPrefabAsset(root,Root+"Prefabs/"+name+".prefab");}
            finally {Object.DestroyImmediate(root);}
        }

        private static void Place(Transform station,GameObject asset,Vector3 position)
        {
            Transform previous=station.Find(asset.name);
            if(previous) Object.DestroyImmediate(previous.gameObject);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,station);
            instance.transform.localPosition=position;
        }

        private static void SetReference(Transform parent,string title,bool enabled,Vector3? newPosition=null)
        {
            Transform child=parent.Find(title);
            if(!child) return;
            child.gameObject.SetActive(enabled);
            if(newPosition.HasValue) child.localPosition=newPosition.Value;
        }
    }
}

