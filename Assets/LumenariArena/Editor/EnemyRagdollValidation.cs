using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class EnemyRagdollValidation
    {
        private const string Session = "Lumenari.EnemyRagdoll";
        private static IEnumerator<float> steps;
        private static float resume;
        private static bool failed;
        static EnemyRagdollValidation() => EditorApplication.playModeStateChanged += OnMode;
        public static void Lab() => Start("RagdollEnemyLab");
        public static void Arena() => Start("Arena");
        private static void Start(string scene)
        {
            EditorSceneManager.OpenScene("Assets/LumenariArena/Scenes/Lumenari_"+scene+".unity");
            SessionState.SetString(Session,scene);
            EditorApplication.EnterPlaymode();
        }

        private static void OnMode(PlayModeStateChange state)
        {
            var scene = SessionState.GetString(Session,"");
            if (scene.Length == 0) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                steps = scene == "Arena" ? LumenariArenaSmoke.Verify() : VerifyLab().GetEnumerator();
                EditorApplication.update += Step;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(Session);
                if (Application.isBatchMode) EditorApplication.Exit(failed ? 1 : 0);
            }
        }

        private static void Step()
        {
            if (Time.time < resume) return;
            try
            {
                if (steps.MoveNext()) { resume=Time.time+steps.Current; return; }
                Debug.Log("RAGDOLL ENEMY DIRECTED VALIDATION PASSED");
            }
            catch (Exception error) { failed=true; Debug.LogException(error); }
            steps.Dispose();
            EditorApplication.update -= Step;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerable<float> VerifyLab()
        {
            Time.captureFramerate=60;
            yield return .28f;
            var combat=Object.FindAnyObjectByType<LumenariCombat>();
            var actors=Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)
                .ToDictionary(actor=>actor.GetComponent<RagdollTarget>().Method);
            Check(actors.Count==4,"Four enemy families present");
            foreach(var actor in actors.Values) actor.ConfigureWave(55,8,13,20,1,1);
            var bolt=AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_IceBolt.asset");
            var spear=AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_GlacialSpear.asset");
            void Shoot(EnemyAI enemy,SpellDefinition spell)
            {
                var point=enemy.transform.position+new Vector3(0,1.08f,-1.4f);
                var shot=new GameObject("Directed spell "+spell.name).AddComponent<MagicProjectile>();
                shot.transform.position=point;
                shot.Launch(spell,combat.transform,combat,Vector3.forward,Physics.DefaultRaycastLayers);
            }

            var partial=actors[RagdollTarget.Technique.Partial];
            Shoot(partial,bolt);
            yield return .12f;
            var partialRag=partial.GetComponent<RagdollTarget>();
            Check(partial.Health.Current==40 && partialRag.HasPartialMotion && !partialRag.IsPhysical,
                "Ice Bolt activates a single physical region while alive");
            Check(partial.GetComponentsInChildren<Rigidbody>().Count(b=>!b.isKinematic)==1,"One physical forearm");
            yield return .55f;
            Check(!partialRag.HasPartialMotion && partial.GetComponentsInChildren<Rigidbody>().All(b=>b.isKinematic),
                "Partial smoothly returns to the controlled pose");

            var standard=actors[RagdollTarget.Technique.Standard];
            standard.Health.Configure(15);
            Shoot(standard,bolt);
            yield return .17f;
            var passive=standard.GetComponent<RagdollTarget>();
            Check(standard.Health.IsDead && passive.IsPhysical &&
                standard.GetComponentsInChildren<Rigidbody>().All(b=>!b.isKinematic && b.useGravity),
                "Lethal Ice Bolt activates the entire Standard ragdoll");

            var breakable=actors[RagdollTarget.Technique.Breakable];
            breakable.Health.Configure(40);
            int joints=breakable.GetComponentsInChildren<CharacterJoint>().Length;
            Shoot(breakable,spear);
            yield return .38f;
            Check(breakable.Health.IsDead && breakable.GetComponentsInChildren<CharacterJoint>().Length<joints,
                "Glacial Spear broke a physical articulation");
            Check(breakable.GetComponentsInChildren<Rigidbody>().All(b=>b.transform.IsChildOf(breakable.transform)),
                "Separated pieces remain owned by their single enemy");

            var expansion=actors[RagdollTarget.Technique.Explosion];
            expansion.Health.Configure(25);
            var player= combat.GetComponent<CharacterController>();
            Teleport(player,expansion.transform.position+new Vector3(0,0,-1.55f));
            yield return .18f;
            Check(combat.TryNova(),"Grounded Frost Nova");
            var explosiveBodies=expansion.GetComponentsInChildren<Rigidbody>();
            var outward=Vector3.ProjectOnPlane(expansion.transform.position-player.transform.position,Vector3.up).normalized;
            float speed=0;
            float planar=0, upward=0;
            for (int frame=0;frame<56;frame++)
            {
                yield return .001f;
                if (expansion.Health.IsDead)
                {
                    speed=Mathf.Max(speed,explosiveBodies.Max(b=>Vector3.Dot(b.linearVelocity,outward)));
                    planar=Mathf.Max(planar,explosiveBodies.Max(b=>Vector3.ProjectOnPlane(b.linearVelocity,Vector3.up).magnitude));
                    upward=Mathf.Max(upward,explosiveBodies.Max(b=>b.linearVelocity.y));
                }
            }
            Check(expansion.Health.IsDead && expansion.GetComponent<RagdollTarget>().IsPhysical,
                "Frost Nova activates Explosion Ragdoll");
            Check(speed>.20f,$"Frost Nova moves the ragdoll (outward {speed:F2}, planar {planar:F2}, upward {upward:F2} m/s)");

            combat.ResetCombat();
            yield return .12f;
            var fresh=Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            Check(fresh.Length==4 && fresh.All(a=>!a.Health.IsDead) && !breakable,
                "Reset replaces bodies and all detached pieces");
            var radial=fresh.Single(a=>a.GetComponent<RagdollTarget>().Method==RagdollTarget.Technique.Explosion);
            radial.ConfigureWave(40,8,13,20,1,1);
            Shoot(radial,spear);
            yield return .14f;
            Check(radial.Health.IsDead && radial.GetComponentsInChildren<Rigidbody>().Count(b=>b.linearVelocity.z>.3f)>1,
                "Spear produces a radial impulse on multiple bodies");
        }
    }
}
