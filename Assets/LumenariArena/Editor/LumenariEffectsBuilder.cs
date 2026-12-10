using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static partial class LumenariLabBuilder
    {
        const string Effects = Root + "/VFX";
        static readonly Color Ice = new Color(.38f, .79f, 1f);
        static readonly Color Flash = new Color(.80f, .95f, 1f);

        static GameObject[] CreateEffects()
        {
            var shader = Shader.Find("Lumenari/Frost Particle");
            Require(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Particle shader invalid");
            var soft = MaterialAt(Effects + "/Materials", "M_FrostSoft", shader);
            soft.SetFloat("_Billboard", 1);
            var ribbon = MaterialAt(Effects + "/Materials", "M_FrostRibbon", shader);
            ribbon.SetFloat("_Billboard", 0);
            var ice = MaterialAt(Effects + "/Materials", "M_FrostCrystal", Shader.Find("Lumenari/Stylized Frost"));
            ice.SetColor("_BaseColor", Ice);
            ice.SetColor("_ShadowColor", Hex("#2C5EAA"));
            ice.SetColor("_HighlightColor", Flash);
            ice.SetColor("_EmissionColor", Ice);
            ice.SetFloat("_Emission", .18f);
            EditorUtility.SetDirty(soft);
            EditorUtility.SetDirty(ribbon);
            EditorUtility.SetDirty(ice);

            var crystal = MeshAt("FrostShard", new[]
            {
                new Vector3(0,.73f,0), new Vector3(.25f,0,0), new Vector3(0,0,.20f),
                new Vector3(-.25f,0,0), new Vector3(0,0,-.20f), new Vector3(0,-.54f,0)
            }, new[] { 0,2,1, 0,3,2, 0,4,3, 0,1,4, 5,1,2, 5,2,3, 5,3,4, 5,4,1 });
            var ringVertices = new Vector3[96];
            var ringTriangles = new int[288];
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI / 24;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                int a = i * 2;
                int b = (a + 2) % 96;
                ringVertices[a] = direction * .46f;
                ringVertices[a + 1] = direction * .51f;
                int t = i * 6;
                ringTriangles[t] = a;
                ringTriangles[t + 1] = b;
                ringTriangles[t + 2] = a + 1;
                ringTriangles[t + 3] = b;
                ringTriangles[t + 4] = b + 1;
                ringTriangles[t + 5] = a + 1;
            }
            var ring = MeshAt("FrostRing", ringVertices, ringTriangles);
            var ambient = Effect("VFX_Lumenari_StaffAmbient", soft, .9f, 1.1f, .047f, .06f, Ice, rate: 12);
            Shape(ambient, ParticleSystemShapeType.Sphere, .13f);
            Fade(ambient);

            var charge = Effect("VFX_Lumenari_Charge", soft, .85f, .72f, .073f, 0, Ice, burst: 38);
            Shape(charge, ParticleSystemShapeType.Sphere, .39f, 0);
            Radial(charge, -.48f);
            Fade(charge);
            var chargeShards = Layer(charge, "Converging shards", ice, .82f, .66f, .09f, 0, Flash, 12, crystal);
            Shape(chargeShards, ParticleSystemShapeType.Sphere, .34f, 0);
            Radial(chargeShards, -.44f);
            Shrink(chargeShards);
            Spin(chargeShards);
            var pulse = Layer(charge, "Cold pulse", soft, .85f, .48f, .46f, 0, Flash, 1);
            var pulseMain = pulse.main;
            pulseMain.startDelay = .33f;
            Fade(pulse);
            Grow(pulse);

            var bolt = Effect("VFX_IceBolt", ice, .86f, .84f, .48f, 0, Flash, burst: 1, mesh: crystal);
            bolt.transform.localRotation = Quaternion.identity;
            var boltMain = bolt.main;
            boltMain.startRotation3D = true;
            boltMain.startRotationX = Mathf.PI * .5f;
            Shrink(bolt);
            var streak = Layer(bolt, "Short ice trail", soft, .72f, .29f, .065f, .9f, Ice, 0);
            var streakEmission = streak.emission;
            streakEmission.rateOverTime = 63;
            Shape(streak, ParticleSystemShapeType.Cone, .05f);
            streak.transform.localRotation = Quaternion.Euler(0,180,0);
            var streakShape = streak.shape;
            streakShape.angle = 12;
            var trails = streak.trails;
            trails.enabled = true;
            trails.lifetime = .27f;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(.7f);
            trails.colorOverTrail = new ParticleSystem.MinMaxGradient(Gradient(Ice));
            streak.GetComponent<ParticleSystemRenderer>().trailMaterial = ribbon;
            Fade(streak);

            var impact = Effect("VFX_IceImpact", soft, .95f, .35f, .47f, 0, Flash, burst: 1);
            Fade(impact);
            Grow(impact);
            var impactShards = Layer(impact, "Crystal scatter", ice, .9f, .83f, .15f, 1.38f, Flash, 23, crystal);
            Shape(impactShards, ParticleSystemShapeType.Hemisphere, .06f);
            impactShards.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var impactMain = impactShards.main;
            impactMain.gravityModifier = .33f;
            Spin(impactShards);
            Shrink(impactShards);
            var dust = Layer(impact, "Ice motes", soft, .6f, .66f, .075f, 1f, Ice, 32);
            Shape(dust, ParticleSystemShapeType.Sphere, .06f);
            Fade(dust);

            var nova = Effect("VFX_FrostNova", ribbon, 1f, .78f, 3.25f, 0, Ice, burst: 1, mesh: ring);
            StayAligned(nova);
            Grow(nova);
            Fade(nova);
            var second = Layer(nova, "Second ring", ribbon, 1, .73f, 2.52f, 0, Flash, 1, ring);
            StayAligned(second);
            var secondMain = second.main;
            secondMain.startDelay = .13f;
            Grow(second);
            Fade(second);
            var fragments = Layer(nova, "Radial shards", ice, .95f, .78f, .19f, 0, Flash, 35, crystal);
            Shape(fragments, ParticleSystemShapeType.Circle, .36f);
            fragments.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Radial(fragments, 1.38f);
            Spin(fragments);
            Shrink(fragments);
            var frost = Layer(nova, "Frost powder", soft, .85f, .82f, .19f, 0, Ice, 60);
            Shape(frost, ParticleSystemShapeType.Circle, .29f);
            frost.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Radial(frost, 1.43f);
            Fade(frost);

            var hover = Effect("VFX_Lumenari_Hover", soft, 1f, 1.28f, .10f, 0, new Color(.43f,.73f,1,.45f), rate: 16);
            Shape(hover, ParticleSystemShapeType.Circle, .28f);
            hover.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            Radial(hover, .22f);
            Fade(hover);

            return new[] { ambient, charge, bolt, impact, nova, hover }.Select(system =>
            {
                var obj = system.gameObject;
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, $"{Effects}/Prefabs/{obj.name}.prefab");
                Object.DestroyImmediate(obj);
                return prefab;
            }).ToArray();
        }

        static Mesh MeshAt(string name, Vector3[] vertices, int[] indices)
        {
            string path = $"{Effects}/Materials/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            // Separate vertices by face so the crystal keeps its flat facets.
            mesh.vertices = indices.Select(i => vertices[i]).ToArray();
            mesh.triangles = Enumerable.Range(0, indices.Length).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static ParticleSystem Effect(string name, Material material, float duration, float life, float size,
            float speed, Color color, int burst = 0, int rate = 0, Mesh mesh = null)
        {
            var obj = new GameObject(name);
            var system = obj.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.useAutoRandomSeed = false;
            system.randomSeed = 144u;
            var main = system.main;
            main.duration = duration;
            main.loop = rate > 0;
            main.playOnAwake = name == "VFX_Lumenari_StaffAmbient";
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .72f, size);
            main.startSpeed = speed;
            main.startColor = color;
            var emission = system.emission;
            emission.rateOverTime = rate;
            if (burst > 0)
                emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)burst) });
            var shape = system.shape;
            shape.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (mesh)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
            }
            return system;
        }

        static ParticleSystem Layer(ParticleSystem parent, string name, Material material, float duration,
            float life, float size, float speed, Color color, int burst, Mesh mesh = null)
        {
            var layer = Effect(name, material, duration, life, size, speed, color, burst, mesh: mesh);
            layer.transform.SetParent(parent.transform, false);
            return layer;
        }

        static void Shape(ParticleSystem system, ParticleSystemShapeType type, float radius, float thickness = 1)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = type;
            shape.radius = radius;
            shape.radiusThickness = thickness;
        }

        static void Radial(ParticleSystem system, float velocity)
        {
            var module = system.velocityOverLifetime;
            module.enabled = true;
            module.radial = velocity;
        }

        static void Spin(ParticleSystem system)
        {
            var main = system.main;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        }

        static void StayAligned(ParticleSystem system)
        {
            system.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;
        }

        static Gradient Gradient(Color color)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(.14f, 0), new GradientAlphaKey(.86f, .18f),
                    new GradientAlphaKey(.45f, .52f), new GradientAlphaKey(0, 1) });
            return gradient;
        }

        static void Fade(ParticleSystem system)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = Gradient(Color.white);
        }

        static void Grow(ParticleSystem system)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .10f, 1, 1));
        }

        static void Shrink(ParticleSystem system)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1),
                new Keyframe(.60f, .92f), new Keyframe(1, 0)));
        }

        static ParticleSystem PlaceEffect(GameObject prefab, Transform parent, string name, Vector3 offset = default)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = offset;
            return instance.GetComponent<ParticleSystem>();
        }
    }
}
