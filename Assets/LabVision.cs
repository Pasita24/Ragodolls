using System.Collections.Generic;
using UnityEngine;

public sealed class LabVision
{
    public static readonly Color Kinematic = new Color32(37, 201, 232, 255);
    public static readonly Color Dynamic = new Color32(255, 159, 28, 255);
    public static readonly Color Motor = new Color32(81, 207, 145, 255);
    static readonly int[] BoxPath = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };

    readonly Material material;
    readonly List<(RagdollRobot.Segment segment, BoxCollider collider, LineRenderer box, LineRenderer joint)> bodies = new();
    readonly (LineRenderer marker, LineRenderer arrow)[] impacts = new (LineRenderer, LineRenderer)[3];
    readonly bool[] recorded = new bool[3];

    public LabVision(Transform parent, Material material)
    {
        this.material = material;
        for (int i = 0; i < impacts.Length; i++)
            impacts[i] = (Line(parent, material, "Punto de impacto", .025f, 5),
                Line(parent, material, "Vector de impulso", .027f, 5));
    }

    public void Register(RagdollRobot robot)
    {
        foreach (var segment in robot.Segments)
        {
            var box = Line(robot.transform, material, $"Collider | {segment.Body.name}", .013f, BoxPath.Length);
            var joint = segment.Joint == null ? null : Line(robot.transform, material, $"Joint | {segment.Body.name}", .030f, 4);
            bodies.Add((segment, segment.Body.GetComponent<BoxCollider>(), box, joint));
        }
    }

    public void Clear()
    {
        bodies.Clear();
        for (int i = 0; i < impacts.Length; i++) recorded[i] = false;
    }

    public void Record(int index, Vector3 point, Vector3 impulse)
    {
        Vector3 direction = impulse.normalized;
        Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;
        if (side.sqrMagnitude < .001f) side = Vector3.right;
        Vector3 up = Vector3.Cross(side, direction);
        var (marker, arrow) = impacts[index];
        point -= direction * .02f;
        marker.SetPosition(0, point + up * .074f);
        marker.SetPosition(1, point + side * .074f);
        marker.SetPosition(2, point - up * .074f);
        marker.SetPosition(3, point - side * .074f);
        marker.SetPosition(4, point + up * .074f);
        Tint(marker, Color.white);
        Vector3 tip = point + direction * Mathf.Clamp(impulse.magnitude / 17, .24f, 2);
        Vector3 baseArrow = tip - .16f * direction;
        arrow.SetPosition(0, point);
        arrow.SetPosition(1, tip);
        arrow.SetPosition(2, baseArrow + .10f * side);
        arrow.SetPosition(3, tip);
        arrow.SetPosition(4, baseArrow - .10f * side);
        Tint(arrow, Dynamic);
        recorded[index] = true;
    }

    public void Draw(bool visible)
    {
        for (int i = 0; i < impacts.Length; i++)
            impacts[i].marker.enabled = impacts[i].arrow.enabled = visible && recorded[i];
        foreach (var (segment, collider, box, jointLine) in bodies)
        {
            box.enabled = visible;
            if (jointLine != null) jointLine.enabled = visible && segment.Joint != null;
            if (!visible) continue;
            Transform body = segment.Body.transform;
            Vector3 halfSize = collider.size * .5f;
            Color state = segment.Body.isKinematic ? Kinematic : Dynamic;
            Tint(box, state);
            for (int i = 0; i < BoxPath.Length; i++)
            {
                int corner = BoxPath[i];
                Vector3 local = collider.center + new Vector3(
                    (corner & 1) == 0 ? -halfSize.x : halfSize.x,
                    (corner & 2) == 0 ? -halfSize.y : halfSize.y,
                    (corner & 4) == 0 ? -halfSize.z : halfSize.z);
                box.SetPosition(i, body.TransformPoint(local));
            }
            if (jointLine == null || !jointLine.enabled) continue;
            var joint = segment.Joint;
            Transform connected = segment.Parent.Body.transform;
            Tint(jointLine, joint is ConfigurableJoint motor && motor.slerpDrive.maximumForce > 0 ? Motor : state);
            jointLine.SetPosition(0, body.position);
            jointLine.SetPosition(1, body.TransformPoint(joint.anchor));
            jointLine.SetPosition(2, connected.TransformPoint(joint.connectedAnchor));
            jointLine.SetPosition(3, connected.position);
        }
    }

    public static LineRenderer Line(Transform parent, Material material, string name, float width, int points)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.positionCount = points;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
        return line;
    }

    public static void Tint(LineRenderer line, Color color) => line.startColor = line.endColor = color;
}
