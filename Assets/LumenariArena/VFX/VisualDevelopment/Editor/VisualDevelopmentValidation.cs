using System;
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
    internal static class VisualDevelopmentValidation
    {
        private const string Running="Lumenari.VisualDevelopment.Capture";
        private const string Failed="Lumenari.VisualDevelopment.Failed";
        private const int FramesPerStudy=58;
        private static int frame,station;
        private static VisualDevelopmentLab lab;
        private static Camera camera;
        private static string folder;
        private static RenderTexture surface;
        private static Texture2D image;
        private static bool smokeObserved,lightningObserved;

        static VisualDevelopmentValidation() => EditorApplication.playModeStateChanged+=OnMode;

        public static void BuildAndValidate()
        {
            VisualDevelopmentBuilder.Build();
            EditorSceneManager.OpenScene(VisualDevelopmentBuilder.ScenePath);
            SessionState.SetBool(Running,true);
            SessionState.SetBool(Failed,false);
            EditorApplication.EnterPlaymode();
        }

        private static void OnMode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Running,false))
                return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                camera=Object.FindAnyObjectByType<Camera>();
                lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
                folder=Environment.GetEnvironmentVariable("LUMENARI_VD_CAPTURE");
                if(!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                station=frame=0;
                smokeObserved=lightningObserved=false;
                Time.captureFramerate=30;
                surface=RenderTexture.GetTemporary(768,432,24,RenderTextureFormat.ARGB32);
                image=new Texture2D(768,432,TextureFormat.RGB24,false);
                EditorApplication.update+=Step;
            }
            else if(state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                if(Application.isBatchMode)
                    EditorApplication.Exit(SessionState.GetBool(Failed,false)?1:0);
            }
        }

        private static void Step()
        {
            try
            {
                if(frame==0)
                {
                    lab.Show(station);
                    lab.SetBloom(false);
                    lab.SetLight(0);
                }

                if(station==0)
                {
                    float t=frame/(FramesPerStudy-1f);
                    lab.SetAngle(Mathf.Lerp(-21,31,t),Mathf.Lerp(13,22,t));
                    if(frame==24) lab.SetLight(1);
                    if(frame==45) lab.SetLight(2);
                }
                else if(station==1)
                {
                    if(frame==31) lab.SetBloom(true);
                    foreach(var effect in Object.FindObjectsByType<LightningStudyPulse>(FindObjectsSortMode.None))
                    {
                        effect.Sample(frame/30f);
                        lightningObserved |= effect.GetComponent<Renderer>().enabled;
                    }
                }
                else if(station==2)
                {
                    if(frame==31) lab.SetBloom(true);
                    lab.SetAngle(Mathf.Lerp(-27,17,frame/(FramesPerStudy-1f)),10f);
                }
                else if(station==3)
                {
                    smokeObserved |= Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
                        .Any(p=>p.name=="Rising turbulent lobes" && p.particleCount>0);
                }

                var before=RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=surface});
                    if(!string.IsNullOrEmpty(folder))
                    {
                        RenderTexture.active=surface;
                        image.ReadPixels(new Rect(0,0,768,432),0,0,false);
                        image.Apply();
                        File.WriteAllBytes(Path.Combine(folder,$"Study_{station+1}_{frame:000}.png"),image.EncodeToPNG());
                    }
                }
                finally {RenderTexture.active=before;}

                if(++frame<FramesPerStudy)
                    return;

                foreach(var shader in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                    .SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.shader).Distinct())
                    if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Visual Development shader failed: "+(shader ? shader.name : "(missing)"));
                frame=0;
                if(++station<4)
                    return;

                if(!smokeObserved || !lightningObserved)
                    throw new InvalidOperationException($"Study activation smoke={smokeObserved}, lightning={lightningObserved}");
                ValidateAssets();
                Debug.Log("Visual Development URP smoke passed: four stations, lightning, particles and editable materials.");
                Finish();
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                SessionState.SetBool(Failed,true);
                Finish();
            }
        }

        private static void ValidateAssets()
        {
            const string path="Assets/LumenariArena/VFX/VisualDevelopment/";
            var ice=AssetDatabase.LoadAssetAtPath<Material>(path+"Materials/M_VD_SemiRealisticIce.mat");
            var energy=AssetDatabase.LoadAssetAtPath<Material>(path+"Materials/M_VD_EnergyBrush.mat");
            var smoke=AssetDatabase.LoadAssetAtPath<Material>(path+"Materials/M_VD_DarkSmoke.mat");
            foreach(var m in new[]{ice,energy,smoke})
            {
                using var test=new MaterialScope(m);
                test.Value.SetFloat("_Dissolve",.63f);
                if(Mathf.Abs(test.Value.GetFloat("_Dissolve")-.63f)>.001f)
                    throw new InvalidOperationException("Dissolve property unavailable on "+m.name);
            }
            if(!ice.GetTexture("_Normal") || !energy.GetTexture("_Flow") || !smoke.GetTexture("_Atlas"))
                throw new InvalidOperationException("Missing study texture.");
            foreach(string name in new[]{"SemiRealisticIce","AnimeLightning","EnergyRibbon","EnergyRing",
                "EnergySphere","DarkSmoke","FrozenVapor"})
                if(!AssetDatabase.LoadAssetAtPath<GameObject>(path+"Prefabs/VFX_Study_"+name+".prefab"))
                    throw new InvalidOperationException("Missing original study prefab: "+name);
        }

        private sealed class MaterialScope : IDisposable
        {
            public Material Value { get; }
            public MaterialScope(Material original)=>Value=new Material(original);
            public void Dispose()=>Object.DestroyImmediate(Value);
        }

        private static void Finish()
        {
            Time.captureFramerate=0;
            EditorApplication.update-=Step;
            if(surface) RenderTexture.ReleaseTemporary(surface);
            if(image) Object.DestroyImmediate(image);
            EditorApplication.ExitPlaymode();
        }
    }
}
