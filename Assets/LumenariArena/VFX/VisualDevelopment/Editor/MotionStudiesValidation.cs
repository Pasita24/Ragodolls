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
    internal static class MotionStudiesValidation
    {
        private const string RunKey="Lumenari.MotionStudies.Running";
        private const string FailKey="Lumenari.MotionStudies.Failed";
        private static readonly string[] names={"Lightning","QuarterSpeed","Smoke","SmokeSide","VaporAbove","ParticlesLit"};
        private static Camera camera;
        private static VisualDevelopmentLab lab;
        private static RenderTexture target;
        private static Texture2D image;
        private static int study,frame,maxParticles;
        private static bool[] observed;
        private static string folder;

        static MotionStudiesValidation() => EditorApplication.playModeStateChanged+=OnPlayState;

        public static void BuildAndValidate()
        {
            MotionStudiesBuilder.Build();
            Validate();
        }

        public static void Validate()
        {
            EditorSceneManager.OpenScene(MotionStudiesBuilder.ScenePath);
            SessionState.SetBool(RunKey,true);
            SessionState.SetBool(FailKey,false);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunKey,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
                camera=Object.FindAnyObjectByType<Camera>();
                folder=Environment.GetEnvironmentVariable("LUMENARI_MOTION_CAPTURE");
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                target=RenderTexture.GetTemporary(768,432,24,RenderTextureFormat.ARGB32);
                image=new Texture2D(768,432,TextureFormat.RGB24,false);
                study=frame=maxParticles=0;
                observed=new bool[names.Length];
                EditorApplication.update+=Step;
            }
            if (state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(RunKey);
                if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(FailKey,false)?1:0);
            }
        }

        private static void Step()
        {
            try
            {
                bool electricity=study<2;
                if (frame==0)
                {
                    lab.Show(electricity?1:3);
                    lab.SetAngle(study==3?72:study==4?-18:0,study==4?63:study==3?16:10);
                    lab.SetBloom(false);
                    lab.SetLight(0);
                    if (study==5)
                    {
                        var station=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                            .Single(obj=>obj.name=="04 Cinematic Smoke").transform;
                        station.Find("VFX_Study_DarkSmoke_V2").gameObject.SetActive(false);
                        station.Find("VFX_Study_DarkSmoke_ParticlesLit").gameObject.SetActive(true);
                    }
                    foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                        foreach (Material material in renderer.sharedMaterials.Where(m=>m))
                            if (!material.shader.isSupported || ShaderUtil.ShaderHasError(material.shader))
                                throw new InvalidOperationException("Unsupported shader: "+material.shader.name);
                }

                if (electricity)
                {
                    float time=frame*(study==0?1f:0.25f)/30;
                    foreach (var bolt in Object.FindObjectsByType<LightningPropagation>(FindObjectsSortMode.None))
                    {
                        bolt.Sample(time);
                        var renderer=bolt.GetComponent<Renderer>();
                        var block=new MaterialPropertyBlock();
                        renderer.GetPropertyBlock(block);
                        float progress=block.GetVector("_Travel").x;
                        observed[study]|=renderer.enabled && progress>.09f && progress<.9f;
                    }
                    foreach (var old in Object.FindObjectsByType<LightningStudyPulse>(FindObjectsSortMode.None))
                        old.Sample(time);
                }
                else
                {
                    float time=frame/30f;
                    int particles=0;
                    foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                    {
                        p.Simulate(time,false,true);
                        particles+=p.particleCount;
                        observed[study]|=p.particleCount>0 &&
                            (p.name=="Core Smoke" || p.name=="Cold ground bank" || p.name=="URP Particles Lit reference");
                    }
                    maxParticles=Mathf.Max(maxParticles,particles);
                    foreach (var light in Object.FindObjectsByType<SmokeStudyLight>(FindObjectsSortMode.None))
                        light.Sample(time);
                }

                var previous=RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                    if (!string.IsNullOrEmpty(folder))
                    {
                        RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,768,432),0,0,false);
                        image.Apply();
                        File.WriteAllBytes(Path.Combine(folder,$"{names[study]}_{frame:000}.png"),image.EncodeToPNG());
                    }
                }
                finally { RenderTexture.active=previous; }

                int length=study==0?52:study==1?46:study==2?91:study==3?40:study==4?54:38;
                if (++frame<length) return;
                frame=0;
                if (++study<names.Length) return;
                if (observed.Any(seen=>!seen)) throw new InvalidOperationException("Inactive study.");
                Debug.Log("Motion studies rendered in URP, partial lightning and volumetric flipbook playback observed. Peak smoke-study particle count including legacy: "+maxParticles);
                Finish();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SessionState.SetBool(FailKey,true);
                Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update-=Step;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
            EditorApplication.ExitPlaymode();
        }
    }
}
