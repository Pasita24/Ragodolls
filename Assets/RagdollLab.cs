using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RagdollLab : MonoBehaviour
{
    public Camera View;
    public CharacterController Player;
    public Transform[] Stations;
    public Material[] Accents;
    public Material EffectMaterial;
    public Material Dark;
    public Material LineMaterial;
    [Range(2, 45)] public float Impulse = 12;
    [Range(0, .035f)] public float CameraShake = .012f;

    readonly List<RagdollRobot> robots = new();
    readonly Dictionary<Rigidbody, (RagdollRobot robot, RagdollRobot.Segment segment)> targets = new();
    LabHud hud;
    LabVision vision;
    ImpulseFeedback feedback;

    int selected;
    int stiffness = 1;
    int massOption = 1;
    int breakMode;
    int driveParameter;
    static readonly float[] MassScales = { .65f, 1, 1.6f };
    Vector3 drive = RagdollRobot.Presets[1];
    bool motors = true;
    bool showJoints;
    bool slow;
    float initialScale;
    float initialStep;
    float yaw;
    float pitch;
    float verticalSpeed;
    float hitUntil;

    void Awake()
    {
        initialScale = Time.timeScale;
        initialStep = Time.fixedDeltaTime;
        hud = new LabHud();
        vision = new LabVision(transform, LineMaterial);
        feedback = new ImpulseFeedback(View.transform, transform, Dark, EffectMaterial, LineMaterial);
        ResetRobots();
        SelectStation(0);
    }

    void OnDisable()
    {
        if (slow) SetSlowMotion(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnDestroy() => feedback?.Dispose();

    public void ResetRobots()
    {
        foreach (var robot in robots)
        {
            robot.gameObject.SetActive(false);
            Destroy(robot.gameObject);
        }
        robots.Clear();
        targets.Clear();
        vision.Clear();
        hitUntil = 0;
        feedback.Reset();
        for (int i = 0; i < Stations.Length; i++)
        {
            var robot = RagdollRobot.Create(Stations[i].position, (RagdollMethod)i, Accents[i], Dark);
            robots.Add(robot);
            vision.Register(robot);
            foreach (var segment in robot.Segments)
                targets.Add(segment.Body, (robot, segment));
        }
        robots[0].SetMassScale(MassScales[massOption]);
        robots[0].SetBreakMode(breakMode);
        robots[2].SetDrive(drive, motors);
        Physics.SyncTransforms();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame) Capture(false);
        if (keyboard.digit1Key.wasPressedThisFrame) SelectStation(0);
        if (keyboard.digit2Key.wasPressedThisFrame) SelectStation(1);
        if (keyboard.digit3Key.wasPressedThisFrame) SelectStation(2);
        if (keyboard.rKey.wasPressedThisFrame) ResetRobots();
        if (keyboard.tKey.wasPressedThisFrame) SetSlowMotion(!slow);
        if (keyboard.gKey.wasPressedThisFrame) showJoints = !showJoints;
        if (keyboard.hKey.wasPressedThisFrame)
        {
            stiffness = (stiffness + 1) % RagdollRobot.StiffnessNames.Length;
            drive = RagdollRobot.Presets[stiffness];
            robots[2].SetDrive(drive, motors);
        }
        if (keyboard.mKey.wasPressedThisFrame)
        {
            motors = !motors;
            robots[2].SetDrive(drive, motors);
        }
        if (keyboard.jKey.wasPressedThisFrame) driveParameter = (driveParameter + 1) % 3;
        if (keyboard.leftBracketKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame) AdjustDrive(-1);
        if (keyboard.rightBracketKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame) AdjustDrive(1);
        if (selected == 0 && keyboard.nKey.wasPressedThisFrame)
        {
            massOption = (massOption + 1) % MassScales.Length;
            robots[0].SetMassScale(MassScales[massOption]);
        }
        if (selected == 0 && keyboard.bKey.wasPressedThisFrame)
        {
            breakMode = (breakMode + 1) % RagdollRobot.BreakNames.Length;
            robots[0].SetBreakMode(breakMode);
        }
        if (selected == 1)
        {
            if (keyboard.f1Key.wasPressedThisFrame) robots[1].ToggleRegion(RobotRegion.LeftArm);
            if (keyboard.f2Key.wasPressedThisFrame) robots[1].ToggleRegion(RobotRegion.RightArm);
            if (keyboard.f3Key.wasPressedThisFrame) robots[1].ToggleRegion(RobotRegion.Head);
            if (keyboard.f4Key.wasPressedThisFrame) robots[1].ToggleRegion(RobotRegion.LeftLeg);
            if (keyboard.f5Key.wasPressedThisFrame) robots[1].ToggleRegion(RobotRegion.RightLeg);
        }
        if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
            Impulse = Mathf.Min(45, Impulse + 2);
        if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
            Impulse = Mathf.Max(2, Impulse - 2);

        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (click && !keyboard.escapeKey.wasPressedThisFrame) Capture(true);
            return;
        }
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * .16f;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -82, 82);
            ApplyLook();
        }
        var input = new Vector2(Key(keyboard.dKey.isPressed) - Key(keyboard.aKey.isPressed),
            Key(keyboard.wKey.isPressed) - Key(keyboard.sKey.isPressed));
        var move = Player.transform.TransformDirection(new Vector3(input.x, 0, input.y).normalized) * 4.4f;
        if (Player.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
        if (Player.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = 5.5f;
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        move.y = verticalSpeed;
        Player.Move(move * Time.deltaTime);
        if (click) Shoot(View.ViewportPointToRay(new Vector3(.5f, .5f, 0)));
    }

    static int Key(bool down) => down ? 1 : 0;

    static void Capture(bool capture)
    {
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }

    public void SelectStation(int index)
    {
        if ((uint)index >= (uint)Stations.Length) return;
        selected = index;
        Player.enabled = false;
        Vector3 origin = Stations[index].position;
        Player.transform.position = new Vector3(origin.x, .02f, origin.z - 4.78f);
        Player.enabled = true;
        yaw = 0;
        pitch = 2;
        verticalSpeed = 0;
        ApplyLook();
    }

    void ApplyLook()
    {
        Player.transform.rotation = Quaternion.Euler(0, yaw, 0);
        View.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    public bool Shoot(Ray ray)
    {
        bool hit = Physics.Raycast(ray, out var contact, 30, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        feedback.Fire(hit ? contact.point : ray.GetPoint(30), hit, hit ? contact.normal : Vector3.zero);
        if (!hit || contact.rigidbody == null || !targets.TryGetValue(contact.rigidbody, out var target))
            return false;
        selected = (int)target.robot.Method;
        bool applied = target.robot.Impact(target.segment, contact.point, ray.direction * Impulse);
        if (applied)
        {
            hitUntil = Time.unscaledTime + .115f;
            vision.Record(contact.point, ray.direction * Impulse);
        }
        return applied;
    }

    void AdjustDrive(int direction)
    {
        Vector3 increments = new(12, 1, 15);
        Vector3 limits = new(220, 18, 260);
        drive[driveParameter] = Mathf.Clamp(drive[driveParameter] + direction * increments[driveParameter],
            increments[driveParameter], limits[driveParameter]);
        robots[2].SetDrive(drive, motors);
    }

    void SetSlowMotion(bool value)
    {
        slow = value;
        Time.timeScale = value ? initialScale * .30f : initialScale;
        Time.fixedDeltaTime = value ? initialStep * .30f : initialStep;
    }

    void LateUpdate()
    {
        float now = Time.unscaledTime;
        feedback.Tick(now, CameraShake);
        vision.Draw(showJoints);
        hud.SetCrosshair(now < hitUntil);
        hud.ShowRegions(selected == 1, robots[1]);
    }
}
