using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum RagdollMethod { Passive, Partial, Active }
public enum RobotRegion { LeftArm, RightArm, Head, LeftLeg, RightLeg, Fixed }

public sealed class RagdollRobot : MonoBehaviour
{
    public sealed class Segment
    {
        public Rigidbody Body;
        public Joint Joint;
        public Segment Parent;
        public RobotRegion Region;
        public Quaternion RestRotation;
        public Vector3 SpawnPosition;
        public Quaternion SpawnRotation;
        public float BaseMass;
        public float JointAngle => Parent == null ? 0 :
            Quaternion.Angle(RestRotation, Quaternion.Inverse(Parent.Body.rotation) * Body.rotation);
    }

    public readonly List<Segment> Segments = new();
    public RagdollMethod Method { get; private set; }
    public static readonly string[] StiffnessNames = { "Débil", "Estable", "Rígida" };
    public static readonly Vector3[] Presets = { new(24, 3, 45), new(72, 7, 110), new(170, 13, 235) };
    public static readonly string[] BreakNames = { "Irrompible", "Resistente", "Frágil" };
    static readonly Vector2[] BreakLimits = { new(float.PositiveInfinity, float.PositiveInfinity), new(1050, 150), new(240, 32) };
    readonly bool[] automaticArms = { true, true };

    public static RagdollRobot Create(Vector3 origin, RagdollMethod method, Material accent, Material shell, Material dark,
        Material signal = null)
    {
        var root = new GameObject(method + " Ragdoll");
        root.transform.position = origin;
        var robot = root.AddComponent<RagdollRobot>();
        robot.Method = method;
        var hip = robot.Add("Pelvis", new Vector3(0, .98f, 0), new Vector3(.54f, .25f, .34f), 5, accent);
        var torso = robot.Add("Torso", new Vector3(0, 1.42f, 0), new Vector3(.67f, .49f, .35f), 7, shell,
            hip, new Vector3(0, 1.115f, 0), 25, 22);
        var head = robot.Add("Cabeza", new Vector3(0, 1.92f, 0), new Vector3(.39f, .37f, .36f), 2.5f, shell,
            torso, new Vector3(0, 1.715f, 0), 32, 27, RobotRegion.Head);
        Detail(head.Body.transform, "Visor", new Vector3(0, .025f, -.174f), new Vector3(.34f, .157f, .058f), dark, PrimitiveType.Sphere);
        signal ??= accent;
        foreach (int side in new[] { -1, 1 })
            Detail(head.Body.transform, "Óptica", new Vector3(side * .072f, .035f, -.204f),
                new Vector3(.055f, .035f, .017f), signal, PrimitiveType.Sphere);
        foreach (int side in new[] { -1, 1 })
        {
            string label = side < 0 ? " izq." : " der.";
            var arm = side < 0 ? RobotRegion.LeftArm : RobotRegion.RightArm;
            var leg = side < 0 ? RobotRegion.LeftLeg : RobotRegion.RightLeg;
            var upper = robot.Add("Brazo" + label, new Vector3(side * .465f, 1.46f, 0),
                new Vector3(.19f, .35f, .22f), 2.2f, accent, torso, new Vector3(side * .385f, 1.64f, 0), 60, 55, arm, side * 14);
            robot.Add("Antebrazo" + label, new Vector3(side * .553f, 1.087f, 0),
                new Vector3(.17f, .32f, .19f), 1.6f, shell, upper, new Vector3(side * .511f, 1.272f, 0), 62, 15, arm, side * 13);
            var thigh = robot.Add("Muslo" + label, new Vector3(side * .161f, .654f, 0),
                new Vector3(.225f, .37f, .26f), 3.2f, shell, hip, new Vector3(side * .153f, .851f, 0), 44, 30, leg);
            var shin = robot.Add("Pierna" + label, new Vector3(side * .165f, .231f, 0),
                new Vector3(.20f, .415f, .235f), 2.5f, accent, thigh, new Vector3(side * .163f, .449f, 0), 55, 13, leg);
            Detail(shin.Body.transform, "Bota", new Vector3(0, -.156f, -.028f), new Vector3(.201f, .102f, .25f), dark);
        }
        robot.AddArmor(accent, dark, signal);
        if (method == RagdollMethod.Active)
        {
            robot.SetDrive(Presets[1], true);
            foreach (var segment in robot.Segments)
                if (segment.Parent != null)
                    Activate(segment);
        }
        return robot;
    }

    Segment Add(string label, Vector3 center, Vector3 size, float mass, Material material,
        Segment parent = null, Vector3 pivot = default, float twist = 0, float swing = 0,
        RobotRegion region = RobotRegion.Fixed, float lean = 0)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        obj.transform.SetLocalPositionAndRotation(center, Quaternion.Euler(0, 0, lean));
        var collider = obj.AddComponent<BoxCollider>();
        collider.size = size;
        var body = obj.AddComponent<Rigidbody>();
        body.mass = mass;
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.solverIterations = 16;
        body.solverVelocityIterations = 8;
        Detail(obj.transform, "Carcasa", Vector3.zero, size * 1.03f, material, PrimitiveType.Sphere);
        Detail(obj.transform, "Bastidor", Vector3.zero, size * .77f, material);
        var segment = new Segment
        {
            Body = body, Parent = parent, Region = region, BaseMass = mass,
            SpawnPosition = obj.transform.position, SpawnRotation = obj.transform.rotation
        };
        Segments.Add(segment);
        if (parent == null) return segment;

        if (Method == RagdollMethod.Active)
        {
            var joint = obj.AddComponent<ConfigurableJoint>();
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
            joint.lowAngularXLimit = Limit(-twist);
            joint.highAngularXLimit = Limit(twist);
            joint.angularYLimit = joint.angularZLimit = Limit(swing);
            joint.rotationDriveMode = RotationDriveMode.Slerp;
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.projectionDistance = .06f;
            joint.projectionAngle = 12;
            segment.Joint = joint;
        }
        else
        {
            var joint = obj.AddComponent<CharacterJoint>();
            joint.lowTwistLimit = Limit(-twist);
            joint.highTwistLimit = Limit(twist);
            joint.swing1Limit = joint.swing2Limit = Limit(swing);
            joint.enableProjection = true;
            joint.projectionDistance = .08f;
            joint.projectionAngle = 15;
            segment.Joint = joint;
        }

        var connection = segment.Joint;
        Vector3 worldPivot = transform.TransformPoint(pivot);
        connection.connectedBody = parent.Body;
        connection.autoConfigureConnectedAnchor = false;
        connection.anchor = obj.transform.InverseTransformPoint(worldPivot);
        connection.connectedAnchor = parent.Body.transform.InverseTransformPoint(worldPivot);
        connection.enableCollision = false;
        segment.RestRotation = Quaternion.Inverse(parent.Body.rotation) * body.rotation;
        return segment;
    }

    static SoftJointLimit Limit(float angle) => new() { limit = angle };

    static GameObject Detail(Transform parent, string label, Vector3 center, Vector3 size, Material material,
        PrimitiveType shape = PrimitiveType.Cube)
        => LabGeometry.Primitive(parent, label, shape, center, size, material);

    void AddArmor(Material accent, Material dark, Material signal)
    {
        foreach (var part in Segments)
        {
            var parent = part.Body.transform;
            Vector3 size = parent.GetComponent<BoxCollider>().size;
            if (part.Body.name == "Cabeza")
            {
                Detail(parent, "Corona", new Vector3(0, size.y * .30f, -.025f),
                    new Vector3(size.x * .89f, .11f, .25f), accent, PrimitiveType.Sphere);
            }
            else
            {
                Detail(parent, "Placa de armadura", new Vector3(0, 0, -size.z * .46f),
                    new Vector3(size.x * .67f, size.y * .46f, .042f), accent);
                Detail(parent, "Indicador", new Vector3(0, -size.y * .13f, -size.z * .46f - .024f),
                    new Vector3(size.x * .44f, .013f, .012f), signal);
            }
            if (part.Joint != null)
            {
                var bearing = Detail(parent, "Cojinete", part.Joint.anchor, new Vector3(.145f, .091f, .145f),
                    dark, PrimitiveType.Cylinder);
                bearing.transform.localRotation = Quaternion.Euler(90, 0, 0);
                Detail(parent, "Eje", part.Joint.anchor + Vector3.back * .098f, Vector3.one * .061f, signal, PrimitiveType.Sphere);
            }
        }

        var torso = Segments[1].Body.transform;
        var badge = new GameObject("Número de serie", typeof(RectTransform), typeof(Canvas));
        badge.transform.SetParent(torso, false);
        badge.transform.localPosition = new Vector3(0, .025f, -.189f);
        badge.transform.localScale = Vector3.one * .002f;
        badge.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)badge.transform).sizeDelta = new Vector2(160, 42);
        LabUI.Label(badge.transform, "R-0" + (1 + (int)Method), new Vector2(160, 42), Vector2.zero,
            32, TextAnchor.MiddleCenter, new Color(.07f, .10f, .14f), true);
    }

    static void Activate(Segment segment)
    {
        if (!segment.Body.isKinematic) return;
        segment.Body.isKinematic = false;
        segment.Body.useGravity = true;
        segment.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        segment.Body.WakeUp();
    }

    public bool Impact(Segment segment, Vector3 point, Vector3 impulse)
    {
        if (Method == RagdollMethod.Passive)
            foreach (var part in Segments) Activate(part);
        else if (Method == RagdollMethod.Partial && (int)segment.Region < automaticArms.Length && automaticArms[(int)segment.Region])
            SetRegion(segment.Region, true);
        if (segment.Body.isKinematic) return false;
        segment.Body.AddForceAtPosition(impulse, point, ForceMode.Impulse);
        return true;
    }

    public bool RegionIsDynamic(RobotRegion region) =>
        Segments.Exists(part => part.Region == region && !part.Body.isKinematic);

    public bool RegionArmed(RobotRegion region) =>
        (int)region < automaticArms.Length && automaticArms[(int)region];

    public void ToggleRegion(RobotRegion region) => SetRegion(region, !RegionIsDynamic(region));

    void SetRegion(RobotRegion region, bool dynamic)
    {
        if (Method != RagdollMethod.Partial || region == RobotRegion.Fixed) return;
        if ((int)region < automaticArms.Length)
            automaticArms[(int)region] = false;
        foreach (var part in Segments)
        {
            if (part.Region != region) continue;
            if (dynamic)
            {
                Activate(part);
                continue;
            }
            if (!part.Body.isKinematic)
            {
                part.Body.linearVelocity = Vector3.zero;
                part.Body.angularVelocity = Vector3.zero;
            }
            part.Body.isKinematic = true;
            part.Body.useGravity = false;
            part.Body.position = part.SpawnPosition;
            part.Body.rotation = part.SpawnRotation;
        }
        Physics.SyncTransforms();
    }

    public void SetMassScale(float scale)
    {
        foreach (var part in Segments)
            part.Body.mass = part.BaseMass * scale;
    }

    public void SetBreakMode(int mode)
    {
        if (Method != RagdollMethod.Passive) return;
        foreach (var part in Segments)
        {
            if (part.Joint == null) continue;
            part.Joint.breakForce = BreakLimits[mode].x;
            part.Joint.breakTorque = BreakLimits[mode].y;
        }
    }

    public void SetDrive(Vector3 settings, bool enabled)
    {
        foreach (var part in Segments)
        {
            if (part.Joint is not ConfigurableJoint joint) continue;
            Vector3 right = joint.axis.normalized;
            Vector3 forward = Vector3.Cross(right, joint.secondaryAxis).normalized;
            Quaternion jointSpace = Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
            Quaternion targetInParent = part.RestRotation;
            // Local drives measure the inverse offset from the rotation at joint creation.
            joint.targetRotation = Quaternion.Inverse(jointSpace) *
                Quaternion.Inverse(targetInParent) * part.RestRotation * jointSpace;
            joint.slerpDrive = enabled ? new JointDrive
            {
                positionSpring = settings.x,
                positionDamper = settings.y,
                maximumForce = settings.z
            } : default;
            if (!part.Body.isKinematic) part.Body.WakeUp();
        }
    }
}
