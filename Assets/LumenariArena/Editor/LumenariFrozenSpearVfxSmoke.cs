using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    internal static class LumenariFrozenSpearVfxSmoke
    {
        internal static IEnumerator<float> Verify(bool arena,bool cinematic=false)
        {
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var controller=player.GetComponent<CharacterController>();
            var combat=player.GetComponent<LumenariCombat>();
            var fx=player.GetComponent<GlacialSpearVfx>();
            var selected=new SerializedObject(fx);
            selected.FindProperty("useCinematicV3").boolValue=cinematic;
            selected.ApplyModifiedPropertiesWithoutUndo();
            var cape=player.GetComponent<LumenariCapeMotion>();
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
            var folder=System.Environment.GetEnvironmentVariable("LUMENARI_SPEAR_VFX_CAPTURE");
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            var wall=(GameObject)null;
            var releases=0;
            var impacts=0;
            var detonationCount=0;
            var eruptionCount=0;
            fx.Detonation+=_=>detonationCount++;
            fx.IceEruption+=_=>eruptionCount++;
            Vector3 impactPoint=Vector3.zero;
            fx.Released+=_=>releases++;
            fx.Impacted+=p=>{impacts++;impactPoint=p;};
            try
            {
                yield return .2f;
                var definition=AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_GlacialSpear.asset");
                Check(fx.UsesFrozenBeam && definition.damage==40 && definition.castTime==.8f && definition.projectileSpeed==18 &&
                    definition.radius==.23f && definition.cooldown==3 && definition.impulse==19,"Original spear gameplay");
                if (arena)
                {
                    var waves=Object.FindAnyObjectByType<ArenaWaveManager>();
                    var cfg=new SerializedObject(waves);
                    cfg.FindProperty("preparation").floatValue=.10f;
                    cfg.FindProperty("telegraphTime").floatValue=.09f;
                    cfg.ApplyModifiedPropertiesWithoutUndo();
                    Keys(Key.R);yield return .65f;Keys();
                    var enemy=waves.LiveEnemies.First();
                    var motor=enemy.GetComponent<CharacterController>();
                    Teleport(motor,player.transform.position+Vector3.forward*9f);
                    orbit.enabled=false;
                    view.position=player.transform.position+new Vector3(.70f,1.55f,-2.8f);
                    view.LookAt(enemy.AimTarget.position);
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                    yield return .08f;
                    Check(player.GetComponent<LumenariLockOn>().Selected==enemy && combat.TrySpear(),"Spear lock-on");
                    yield return .75f;
                    Teleport(motor,motor.transform.position+Vector3.right*1.7f);
                    yield return .12f;
                    var projectile=Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None).Single(p=>p.SourceTeam==CombatTeam.Player);
                    Vector3 ray=projectile.Direction;
                    Check(releases==1 && combat.Releases==1 &&
                        Vector3.Angle(ray,enemy.AimTarget.position-combat.LastOrigin)<3.5f,"One locked beam aims at release");
                    Teleport(motor,motor.transform.position+Vector3.left*3f);
                    yield return .13f;
                    Check(projectile && Vector3.Angle(projectile.Direction,ray)<.01f,"Beam remains straight");
                    Keys(Key.R);yield return .24f;
                    Check(!Object.FindAnyObjectByType<GlacialSpearBeamVfx>() && !GameObject.Find("ReleaseBurst"),
                        "Arena reset clears beam and release audio");
                    yield break;
                }

                var spawn=player.transform.position;
                orbit.enabled=false;
                view.position=spawn+new Vector3(1.08f,1.78f,-3.15f);
                view.LookAt(spawn+new Vector3(1.18f,0f,4.25f));
                Check(combat.TrySpear(),"Ground spear begins");
                var charge=GameObject.Find(cinematic ? "VFX_GlacialSpear_Charge_V3(Clone)" : "VFX_GlacialSpear_Charge_V2(Clone)");
                Check(charge && charge.GetComponentInChildren<AudioSource>().clip,"Editable charge and audio");
                float began=Time.time;
                int peakParticles=0,peakObjects=0,activePillars=0;float releaseAt=-1,impactAt=-1;
                bool burst=false,grew=false,dissolved=false,light=false,vortex=false,cracks=false,recoil=false;
                float blastAt=-1,eruptAt=-1;
                for (int i=0;i<(cinematic ? 297 : 238);i++)
                {
                    yield return .014f;
                    if(releases==1 && releaseAt<0) releaseAt=Time.time-began;
                    if(impacts==1 && impactAt<0) impactAt=Time.time-began;
                    if(detonationCount==1 && blastAt<0) blastAt=Time.time-began;
                    if(eruptionCount==1 && eruptAt<0) eruptAt=Time.time-began;
                    if(cinematic)
                    {
                        recoil |= cape.SpearRecoilWeight>.20f;
                        light |= Object.FindObjectsByType<CryoLightPulse>(FindObjectsSortMode.None)
                            .Any(p=>p.GetComponent<Light>().enabled && p.GetComponent<Light>().intensity>.2f);
                    }
                    var beam=Object.FindAnyObjectByType<GlacialSpearBeamVfx>();
                    if (beam)
                    {
                        var geometry=beam.transform.Find("BeamGeometry");
                        float travelled=Vector3.Distance(beam.transform.position,combat.LastOrigin);
                        Check(geometry.localScale.z <= travelled+.08f && !charge.activeSelf,"Beam respects distance travelled");
                        burst=true;
                    }
                    var effect=Object.FindAnyObjectByType<GlacialSpearImpactVfx>();
                    if (effect)
                    {
                        if(cinematic)
                        {
                            vortex |= effect.GetComponentInChildren<CryoVortexVfx>()!=null && detonationCount==0;
                            cracks |= effect.GetComponentInChildren<CryoGroundFracture>()!=null && detonationCount==1;
                        }
                        activePillars=Mathf.Max(activePillars,effect.VisibleFormationCount);
                        Check(!effect.GetComponentInChildren<Collider>(),"Pillars have no colliders");
                        var giant=effect.transform.Find("GiantIcePillars");
                        if (giant.GetChild(0).localScale.y>3)
                            grew=true;
                        if (grew && Time.time-began>(cinematic ? 4.14f : 3.75f))
                        {
                            var block=new MaterialPropertyBlock();
                            giant.GetChild(0).GetComponent<Renderer>().GetPropertyBlock(block);
                            dissolved=block.GetFloat("_Dissolve")>.8f;
                        }
                    }
                    var temporary=GameObject.Find("Active Combat Effects").transform;
                    peakParticles=Mathf.Max(peakParticles,temporary.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount)
                        +charge.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount));
                    peakObjects=Mathf.Max(peakObjects,temporary.GetComponentsInChildren<Transform>().Length-1+
                        charge.GetComponentsInChildren<Transform>().Length);
                    if (i%2==0)
                        LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"Ground");
                }
                Debug.Log($"Spear capture cues: release {releaseAt:F3}s, impact {impactAt:F3}s, detonation {blastAt:F3}s, eruption {eruptAt:F3}s");
                if(cinematic)
                    Check(vortex && light && cracks && recoil && detonationCount==1 && eruptionCount==1 &&
                        Mathf.Abs(blastAt-impactAt-.45f)<.035f && Mathf.Abs(eruptAt-blastAt-.07f)<.035f,
                        $"Cinematic phase order and recoil: vortex {vortex}, light {light}, cracks {cracks}, recoil {recoil}, blast {blastAt:F2}, eruption {eruptAt:F2}");
                Check(Mathf.Abs(releaseAt-.80f)<.035f && impactAt>releaseAt,"Single release matches the existing 0.80 s clock");
                Debug.Log($"Spear peak isolated shot: {peakParticles} particles, {peakObjects} active transforms, {activePillars} anchored crystals");
                Check(burst && releases==1 && combat.Releases==1 && activePillars>=16 && grew && dissolved &&
                    impacts==1 && impactPoint.y<.22f,"One floor hit grows and dissolves the floor formation");
                yield return .45f;
                Check(!Object.FindAnyObjectByType<GlacialSpearImpactVfx>() && !GameObject.Find("SFX_Residual") && !Object.FindAnyObjectByType<CryoLightPulse>(),"Floor effect, audio and lights expire");

                Keys(Key.R);yield return .25f;Keys();
                Check(combat.TrySpear(),"Charge starts for cancel");
                yield return .29f;
                Check(combat.TryDodge(Vector3.right),"Spear cancelled by dodge");
                yield return .59f;
                Check(!charge.activeSelf && combat.Releases==0 && releases==1,"Cancel clears charge and does not release");

                Keys(Key.R);yield return .25f;Keys();
                orbit.enabled=true;
                Keys(Key.Space);yield return .69f;Keys();
                Teleport(controller,new Vector3(0,6,-6));
                yield return .15f;
                orbit.enabled=false;
                var air=player.transform.position;
                view.position=air+new Vector3(.73f,1.5f,-2.8f);
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name="Spear Impact Test Surface";
                wall.transform.position=air+new Vector3(0,1.4f,5.5f);
                wall.transform.localScale=new Vector3(7,5,.25f);
                view.LookAt(wall.transform.position);
                Check(player.Mode==LumenariPlayerController.MovementMode.Flying && combat.TrySpear(),"Wall test fires from Hover");
                yield return cinematic ? 1.48f : 1.18f;
                var onWall=Object.FindAnyObjectByType<GlacialSpearImpactVfx>();
                Check(onWall && onWall.VisibleFormationCount>0 && onWall.VisibleFormationCount<=8 &&
                    impacts==2 && Mathf.Abs(impactPoint.z-wall.transform.position.z)<.22f,"Reduced formation on actual wall");
                Object.Destroy(wall);

                Keys(Key.R);yield return .24f;Keys();
                Check(!Object.FindAnyObjectByType<GlacialSpearImpactVfx>() && !GameObject.Find("SFX_Residual"),
                    "Reset clears wall crystals and audio");
                orbit.enabled=true;
                Keys(Key.Space);yield return .69f;Keys();
                Teleport(controller,new Vector3(0,6,-6));
                yield return .15f;
                orbit.enabled=false;
                air=player.transform.position;
                var target=Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None)
                    .Single(x=>x.name=="Ice Bolt Target 2");
                target.transform.position=air+new Vector3(0,.7f,6.5f);
                Physics.SyncTransforms();
                var health=target.GetComponent<HealthComponent>();
                int damageEvents=0;
                health.Damaged+=_=>damageEvents++;
                health.Configure(40f);
                view.position=air+new Vector3(.65f,1.64f,-2.70f);
                view.LookAt(target.transform.position+Vector3.up*1.1f);
                Check(combat.TrySpear(),"Aerial target cast starts");
                yield return cinematic ? 1.43f : 1.25f;
                var inAir=Object.FindAnyObjectByType<GlacialSpearImpactVfx>();
                Check(inAir && inAir.VisibleFormationCount==0 && impacts==3 && health.IsDead && target.IsPhysical && damageEvents==1,
                    "Aerial character receives original damage and ragdoll with no floating pillars");
                Keys(Key.R);yield return .24f;
                Check(combat.Releases==0 && !Object.FindAnyObjectByType<GlacialSpearImpactVfx>() && !charge.activeSelf,
                    "Final reset clears all spear objects and audio");
            }
            finally
            {
                if(wall) Object.Destroy(wall);
                Time.captureFramerate=0;
                input.editorInputBehaviorInPlayMode=focus;
                input.backgroundBehavior=background;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }
        }
    }
}
