using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    internal static class LumenariIceBoltVfxSmoke
    {
        internal static IEnumerator<float> Verify(bool arena)
        {
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat=player.GetComponent<LumenariCombat>();
            var controller=player.GetComponent<CharacterController>();
            var fx=player.GetComponent<IceBoltVfx>();
            var orbit=Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera=Camera.main;
            var view=camera.transform;
            var input=InputSystem.settings;
            var focus=input.editorInputBehaviorInPlayMode;
            var background=input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            Time.captureFramerate=60;
            var folder=System.Environment.GetEnvironmentVariable("LUMENARI_ICE_CAPTURE");
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            var frame=0;
            GameObject wall=null;
            try
            {
                yield return .2f;
                Check(fx && fx.UsesLayeredEffects,"Layered Ice Bolt is enabled");
                var spell=AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_IceBolt.asset");
                Check(spell.damage==15 && spell.radius==.13f && spell.projectileSpeed==25 && spell.castTime==.2f,
                    "Original Ice Bolt parameters");

                if (arena)
                {
                    var waves=Object.FindAnyObjectByType<ArenaWaveManager>();
                    var serialized=new SerializedObject(waves);
                    serialized.FindProperty("preparation").floatValue=.12f;
                    serialized.FindProperty("telegraphTime").floatValue=.09f;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    Keys(Key.R);yield return .67f;Keys();
                    var enemy=waves.LiveEnemies.First();
                    var motor=enemy.GetComponent<CharacterController>();
                    Teleport(motor,player.transform.position+Vector3.forward*8);
                    orbit.enabled=false;
                    view.position=player.transform.position+new Vector3(.65f,1.6f,-3f);
                    view.LookAt(enemy.AimTarget.position);
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                    yield return .08f;
                    Check(player.GetComponent<LumenariLockOn>().Selected==enemy,"Layered Arena bolt targets Lock-on enemy");
                    Check(combat.TryIceBolt(),"Arena Ice Bolt starts");
                    yield return .12f;
                    Teleport(motor,motor.transform.position+Vector3.right*1.2f);
                    yield return .12f;
                    var bolt=Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                        .Single(p=>p.SourceTeam==CombatTeam.Player);
                    var heading=bolt.Direction;
                    Check(combat.Releases==1 && Vector3.Angle(heading,enemy.AimTarget.position-combat.LastOrigin)<2.6f,
                        "Styled projectile samples aim at release");
                    Teleport(motor,motor.transform.position+Vector3.left*3f);
                    yield return .09f;
                    Check(bolt && Vector3.Angle(bolt.Direction,heading)<.01f,"Styled projectile remains straight");
                    Keys(Key.R);yield return .24f;
                    Check(!Object.FindAnyObjectByType<MagicProjectile>() && !Object.FindAnyObjectByType<IceBoltTravelVfx>(),
                        "Arena reset clears the bolt");
                    yield break;
                }

                var target=Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None)
                    .Single(p=>p.name=="Ice Bolt Target 2");
                var health=target.GetComponent<HealthComponent>();
                var targetPoint=target.transform.position+Vector3.up*1.08f;
                var originalHealth=health.Current;
                orbit.enabled=false;
                view.position=player.transform.position+new Vector3(1.1f,1.67f,-3.1f);
                view.LookAt(targetPoint);
                Check(combat.TryIceBolt(),"Ground bolt begins");
                var formation=player.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="CrystalFormation");
                var layerRoot=formation.parent;
                var legacy=player.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Ice Bolt Charge Gem");
                bool formed=false, travelled=false, impacted=false;
                int peakParticles=0;
                for(int i=0;i<67;i++)
                {
                    yield return .014f;
                    if (formation.gameObject.activeInHierarchy && combat.InWindup)
                        formed=true;
                    if (Object.FindAnyObjectByType<IceBoltTravelVfx>())
                    {
                        Check(!layerRoot.gameObject.activeSelf && !legacy.gameObject.activeSelf,"One crystal at release");
                        travelled=true;
                    }
                    impacted|=GameObject.Find("VFX_IceBolt_Impact_V2(Clone)") != null;
                    peakParticles=Mathf.Max(peakParticles,Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
                        .Where(p=>p.transform.root.name=="Active Combat Effects" || p.transform.IsChildOf(layerRoot))
                        .Sum(p=>p.particleCount));
                    Capture(camera,folder,frame++);
                }
                Debug.Log($"Ice Bolt peak particles in isolated test: {peakParticles}");
                Check(formed && travelled && impacted && combat.Releases==1 && Mathf.Approximately(health.Current,originalHealth-15),
                    "Ground presentation and one physical hit");
                yield return .7f;
                Check(!GameObject.Find("VFX_IceBolt_Impact_V2(Clone)") && !GameObject.Find("EnergyTrail") &&
                    !GameObject.Find("ReleaseGlint"),"Residual objects expire");

                Check(combat.TryIceBolt(),"Consecutive bolt starts");
                yield return .10f;
                Check(combat.TryDodge(Vector3.left),"Dodge cancels charge");
                yield return .25f;
                Check(!layerRoot.gameObject.activeSelf && combat.Releases==1,"Cancellation clears charge with no launch");
                Keys(Key.R);yield return .23f;Keys();
                orbit.enabled=true;
                Keys(Key.Space);yield return .68f;Keys();
                orbit.enabled=false;
                view.position=player.transform.position+new Vector3(.65f,1.2f,-2.85f);
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name="VFX validation wall";
                wall.transform.position=player.transform.position+new Vector3(0,1.03f,3.5f);
                wall.transform.localScale=new Vector3(5,4,.3f);
                view.LookAt(wall.transform.position);
                Check(player.Mode==LumenariPlayerController.MovementMode.Flying && combat.TryIceBolt(),"Hover Ice Bolt starts");
                yield return .41f;
                Check(combat.Releases==1 && GameObject.Find("VFX_IceBolt_Impact_V2(Clone)"),"Hover bolt impacts the wall");
                Object.Destroy(wall);
                yield return .31f;
                Teleport(controller,new Vector3(0,8,-7));
                view.position=player.transform.position+new Vector3(.8f,1.5f,-3.1f);
                view.rotation=Quaternion.Euler(-5,0,0);
                Keys(Key.W,Key.LeftShift);
                yield return .79f;
                Check(player.ActualVelocity.magnitude>7 && combat.TryIceBolt(),$"Fast flight bolt starts at {player.ActualVelocity.magnitude:F1} m/s");
                yield return .24f;
                Check(combat.Releases==2 && Object.FindAnyObjectByType<IceBoltTravelVfx>(),"Fast flight releases once");
                Keys(Key.R);yield return .26f;
                Check(!Object.FindAnyObjectByType<IceBoltTravelVfx>() && !GameObject.Find("EnergyTrail") &&
                    !layerRoot.gameObject.activeSelf && combat.Releases==0,"Reset clears travel, linger, and charge");
            }
            finally
            {
                if (wall) Object.Destroy(wall);
                Time.captureFramerate=0;
                input.editorInputBehaviorInPlayMode=focus;
                input.backgroundBehavior=background;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }
        }

        internal static void Capture(Camera camera,string folder,int index,string prefix="Bolt")
        {
            if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                return;
            Directory.CreateDirectory(folder);
            const int width=640,height=360;
            var target=RenderTexture.GetTemporary(width,height,24);
            var previous=RenderTexture.active;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination=target });
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,width,height),0,0,false);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder,$"{prefix}_{index:000}.png"),image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
