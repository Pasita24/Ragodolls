using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace LumenariArena.VisualDevelopment
{
    [InitializeOnLoad]
    internal static class PyroStudiesValidation
    {
        private const string Running="Lumenari.PyroStudies.Running";
        private const string Failed="Lumenari.PyroStudies.Failed";
        private static readonly (string label,int frames,float rate,float yaw,float pitch,bool cyan)[] Shots={
            ("White",85,1,0,12,false),("Cyan",85,1,0,12,true),
            ("Reduced",81,.25f,24,18,true),("Lateral",71,1,68,15,true),("Elevated",74,1,-20,55,true)};
        private static readonly Vector3[] Cardinal={Vector3.right,Vector3.up,Vector3.forward,Vector3.left,Vector3.down,Vector3.back};
        private static Camera camera;
        private static VisualDevelopmentLab lab;
        private static RenderTexture target;
        private static Texture2D image;
        private static Transform station,dark,vapor;
        private static string path;
        private static int shot,frame,peakDark,peakVapor;
        private static bool alive;
        private static readonly HashSet<Shader> checkedShaders=new HashSet<Shader>();

        static PyroStudiesValidation() => EditorApplication.playModeStateChanged+=State;

        public static void BuildAndValidate()
        {
            PyroStudiesBuilder.Build();
            Validate();
        }

        public static void Validate()
        {
            EditorSceneManager.OpenScene(PyroStudiesBuilder.ScenePath);
            foreach(string asset in AssetDatabase.GetAllAssetPaths().Where(p=>p.IndexOf("SixWay",StringComparison.OrdinalIgnoreCase)>=0 &&
                p.StartsWith("Packages/")))
                Debug.Log("Native Six Way asset: "+asset);
            SessionState.SetBool(Running,true);
            SessionState.SetBool(Failed,false);
            EditorApplication.EnterPlaymode();
        }

        private static void State(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Running,false)) return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                path=Environment.GetEnvironmentVariable("LUMENARI_PYRO_CAPTURE");
                if(!string.IsNullOrEmpty(path)) Directory.CreateDirectory(path);
                lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
                camera=Object.FindAnyObjectByType<Camera>();
                station=GameObject.Find("04 Cinematic Smoke")?.transform;
                if(!station)
                    station=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                        .Single(obj=>obj.name=="04 Cinematic Smoke").transform;
                dark=station.Find(PyroStudiesBuilder.Dark);
                vapor=station.Find(PyroStudiesBuilder.Vapor);
                target=RenderTexture.GetTemporary(768,432,24,RenderTextureFormat.ARGB32);
                image=new Texture2D(768,432,TextureFormat.RGB24,false);
                checkedShaders.Clear();
                shot=frame=peakDark=peakVapor=0;alive=false;
                EditorApplication.update+=Step;
            }
            else if(state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                if(Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Failed,false)?1:0);
            }
        }

        private static void Step()
        {
            try
            {
                var current=Shots[shot];
                if(frame==0)
                {
                    lab.Show(3);lab.SetBloom(false);lab.SetLight(0);lab.SetAngle(current.yaw,current.pitch);
                    foreach(var renderer in station.GetComponentsInChildren<ParticleSystemRenderer>())
                        Check(renderer.sharedMaterial.shader);
                }
                float sample=frame/30f*current.rate;
                foreach(var particle in station.GetComponentsInChildren<ParticleSystem>())
                    particle.Simulate(sample,false,true);
                foreach(var light in station.GetComponentsInChildren<SmokeStudyLight>())
                    light.Sample(current.cyan?sample:0);
                peakDark=Mathf.Max(peakDark,Count(dark));
                peakVapor=Mathf.Max(peakVapor,Count(vapor));
                alive|=Count(dark)>0 && Count(vapor)>0;
                Capture($"{current.label}_{frame:000}");

                if(++frame<current.frames) return;
                frame=0;
                if(++shot<Shots.Length) return;

                CompareMaterials();
                if(!alive || peakDark>6 || peakVapor>4) throw new InvalidOperationException("Unexpected pyro particle counts");
                Debug.Log($"Pyro URP passed: {peakDark} dark particles + {peakVapor} vapor, five motion views and six light poles.");
                Done();
            }
            catch(Exception error)
            {
                Debug.LogException(error);SessionState.SetBool(Failed,true);Done();
            }
        }

        private static void CompareMaterials()
        {
            lab.SetAngle(0,12);
            foreach(Transform item in new[]{dark,vapor,station.Find("VFX_Study_DarkSmoke_V2")})
                item.gameObject.SetActive(false);
            var reference=station.Find("VFX_Study_DarkSmoke_ParticlesLit");
            reference.gameObject.SetActive(true);
            var old=reference.GetComponentInChildren<ParticleSystem>();
            old.Simulate(.80f,false,true);
            Capture("V2Individual_000");
            reference.gameObject.SetActive(false);

            dark.gameObject.SetActive(true);
            foreach(Transform child in dark) child.gameObject.SetActive(child.name=="Explosion Core");
            var core=dark.GetComponentInChildren<ParticleSystem>();
            var renderer=core.GetComponent<ParticleSystemRenderer>();
            var settings=core.textureSheetAnimation;
            settings.frameOverTime=7.01f/36;
            core.Simulate(.54f,false,true);
            var block=new MaterialPropertyBlock();
            for(int index=0;index<Cardinal.Length;index++)
            {
                Vector3 direction=Cardinal[index];
                block.SetVector("_WhiteOverride",new Vector4(direction.x,direction.y,direction.z,1));
                renderer.SetPropertyBlock(block);
                Capture($"Direction_{index:000}");
            }
            block.Clear();
            renderer.SetPropertyBlock(block);
            Capture("SingleSixWay_000");
            block.SetFloat("_NativeReference",1);
            renderer.SetPropertyBlock(block);
            Capture("SingleNativeURPSixWay_000");
            block.Clear();
            renderer.SetPropertyBlock(block);

            // Native Particles Lit on the same frame projection and alpha in the same renderer.
            // The reference PNG repeats the white surface response in RGB instead of packing axes.
            Material original=renderer.sharedMaterial;
            var lit=new Material(old.GetComponent<ParticleSystemRenderer>().sharedMaterial);
            lit.SetTexture("_BaseMap",PyroStudiesBuilder.Atlas("T_VD_Pyro_WhiteReference_V3"));
            renderer.sharedMaterial=lit;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV,ParticleSystemVertexStream.UV2,ParticleSystemVertexStream.AnimBlend});
            settings.numTilesX=settings.numTilesY=1;
            settings.frameOverTime=0;
            core.Simulate(.54f,false,true);
            Check(lit.shader);
            Capture("SingleParticlesLit_000");
            renderer.sharedMaterial=original;
            Object.Destroy(lit);
        }

        private static int Count(Transform item) => item.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount);

        private static void Check(Shader shader)
        {
            if(checkedShaders.Add(shader) && (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader)))
                throw new InvalidOperationException("Shader failure: "+shader);
        }

        private static void Capture(string name)
        {
            var prior=RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                if(string.IsNullOrEmpty(path)) return;
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,768,432),0,0,false);image.Apply();
                File.WriteAllBytes(Path.Combine(path,name+".png"),image.EncodeToPNG());
            }
            finally {RenderTexture.active=prior;}
        }

        private static void Done()
        {
            EditorApplication.update-=Step;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
            EditorApplication.ExitPlaymode();
        }
    }
}

