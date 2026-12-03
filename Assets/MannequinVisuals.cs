using System.Collections.Generic;
using UnityEngine;

public static class MannequinVisuals
{
    const int Sides = 12;
    static Mesh head, chest, pelvis, upper, lower, shin, joint;

    public static void Attach(RagdollRobot robot, Material bodyMaterial, Material jointMaterial)
    {
        head ??= Profile("Cabeza", new(-.48f, .26f, .31f), new(-.35f, .64f, .70f),
            new(-.11f, .87f, .88f), new(.17f, .88f, .91f), new(.38f, .65f, .71f), new(.49f, .21f, .25f));
        chest ??= Profile("Torso", new(-.49f, .59f, .66f), new(-.32f, .64f, .75f),
            new(.12f, .94f, .94f), new(.35f, .98f, .84f), new(.49f, .58f, .63f));
        pelvis ??= Profile("Pelvis", new(-.49f, .55f, .60f), new(-.26f, .89f, .87f),
            new(.23f, .97f, .92f), new(.49f, .75f, .75f));
        upper ??= Profile("Extremidad superior", new(-.49f, .54f, .58f), new(-.31f, .66f, .67f),
            new(.25f, .96f, .89f), new(.49f, .71f, .68f));
        lower ??= Profile("Antebrazo y mano", new(-.49f, .53f, .61f), new(-.36f, .67f, .76f),
            new(-.13f, .55f, .63f), new(.22f, .86f, .86f), new(.49f, .71f, .69f));
        shin ??= Profile("Pierna y pie", new(-.49f, .78f, .94f), new(-.29f, .83f, .91f),
            new(-.16f, .57f, .59f), new(.22f, .89f, .82f), new(.49f, .73f, .70f));
        joint ??= Profile("Articulación", new(-.49f, .23f, .23f), new(-.30f, .80f, .80f),
            new(0, 1, 1), new(.30f, .80f, .80f), new(.49f, .23f, .23f));

        foreach (var segment in robot.Segments)
        {
            var body = segment.Body;
            var bounds = body.GetComponent<BoxCollider>();
            Mesh segmentMesh = body.name switch
            {
                "Cabeza" => head,
                "Torso" => chest,
                "Pelvis" => pelvis,
                _ when body.name.StartsWith("Antebrazo") => lower,
                _ when body.name.StartsWith("Pierna") => shin,
                _ => upper
            };
            AddMesh(body.transform, "Malla del maniquí", segmentMesh, bounds.center, bounds.size, bodyMaterial);
            if (segment.Joint == null) continue;
            float width = Mathf.Clamp(bounds.size.x * .62f, .10f, .165f);
            AddMesh(body.transform, "Articulación visible", joint, segment.Joint.anchor,
                new Vector3(width, width * .85f, Mathf.Min(.22f, bounds.size.z * .9f)), jointMaterial);
        }
    }

    static void AddMesh(Transform parent, string label, Mesh mesh, Vector3 position, Vector3 scale, Material material)
    {
        var visual = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        visual.transform.localScale = scale;
        visual.GetComponent<MeshFilter>().sharedMesh = mesh;
        visual.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    // Profiles are normalized to the collider. Each ring defines height and the two radii.
    static Mesh Profile(string label, params Vector3[] rings)
    {
        var vertices = new List<Vector3>(rings.Length * Sides + 2);
        var triangles = new List<int>();
        foreach (var ring in rings)
        for (int i = 0; i < Sides; i++)
        {
            float angle = 2 * Mathf.PI * i / Sides;
            vertices.Add(new Vector3(Mathf.Cos(angle) * ring.y * .5f, ring.x, Mathf.Sin(angle) * ring.z * .5f));
        }

        for (int ring = 0; ring < rings.Length - 1; ring++)
        for (int i = 0; i < Sides; i++)
        {
            int a = ring * Sides + i;
            int b = ring * Sides + (i + 1) % Sides;
            triangles.AddRange(new[] { a, a + Sides, b + Sides, a, b + Sides, b });
        }

        int bottom = vertices.Count;
        int top = bottom + 1;
        int lastRing = (rings.Length - 1) * Sides;
        vertices.Add(new Vector3(0, rings[0].x, 0));
        vertices.Add(new Vector3(0, rings[^1].x, 0));
        for (int i = 0; i < Sides; i++)
        {
            int next = (i + 1) % Sides;
            triangles.AddRange(new[] { bottom, i, next, top, lastRing + next, lastRing + i });
        }
        var mesh = new Mesh { name = label };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
