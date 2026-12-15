using System;
using System.Collections.Generic;
using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class CryoDetonationStudyBuilder
    {
        private const string Root="Assets/LumenariArena/VFX/";
        private const string VD=Root+"VisualDevelopment/";
        private const string Spear=Root+"GlacialSpear/";
        public const string Beam="VFX_GlacialSpear_Beam_R2D";
        public const string Impact="VFX_GlacialSpear_Impact_R2D";
        public const string First="VFX_GlacialSpear_ReleaseWave_R2D";
        public const string Second="VFX_GlacialSpear_AccelerationWave_R2D";
        private static readonly Vector2[] Dominant={
            new Vector2(.06f,.33f),new Vector2(-.94f,-.37f),new Vector2(.90f,.01f),new Vector2(-.38f,1.14f)};
        private static readonly Vector2[] Secondary={
            new Vector2(1.61f,.58f),new Vector2(-1.44f,.60f),new Vector2(.59f,-.91f),
            new Vector2(-.76f,-1.17f),new Vector2(.90f,1.37f),new Vector2(1.69f,-.48f)};

        private static T Asset<T>(string p) where T:Object => AssetDatabase.LoadAssetAtPath<T>(p);

        public static void Build()
        {
            var first=VaporWave(CryoVortexStudyBuilder.First,First,.35f,8).GetComponent<AnimeShockwave>();
            var second=VaporWave(CryoVortexStudyBuilder.Second,Second,.32f,6).GetComponent<AnimeShockwave>();
            var beam=Revision(CryoVortexStudyBuilder.BeamName,Beam,root=>
            {
                root.GetComponent<SpearAccelerationWaves>().Configure(first,second);
                Set(root.GetComponent<GlacialSpearBeamVfx>(),"cinematicDetonation",true);
            });
            var impact=Revision(CryoVortexStudyBuilder.ImpactName,Impact,root=>
            {
                var sequence=root.GetComponent<CryoImpactSequence>();
                var previous=root.Find("Detonation");
                Transform blast=Node(root,"Cinematic Detonation R2D");
                BuildBlast(blast,previous);
                Set(sequence,"detonation",blast.gameObject);
                Object.DestroyImmediate(previous.gameObject);
                Set(sequence,"eruptionAfter",.082f);
                Set(sequence,"fractureAfter",.04f);

                var ice=Asset<Material>(VD+"Materials/M_VD_SemiRealisticIce.mat");
                Transform big=root.Find("GiantIcePillars"), small=root.Find("SecondaryCrystals");
                ReplaceIce(big,Dominant,ice,true);
                ReplaceIce(small,Secondary,ice,false);
                var effect=root.GetComponent<GlacialSpearImpactVfx>();
                effect.Configure(big,small,root.Find("SFX_IceEruption").gameObject,null);
                Set(effect,"growthDuration",.30f);
                Set(effect,"stagger",.026f);
                Set(effect,"secondaryDelay",.038f);
                Set(effect,"riseDepth",.57f);
                Set(effect,"emissionAfterGrowth",.28f);
                Set(effect,"growth",Curve((0,0),(.26f,.64f),(.64f,.95f),(1,1)));
                Set(effect,"dissolveStart",1.54f);
                Set(effect,"dissolveEnd",2.92f);
                Set(effect,"duration",3.66f);
                BuildFractures(root.Find("Ground Fractures"));
            });
            var scene=EditorSceneManager.OpenScene(CombatScene);
            Object.FindAnyObjectByType<GlacialSpearVfx>().ConfigureDetonationStudy(
                beam.GetComponent<GlacialSpearBeamVfx>(),impact.GetComponent<GlacialSpearImpactVfx>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static GameObject VaporWave(string original,string name,float duration,short count)
        {
            return Revision(original,name,root=>
            {
                var wave=root.GetComponent<AnimeShockwave>();
                Set(wave,"duration",duration);
                Set(wave,"residualLifetime",.67f);
                Set(wave,"expansionSpeed",1.42f);
                Set(wave,"alphaOverLifetime",Curve((0,.35f),(.14f,1),(.37f,.85f),(.74f,.41f),(1,0)));
                Set(wave,"widthOverLifetime",Curve((0,1),(.37f,.92f),(.68f,.49f),(1,.22f)));
                Set(wave,"emissionOverLifetime",Curve((0,.85f),(.16f,1),(.53f,.71f),(1,.1f)));
                Set(wave,"dissolve",Curve((0,0),(.48f,0),(.76f,.34f),(1,.90f)));

                var vapor=Asset<GameObject>(VD+"Prefabs/VFX_Study_FrozenVapor_V3.prefab");
                var layer=Clone(vapor.transform.GetChild(0),root);
                layer.name="Residual radial vapor";
                layer.localPosition=Vector3.zero;layer.localRotation=Quaternion.identity;
                var system=layer.GetComponent<ParticleSystem>();
                var main=system.main;
                main.loop=false; main.startDelay=0; main.startLifetime=new ParticleSystem.MinMaxCurve(.38f,.50f);
                main.startSpeed=new ParticleSystem.MinMaxCurve(.64f,1.19f);
                main.startSizeX=new ParticleSystem.MinMaxCurve(.55f,.78f);
                main.startSizeY=new ParticleSystem.MinMaxCurve(.45f,.67f);
                main.startColor=new Color(.85f,.93f,1,.46f);
                main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=count;
                var shape=system.shape;
                shape.shapeType=ParticleSystemShapeType.Circle;shape.rotation=Vector3.zero;
                shape.radius=count==8?.83f:.67f;shape.radiusThickness=.19f;
                var emission=system.emission;emission.rateOverTime=0;
                emission.SetBursts(new[]{new ParticleSystem.Burst(.155f,count)});
                var drag=system.limitVelocityOverLifetime;
                drag.enabled=true;drag.limit=.8f;drag.dampen=.27f;drag.drag=.31f;
                var eddy=system.noise;eddy.enabled=true;eddy.strength=.16f;eddy.frequency=1.35f;eddy.scrollSpeed=.37f;
            });
        }

        private static void BuildBlast(Transform root,Transform oldBlast)
        {
            var layers=new List<CryoDetonationVfx.Layer>();
            void Schedule(Transform node,float delay,float life=0,bool ground=false)
            {
                node.gameObject.SetActive(false);
                layers.Add(new CryoDetonationVfx.Layer{visual=node.gameObject,delay=delay,lifetime=life,groundOnly=ground});
            }

            var flash=Node(root,"01 Impact Frame / radial white ink");
            flash.localPosition=Vector3.forward*.38f;
            var flashInk=Ink("M_AnimeCryoImpactFrame","M_VD_EnergyBrush",new Color(.42f,.91f,1.24f),1,1.95f,.13f,4.4f);
            var fine=Mesh(VD,"VD_Energy_Ribbon");
            for(int i=0;i<7;i++)
            {
                float angle=i*51.43f+(i%2==0?9:-6);
                var rotation=Quaternion.Euler(i%2==0?11:-19,0,angle);
                Panel(flash,"Radial cut "+(i+1),fine,flashInk,rotation*Vector3.right*(.69f+i%3*.10f),
                    rotation,new Vector3(.52f+i%3*.12f,.49f,.42f));
            }
            Schedule(flash,0,.065f);

            var lightNode=Node(root,"02 White impulse light");
            lightNode.localPosition=Vector3.forward*.84f;
            var light=lightNode.gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.range=9.6f;light.color=new Color(.60f,.85f,1);
            light.shadows=LightShadows.None;
            lightNode.gameObject.AddComponent<CryoLightPulse>().Configure(.47f,8.6f,Curve((0,.91f),(.06f,1),(.25f,.52f),(.64f,.16f),(1,0)));
            Schedule(lightNode,0,.49f);

            Transform smoke=InstantiateStudy("VFX_Study_DarkSmoke_V3",root,"03 Six-Way pyro cloud");
            smoke.localRotation=Quaternion.Euler(90,0,0);
            smoke.localScale=Vector3.one*1.28f;
            smoke.localPosition=Vector3.forward*.20f;
            foreach(var p in smoke.GetComponentsInChildren<ParticleSystem>())
            {
                var main=p.main;
                main.loop=false;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            }
            Schedule(smoke,.025f,3.18f);

            Transform first=InstantiateStudy("VFX_Study_EnergyShockwave",root,"04 White-cyan shockfront");
            first.localRotation=Quaternion.Euler(0,0,24);
            Set(first.GetComponent<AnimeShockwave>(),"radius",2.80f);
            Set(first.GetComponent<AnimeShockwave>(),"duration",.30f);
            Schedule(first,0,.34f);
            Transform dome=InstantiateStudy("VFX_Study_BlastDome",root,"05 Open blast dome");
            Set(dome.GetComponent<AnimeShockwave>(),"radius",2.90f);
            Set(dome.GetComponent<AnimeShockwave>(),"duration",.39f);
            Schedule(dome,.034f,.43f);
            Transform roll=InstantiateStudy("VFX_Study_GroundShockwave",root,"06 Ground roll");
            roll.localPosition=Vector3.forward*.05f;roll.localScale=Vector3.one*1.24f;
            Schedule(roll,.072f,2.83f,true);

            var lightning=Asset<Material>(Spear+"Materials/M_AnimeSpearLightning.mat");
            for(int i=0;i<5;i++)
            {
                var branch=Node(root,"07 Propagating ice fork "+(i+1));
                var a=Node(branch,"Blast origin");
                a.localPosition=new Vector3(.10f,-.05f,.35f+i*.05f);
                var b=Node(branch,"Destination");
                Vector2 target=i<3?Dominant[i]*1.25f:Secondary[i-2]*1.18f;
                b.localPosition=new Vector3(target.x,target.y,i%2==0?1.27f+i*.38f:.23f);
                var spark=Fork(branch,"Angular cryo lightning",lightning,311+i*137,.78f,.89f);
                Set(spark,"origin",a);Set(spark,"target",b);
                Schedule(branch,.053f+i*.043f,.35f);
            }

            var debris=Node(root,"08 Radial crystal fragments");
            debris.localPosition=Vector3.forward*.19f;
            var flying=Particles(debris,22,.83f,4.3f,.14f,67,0);
            var mainFX=flying.main;mainFX.maxParticles=24;mainFX.gravityModifier=.45f;
            var renderer=flying.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=Asset<Mesh>(Root+"Materials/FrostShard.asset");
            renderer.sharedMaterial=Asset<Material>(VD+"Materials/M_VD_SemiRealisticIce.mat");
            var rotationFX=flying.rotationOverLifetime;rotationFX.enabled=true;rotationFX.z=new ParticleSystem.MinMaxCurve(-5,7);
            var speed=flying.limitVelocityOverLifetime;speed.enabled=true;speed.limit=2.4f;speed.dampen=.34f;
            Schedule(debris,.106f,1.00f);

            var vapor=InstantiateStudy("VFX_Study_FrozenVapor_V3",root,"09 White residual cold drift");
            vapor.localRotation=Quaternion.Euler(90,0,0);vapor.localScale=Vector3.one*1.18f;
            vapor.localPosition=new Vector3(.34f,-.28f,.04f);
            foreach(var system in vapor.GetComponentsInChildren<ParticleSystem>())
            {
                var main=system.main;main.loop=false;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            }
            Schedule(vapor,.29f,3.29f,true);

            foreach(var source in oldBlast.GetComponentsInChildren<AudioSource>(true))
                Schedule(Clone(source.transform,root),0);

            root.gameObject.AddComponent<CryoDetonationVfx>().Configure(layers.ToArray());
            root.gameObject.SetActive(false);
        }

        private static void ReplaceIce(Transform parent,Vector2[] points,Material ice,bool dominant)
        {
            foreach(Transform child in parent.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            var glacier=Mesh(VD,"VD_Ice_MainGlacier");
            var shard=Mesh(VD,"VD_Ice_SecondaryShard");
            var broken=Mesh(VD,"VD_Ice_BrokenIce");
            float[] heights=dominant?new[]{4.08f,3.20f,2.57f,3.46f}:new[]{1.76f,2.02f,1.55f,1.98f,1.66f,1.25f};
            for(int i=0;i<points.Length;i++)
            {
                var p=points[i];
                Mesh mesh=dominant?i==2?broken:glacier:i%3==0?broken:shard;
                float height=heights[i]/Mathf.Max(.05f,mesh.bounds.size.y);
                float width=(dominant ? .87f:.50f)*(1+i%3*.07f)/Mathf.Max(.05f,mesh.bounds.size.x);
                var pose=Quaternion.Euler(p.y*10-4,i*57+16,-p.x*13+5);
                Panel(parent,(dominant?"Dominant crystal ":"Secondary shard ")+(i+1),mesh,ice,new Vector3(p.x,p.y,0),
                    pose,new Vector3(width,height,width*.87f));
            }
        }

        private static void BuildFractures(Transform root)
        {
            var old=root.GetComponent<MeshRenderer>().sharedMaterial;
            var dark=new Material(old);
            dark.SetColor("_Cavity",new Color(.016f,.026f,.035f));
            dark.SetColor("_Edge",new Color(.09f,.16f,.22f));
            root.GetComponent<MeshRenderer>().sharedMaterial=SaveMaterial("M_AnimeCryoDarkFracture",dark);
            root.GetComponent<MeshFilter>().sharedMesh=FractureMesh(false);
            Set(root.GetComponent<CryoGroundFracture>(),"spreadTime",.26f);
            Set(root.GetComponent<CryoGroundFracture>(),"lift",.012f);
            var energy=new Material(old);
            energy.SetColor("_Edge",new Color(.055f,.52f,.89f));
            var upper=Panel(root,"Selective cyan seams",FractureMesh(true),SaveMaterial("M_AnimeCryoIcySeams",energy),
                Vector3.zero,Quaternion.identity,Vector3.one);
            var driver=upper.gameObject.AddComponent<CryoGroundFracture>();
            Set(driver,"spreadTime",.28f);Set(driver,"lift",.019f);Set(driver,"fadeBegins",.65f);Set(driver,"fadeEnd",2.21f);
        }

        private static Mesh FractureMesh(bool seams)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            Vector2[] ends=Dominant.Concat(Secondary).ToArray();
            for(int i=0;i<ends.Length;i++)
            {
                if(seams && i%3==1) continue;
                Vector2 end=ends[i];
                var normal=new Vector2(-end.y,end.x).normalized;
                float sign=i%2==0?1:-1;
                float width=seams?.017f:.060f;
                Strip(new[]{Vector2.zero,end*.28f+normal*.12f*sign,end*.59f-normal*.13f*sign,end,end*1.45f+normal*.13f*sign},width);
                if(!seams || i%2==0)
                    Strip(new[]{end*.59f-normal*.13f*sign,end*.79f+normal*.17f*sign,end*1.13f+normal*.34f*sign},width*.49f,.41f);
            }
            void Strip(Vector2[] points,float width,float start=0)
            {
                int offset=vertices.Count;
                for(int i=0;i<points.Length;i++)
                {
                    float t=i/(points.Length-1f);
                    Vector2 along=points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(i-1,0)];
                    Vector2 across=new Vector2(-along.y,along.x).normalized;
                    float w=width*(i==points.Length-1?.06f:i%2==0?.88f:1.17f);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Vector2 p=points[i]+across*w*sign;
                        vertices.Add(new Vector3(p.x,p.y,0));
                        uv.Add(new Vector2(Mathf.Lerp(start,.96f,t),(sign+1)*.5f));
                    }
                    int k=offset+i*2;
                    if(i>0) triangles.AddRange(new[]{k-2,k,k+1,k-2,k+1,k-1});
                }
            }
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            string path=Spear+"Meshes/"+(seams?"CryoSelectiveSeams_R2D":"CryoDarkFractures_R2D")+".asset";
            var old=Asset<Mesh>(path);
            if(!old) { AssetDatabase.CreateAsset(mesh,path);return mesh; }
            EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);return old;
        }

        private static Transform InstantiateStudy(string name,Transform parent,string label)
        {
            var node=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(VD+"Prefabs/"+name+".prefab"),parent);
            node.name=label;
            return node.transform;
        }

        private static GameObject Revision(string from,string to,Action<Transform> author)
        {
            var root=Object.Instantiate(CryoVortexStudyBuilder.Prefab(from));
            root.name=to;
            try {author(root.transform);return PrefabUtility.SaveAsPrefabAsset(root,Root+"Prefabs/"+to+".prefab");}
            finally {Object.DestroyImmediate(root);}
        }

        private static AnimationCurve Curve(params (float t,float v)[] points)
        {
            var curve=new AnimationCurve(points.Select(p=>new Keyframe(p.t,p.v)).ToArray());
            for(int i=0;i<curve.length;i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
            }
            return curve;
        }

        private static void Set(Object target,string field,object value)
        {
            var data=new SerializedObject(target);
            var p=data.FindProperty(field);
            if(value is float f) p.floatValue=f;
            else if(value is bool b) p.boolValue=b;
            else if(value is AnimationCurve curve) p.animationCurveValue=curve;
            else p.objectReferenceValue=(Object)value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
