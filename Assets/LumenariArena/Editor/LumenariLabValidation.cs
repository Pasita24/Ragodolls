using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static partial class LumenariLabBuilder
    {
        public static void ValidateAndCapture()
        {
            EditorSceneManager.OpenScene(Lab);
            var animator = Object.FindAnyObjectByType<Animator>();
            Require(animator, "Laboratory Animator missing");
            var root = animator.transform.root;
            var rig = animator.transform;
            var hand = Bone(rig, "hand.R");
            var staff = Bone(rig, "staff");
            var tip = Bone(rig, "StaffTip");
            var cape = Bone(rig, "cape_01_02");
            var sleeveBones = rig.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("sleeve_")).ToArray();
            var sleeve = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r => r.name.StartsWith("Part_083_"));
            var head = Bone(rig, "head");
            var handMesh = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r => r.name.StartsWith("Part_004_"));
            var allRenderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Require(staff.parent == hand && tip.IsChildOf(staff), "Staff hierarchy mismatch");
            Require(allRenderers.All(r => r.bones.All(b => b) && r.sharedMaterials.All(m =>
                m && m.shader.isSupported && !ShaderUtil.ShaderHasError(m.shader))), "Broken bone or shader reference");

            animator.Rebind();
            foreach (string name in States)
            {
                var clip = animator.runtimeAnimatorController.animationClips.Single(c => c.name == name);
                animator.Play(name, 0, 0);
                animator.Update(0);
                var state = animator.GetCurrentAnimatorStateInfo(0);
                Require(state.IsName(name), $"Animator failed to enter {name}");
                clip.SampleAnimation(rig.gameObject, 0);
                var initial = head.localToWorldMatrix;
                var initialSleeves = sleeveBones.Select(b => b.localRotation).ToArray();
                float sleeveMotion = 0;
                var initialCape = cape.localToWorldMatrix;
                float handMax = 0;
                bool moves = false;
                bool capeMoves = false;
                for (int frame = 0; frame < Mathf.RoundToInt(clip.length * 24); frame++)
                {
                    clip.SampleAnimation(rig.gameObject, frame / 24f);
                    handMax = Mathf.Max(handMax, Vector3.Distance(hand.position, staff.position));
                    moves |= initial != head.localToWorldMatrix;
                    for (int joint = 0; joint < sleeveBones.Length; joint++)
                        sleeveMotion = Mathf.Max(sleeveMotion, Quaternion.Angle(initialSleeves[joint], sleeveBones[joint].localRotation));
                    capeMoves |= initialCape != cape.localToWorldMatrix;
                    Require(sleeve.enabled == (name == "Attack"), "Shirt variant failed on " + name);
                    Require(handMesh.GetBlendShapeWeight(0) > 95, "Staff grip corrective missing on " + name);
                }
                Require(moves && capeMoves && handMax < .23f, $"Pose or attachment failed on {name}: head {moves}, cape {capeMoves}, staff {handMax}");
                if (name == "Attack")
                    Require(sleeveMotion > .05f, $"Attack sleeve chain is static ({sleeveMotion} degrees)");
                Debug.Log($"Lumenari verified {name}: {clip.length:F3}s, loop {clip.isLooping}, staff/hand max {handMax:F3}m.");
            }

            var effects = new[] { "StaffAmbient", "Charge", "IceBolt", "IceImpact", "FrostNova", "Hover" };
            foreach (string name in effects)
            {
                var system = Bone(root, name).GetComponent<ParticleSystem>();
                system.Simulate(.31f, true, true);
                int count = system.GetComponentsInChildren<ParticleSystem>().Sum(p => p.particleCount);
                Require(count > 0, "No particles on " + name);
                Debug.Log($"Lumenari verified {name}: {count} simulated particles.");
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Debug.Log("Lumenari numerical validation completed without graphics.");
                return;
            }

            var camera = Camera.main;
            var idle = animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Idle");
            var attack = animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Attack");
            string evidence = Root + "/Documentation/Captures";
            Directory.CreateDirectory(evidence);
            foreach (var renderer in allRenderers)
                renderer.updateWhenOffscreen = true;
            animator.Play("Idle", 0, .55f / idle.length);
            animator.Update(0);
            Capture(camera, new Vector3(-.16f, 1.43f, 4.12f), Vector3.up * 1.02f, evidence + "/01_Frontal.png");
            float attackTime = 64 / 24f;
            animator.Play("Attack", 0, attackTime / attack.length);
            animator.Update(0);
            Debug.Log($"Attack sample tip {tip.position}, grip {staff.position}, pose {animator.GetCurrentAnimatorStateInfo(0).normalizedTime:F3}");
            Capture(camera, new Vector3(-4.0f, 1.65f, 2.65f), Vector3.up * 1.10f, evidence + "/02_Attack.png");
            animator.Play("Idle", 0, .9f / idle.length);
            animator.Update(0);
            foreach (string name in effects)
                Bone(root, name).GetComponent<ParticleSystem>().Simulate(name == "Charge" ? .52f : .35f, true, true);
            Capture(camera, new Vector3(-2.45f, 2.25f, 4.65f), Vector3.up * .93f, evidence + "/03_VFX.png");
            AssetDatabase.Refresh();
        }

        static void Capture(Camera camera, Vector3 position, Vector3 target, string path)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
            var buffer = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
            var visibleSkins = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)
                .Where(renderer => renderer.enabled).ToArray();
            var snapshots = visibleSkins.Select(renderer =>
            {
                var mesh = new Mesh();
                renderer.BakeMesh(mesh);
                var snapshot = Child(renderer.transform, "Capture Skin");
                snapshot.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                snapshot.gameObject.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                renderer.enabled = false;
                return (snapshot.gameObject, mesh);
            }).ToArray();
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = buffer };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                foreach (var renderer in visibleSkins)
                    renderer.enabled = true;
                foreach (var (snapshot, mesh) in snapshots)
                {
                    Object.DestroyImmediate(snapshot);
                    Object.DestroyImmediate(mesh);
                }
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}
