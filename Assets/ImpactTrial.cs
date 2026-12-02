using UnityEngine;

public sealed class ImpactTrial
{
    public const float RecoveryAngle = 5;
    public const float RecoveryHold = .25f;
    public const float Duration = 5;
    public readonly RagdollRobot Robot;
    public readonly RagdollRobot.Segment Segment;
    public readonly float Mass;
    public readonly float Impulse;
    public readonly bool CanRecover;
    public float Elapsed { get; private set; }
    public float Speed { get; private set; }
    public float PeakSpeed { get; private set; }
    public float Angle { get; private set; }
    public float PeakAngle { get; private set; }
    public float? Recovery { get; private set; }
    public int DynamicCount { get; private set; }
    float withinThreshold;

    public ImpactTrial(RagdollRobot robot, RagdollRobot.Segment segment, float impulse, bool canRecover)
    {
        Robot = robot;
        Segment = segment;
        Impulse = impulse;
        CanRecover = canRecover;
        Mass = segment.Body.mass;
        DynamicCount = CountDynamic();
    }

    public void Sample(float step)
    {
        if (Elapsed >= Duration || Segment.Body == null) return;
        Elapsed = Mathf.Min(Duration, Elapsed + step);
        Speed = Segment.Body.linearVelocity.magnitude;
        PeakSpeed = Mathf.Max(PeakSpeed, Speed);
        if (Segment.Joint != null) Angle = Segment.JointAngle;
        PeakAngle = Mathf.Max(PeakAngle, Angle);
        DynamicCount = CountDynamic();
        if (!CanRecover || Recovery.HasValue || PeakAngle <= RecoveryAngle) return;
        withinThreshold = Angle <= RecoveryAngle ? withinThreshold + step : 0;
        if (withinThreshold >= RecoveryHold)
            Recovery = Elapsed - withinThreshold;
    }

    int CountDynamic()
    {
        int count = 0;
        foreach (var part in Robot.Segments)
            if (!part.Body.isKinematic) count++;
        return count;
    }
}
