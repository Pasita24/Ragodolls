using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class FrostNovaVfxValidation
    {
        private const string KeyName="Lumenari.NovaVfx";
        private static IEnumerator<float> steps;
        private static float resume;
        private static bool failed;
        static FrostNovaVfxValidation()=>EditorApplication.playModeStateChanged+=Mode;
        public static void BuildAndTest()
        {
            FrostNovaVfxBuilder.Build();
            EditorSceneManager.OpenScene(AnimeSpearStudyBuilder.CombatScene);
            SessionState.SetBool(KeyName,true);
            EditorApplication.EnterPlaymode();
        }
        private static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(KeyName,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                failed=false;resume=0;
                steps=Verify().GetEnumerator();EditorApplication.update+=Step;
            }
            else if(state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(KeyName);
                if(Application.isBatchMode)EditorApplication.Exit(failed?1:0);
            }
        }
        private static void Step()
        {
            if(Time.time<resume)return;
            try
            {
                if(steps.MoveNext()){resume=Time.time+steps.Current;return;}
                Debug.Log("FROST NOVA VISUAL VALIDATION PASSED");
            }
            catch(Exception e){failed=true;Debug.LogException(e);}
            steps.Dispose();EditorApplication.update-=Step;EditorApplication.ExitPlaymode();
        }

        private static IEnumerable<float> Verify()
        {
            Time.captureFramerate=60;
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var motor=player.GetComponent<CharacterController>();
            var combat=player.GetComponent<LumenariCombat>();
            var nova=player.GetComponent<FrostNovaVfx>();
            var shake=player.GetComponent<SpearCameraShake>();
            var camera=Camera.main;
            var settings=InputSystem.settings;
            var inputFocus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            int count=0;float contact=-1;
            var folder=Environment.GetEnvironmentVariable("LUMENARI_NOVA_CAPTURE");
            nova.Presented+=(_,gap)=>{ count++;contact=gap; };
            void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            void Toggle(bool on)
            {
                var selection=new SerializedObject(nova);selection.FindProperty("useNovaV2").boolValue=on;
                selection.ApplyModifiedPropertiesWithoutUndo();
            }
            try
            {
                yield return .25f;
                for(int pass=0;pass<2;pass++)
                {
                    Keys(Key.R);yield return .26f;Keys();
                    Toggle(pass==1);
                    float start=Time.time;
                    Check(combat.TryNova(),"Grounded Nova VFX comparison");
                    bool shatter=false;float emitted=-1;
                    for(int i=0;i<222;i++)
                    {
                        yield return .001f;
                        if(combat.Releases==1 && emitted<0) emitted=Time.time-start;
                        var impact=Object.FindAnyObjectByType<FrostNovaRadialImpact>();
                        if(impact)
                        {
                            if(impact.GetComponentInChildren<Collider>())
                                throw new InvalidOperationException("Nova visual contained a collider");
                            if(Mathf.Abs(impact.VisualRadius-4.5f)>.001f)
                                throw new InvalidOperationException("Original Nova damage radius changed");
                        }
                        shatter|=Object.FindAnyObjectByType<GroundShatterVfx>()!=null;
                        if(i%2==0 && (pass==1 || i<112))
                        {
                            var forward=camera.transform.forward;
                            LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,pass==0?"Before":"Nova");
                            if(Vector3.Angle(forward,camera.transform.forward)>.01f)
                                throw new InvalidOperationException("Camera shake changed aim");
                            if(pass==1 && i>=36 && i<154)
                            {
                                Vector3 p=camera.transform.position;Quaternion q=camera.transform.rotation;
                                camera.transform.position=player.transform.position+new Vector3(4.4f,6.2f,-5.7f);
                                camera.transform.LookAt(player.transform.position+Vector3.up*.63f);
                                LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"Elevated");
                                camera.transform.SetPositionAndRotation(p,q);
                            }
                        }
                    }
                    Check(combat.Releases==1 && Mathf.Abs(emitted-.72f)<.035f,"One Nova on its original windup");
                    Check(count==pass && shatter==(pass==1),"VFX comparison and ground shatter");
                }
                Check(contact<.047f && shake && shake.AcceptedImpulses>0,$"Staff impact and vertical camera impulse, gap {contact:F3} m");
                yield return .24f;
                Check(!Object.FindAnyObjectByType<FrostNovaRadialImpact>() && !Object.FindAnyObjectByType<GroundShatterVfx>(),"Timed cleanup after Nova");
                foreach(var material in AssetDatabase.FindAssets("t:Material",new[]{"Assets/LumenariArena/VFX/GlacialSpear/Materials"})
                    .Select(path=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(path))))
                    if(material && (!material.shader.isSupported || ShaderUtil.ShaderHasError(material.shader)))
                        throw new InvalidOperationException("Shader error: "+material.shader.name);

                Keys(Key.R);yield return .24f;Keys();
                Check(combat.TryNova(),"Starts after reset");
                yield return .16f;
                Teleport(motor,player.transform.position+Vector3.up*2.4f);
                yield return .64f;
                Check(combat.Releases==0 && count==1 && !combat.IsCasting && !GameObject.Find("VFX_FrostNova_Charge_V2(Clone)"),
                    "Losing ground cancels charge and release");
                Keys(Key.R);yield return .27f;Keys();
            }
            finally
            {
                settings.editorInputBehaviorInPlayMode=inputFocus;
                settings.backgroundBehavior=background;
                InputSystem.RemoveDevice(keyboard);
                Time.captureFramerate=0;
            }
            using var original=LumenariNovaReviewSmoke.Verify();
            while(original.MoveNext())yield return original.Current;
        }
    }
}
