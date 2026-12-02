using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RagdollLab : MonoBehaviour
{
    public Camera View;
    public CharacterController Player;
    public Transform[] Stations;
    public Material[] Accents;
    public Material[] Signals;
    public Transform[] ComparisonStations;
    public Transform ComparisonView;
    public Material Shell;
    public Material Dark;
    public Material LineMaterial;
    public Text Status;
    [Range(2, 45)] public float Impulse = 12;

    readonly List<RagdollRobot> robots = new();
    readonly Dictionary<Rigidbody, (RagdollRobot robot, RagdollRobot.Segment segment)> targets = new();
    readonly List<(RagdollRobot.Segment segment, LineRenderer line)> links = new();
    readonly string[] methods = { "01  Passive Ragdoll", "02  Partial Ragdoll", "03  Active Ragdoll asistido" };
    readonly string[] explanations =
    {
        "El impacto libera todo el cuerpo. La gravedad y las articulaciones determinan la caída.",
        "El brazo impactado se simula físicamente. La pose estática sostiene el resto del cuerpo.",
        "Los motores recuperan la postura relativa. La pelvis permanece fija como soporte."
    };
    static readonly Color KinematicColor = new(.25f, .65f, 1);
    static readonly Color DynamicColor = new(1, .47f, .13f);
    static readonly Color MotorColor = new(.3f, 1, .48f);

    int selected;
    int stiffness = 1;
    bool showJoints;
    bool slow;
    float initialScale;
    float initialStep;
    float yaw;
    float pitch;
    float verticalSpeed;
    Rigidbody lastBody;
    LineRenderer trace;
    float traceUntil;
    string notice = "";

    void Awake()
    {
        initialScale = Time.timeScale;
        initialStep = Time.fixedDeltaTime;
        trace = NewLine("Trayectoria del impulso", .022f, transform);
        trace.startColor = trace.endColor = Color.white;
        ResetRobots();
        SelectStation(0);
    }

    void OnDisable()
    {
        if (slow) SetSlowMotion(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResetRobots()
    {
        foreach (var robot in robots)
        {
            robot.gameObject.SetActive(false);
            Destroy(robot.gameObject);
        }
        robots.Clear();
        targets.Clear();
        links.Clear();
        lastBody = null;
        notice = "";
        for (int i = 0; i < Stations.Length; i++)
        {
            var robot = RagdollRobot.Create(Stations[i].position, (RagdollMethod)i, Accents[i], Shell, Dark,
                Signals != null && i < Signals.Length ? Signals[i] : Accents[i]);
            robots.Add(robot);
            foreach (var segment in robot.Segments)
            {
                targets.Add(segment.Body, (robot, segment));
                if (segment.Joint != null)
                    links.Add((segment, NewLine("Conexión | " + segment.Body.name, .031f, robot.transform)));
            }
        }
        robots[2].SetStiffness(stiffness);
        Physics.SyncTransforms();
    }

    LineRenderer NewLine(string label, float width, Transform parent)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(parent, false);
        var line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = LineMaterial;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
        return line;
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
            robots[2].SetStiffness(stiffness);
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

    void SelectStation(int index)
    {
        selected = index;
        Player.enabled = false;
        Vector3 origin = Stations[index].position;
        Player.transform.position = new Vector3(origin.x, .02f, origin.z - 5.1f);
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
        trace.SetPosition(0, ray.origin + ray.direction * .35f);
        trace.SetPosition(1, hit ? contact.point : ray.GetPoint(30));
        traceUntil = Time.unscaledTime + .075f;
        lastBody = null;
        notice = "Sin segmento";
        if (!hit || contact.rigidbody == null || !targets.TryGetValue(contact.rigidbody, out var target))
            return false;
        lastBody = contact.rigidbody;
        selected = (int)target.robot.Method;
        bool applied = target.robot.Impact(target.segment, contact.point, ray.direction * Impulse);
        notice = applied ? "" : " · soporte fijo";
        return applied;
    }

    void SetSlowMotion(bool value)
    {
        slow = value;
        Time.timeScale = value ? initialScale * .30f : initialScale;
        Time.fixedDeltaTime = value ? initialStep * .30f : initialStep;
    }

    void LateUpdate()
    {
        trace.enabled = Time.unscaledTime < traceUntil;
        foreach (var (segment, line) in links)
        {
            line.enabled = showJoints && segment.Joint != null;
            if (!line.enabled) continue;
            Color color = segment.Body.isKinematic ? KinematicColor :
                segment.Joint is ConfigurableJoint ? MotorColor : DynamicColor;
            line.startColor = line.endColor = color;
            line.SetPosition(0, segment.Body.transform.position);
            line.SetPosition(1, segment.Parent.Body.transform.position);
        }
        string hit = lastBody == null ? (notice.Length == 0 ? "—" : notice) :
            $"{lastBody.name} · {lastBody.mass:0.0} kg · {(lastBody.isKinematic ? "Cinemático" : "Dinámico")}{notice}";
        Status.text = $"{methods[selected]}\n{explanations[selected]}\n" +
            $"Impulso {Impulse:0} N·s    |    Rigidez {RagdollRobot.StiffnessNames[stiffness]}    |    Cámara lenta {(slow ? "sí" : "no")}\n" +
            $"Impacto {hit}\nArticulaciones {(showJoints ? "visibles" : "ocultas")}" +
            (showJoints ? " · azul cinemático / naranja dinámico / verde motor" : "");
    }
}
