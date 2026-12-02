using UnityEngine;

public sealed class ImpulseFeedback
{
    const int RingSamples = 36;
    readonly Transform camera;
    readonly Transform gun;
    readonly Transform muzzle;
    readonly Transform flash;
    readonly Light lamp;
    readonly Vector3 cameraRest;
    readonly Vector3 gunRest = new(.465f, -.34f, .73f);
    readonly LineRenderer trace;
    readonly LineRenderer ring;
    readonly LineRenderer[] sparks = new LineRenderer[7];
    readonly Vector3[] sparkDirections = new Vector3[7];
    readonly AudioSource audio;
    readonly AudioClip pulse;
    readonly AudioClip clang;
    readonly Color energy = new Color32(37, 201, 232, 255);
    Vector3 impact;
    Vector3 normal;
    Vector3 tangent;
    Vector3 bitangent;
    float firedAt = -10;
    float impactAt = -10;
    bool visible = true;

    public ImpulseFeedback(Transform camera, Transform parent, Material shell, Material metal, Material light, Material line)
    {
        this.camera = camera;
        cameraRest = camera.localPosition;
        gun = new GameObject("Herramienta de impulso").transform;
        gun.SetParent(camera, false);
        gun.localPosition = gunRest;
        gun.localScale = Vector3.one * .73f;
        gun.localRotation = Quaternion.Euler(-3, -7, 2);

        void Piece(string title, Vector3 pos, Vector3 size, Material mat, PrimitiveType primitive = PrimitiveType.Cube) =>
            LabGeometry.Primitive(gun, title, primitive, pos, size, mat);
        Piece("Chasis", new Vector3(0, .01f, .11f), new Vector3(.21f, .147f, .53f), metal);
        Piece("Cubierta", new Vector3(0, .058f, .068f), new Vector3(.235f, .085f, .43f), shell);
        Piece("Cámara de pulso", new Vector3(0, -.005f, .45f), new Vector3(.17f, .135f, .30f), shell);
        Piece("Empuñadura", new Vector3(0, -.10f, -.04f), new Vector3(.12f, .21f, .14f), metal);
        foreach (float side in new[] { -.10f, .10f })
        {
            Piece("Carril", new Vector3(side, .025f, .18f), new Vector3(.018f, .034f, .40f), light);
            Piece("Aleta", new Vector3(side, .037f, .392f), new Vector3(.038f, .095f, .19f), metal);
        }
        for (int i = 0; i < 3; i++)
            Piece("Indicador de carga", new Vector3((i - 1) * .052f, .109f, -.065f), new Vector3(.035f, .017f, .12f), light);
        var collar = LabGeometry.Primitive(gun, "Collar del emisor", PrimitiveType.Cylinder,
            new Vector3(0, 0, .595f), new Vector3(.139f, .045f, .139f), metal);
        collar.transform.localRotation = Quaternion.Euler(90, 0, 0);
        muzzle = new GameObject("Boca del emisor").transform;
        muzzle.SetParent(gun, false);
        muzzle.localPosition = new Vector3(0, 0, .655f);
        flash = LabGeometry.Primitive(muzzle, "Destello", PrimitiveType.Sphere, Vector3.zero, Vector3.one, light).transform;
        flash.gameObject.SetActive(false);
        lamp = new GameObject("Luz de pulso").AddComponent<Light>();
        lamp.transform.SetParent(muzzle, false);
        lamp.type = LightType.Point;
        lamp.range = 2.5f;
        lamp.color = energy;
        lamp.enabled = false;

        trace = LabVision.Line(parent, line, "Trazo energético", .035f, 2);
        ring = LabVision.Line(parent, line, "Onda de impacto", .027f, RingSamples + 1);
        for (int i = 0; i < sparks.Length; i++)
            sparks[i] = LabVision.Line(parent, line, "Chispa", .017f, 2);
        audio = parent.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0;
        pulse = Synthesize("Pulso sintetizado", .14f, 760, 145, .20f, 13);
        clang = Synthesize("Impacto sintetizado", .11f, 1240, 360, .57f, 47);
    }

    public void ShowGun(bool show)
    {
        visible = show;
        gun.gameObject.SetActive(show);
        if (!show) camera.localPosition = cameraRest;
    }

    public void Fire(Vector3 endpoint, bool hit, Vector3 surfaceNormal)
    {
        firedAt = Time.unscaledTime;
        trace.SetPosition(0, muzzle.position);
        trace.SetPosition(1, endpoint);
        trace.enabled = true;
        audio.PlayOneShot(pulse, .58f);
        if (!hit) return;
        impactAt = firedAt;
        normal = surfaceNormal;
        impact = endpoint + .012f * normal;
        tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) < .92f ? Vector3.up : Vector3.right).normalized;
        bitangent = Vector3.Cross(normal, tangent);
        for (int i = 0; i < sparks.Length; i++)
        {
            float angle = i * 2.399963f;
            sparkDirections[i] = normal * (.46f + (i % 3) * .24f) +
                (Mathf.Cos(angle) * tangent + Mathf.Sin(angle) * bitangent) * (.61f + .08f * i);
        }
        audio.PlayOneShot(clang, .42f);
    }

    public void SignalTrial() => audio.PlayOneShot(pulse, .65f);

    public void Reset()
    {
        firedAt = impactAt = -10;
        Tick(Time.unscaledTime, 0);
    }

    public void Tick(float now, float shake)
    {
        float shotAge = now - firedAt;
        float recoil = Mathf.Max(0, 1 - shotAge / .21f);
        if (visible)
        {
            gun.localPosition = gunRest + new Vector3(0, -.021f * recoil, -.096f * recoil);
            gun.localRotation = Quaternion.Euler(-3 - 8 * recoil, -7, 2);
            camera.localPosition = cameraRest + new Vector3(Mathf.Sin(shotAge * 79), Mathf.Sin(shotAge * 99), 0) *
                (shake * recoil);
        }
        bool burst = visible && shotAge < .06f;
        flash.gameObject.SetActive(burst);
        lamp.enabled = burst;
        if (burst)
        {
            flash.localScale = Vector3.one * Mathf.Lerp(.035f, .145f, recoil);
            lamp.intensity = 2.3f * recoil;
        }
        trace.enabled = visible && shotAge < .13f;
        if (trace.enabled)
            LabVision.Tint(trace, WithAlpha(energy, 1 - shotAge / .13f));

        float age = now - impactAt;
        ring.enabled = age < .28f;
        if (ring.enabled)
        {
            float progress = age / .28f;
            float radius = Mathf.Lerp(.045f, .37f, progress);
            LabVision.Tint(ring, WithAlpha(energy, 1 - progress));
            for (int i = 0; i <= RingSamples; i++)
            {
                float a = i * 2 * Mathf.PI / RingSamples;
                ring.SetPosition(i, impact + radius * (Mathf.Cos(a) * tangent + Mathf.Sin(a) * bitangent));
            }
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i];
            spark.enabled = age < .20f;
            if (!spark.enabled) continue;
            Vector3 end = impact + sparkDirections[i] * age * (2.1f + .16f * i) + Vector3.down * (2 * age * age);
            spark.SetPosition(0, end - sparkDirections[i] * .075f);
            spark.SetPosition(1, end);
            LabVision.Tint(spark, WithAlpha(LabVision.Dynamic, 1 - age / .20f));
        }
    }

    public void Dispose()
    {
        if (audio != null) audio.Stop();
        if (pulse != null) Object.Destroy(pulse);
        if (clang != null) Object.Destroy(clang);
    }

    static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    static AudioClip Synthesize(string name, float length, float start, float end, float noiseMix, int seed)
    {
        const int sampleRate = 24000;
        var samples = new float[Mathf.RoundToInt(length * sampleRate)];
        var random = new System.Random(seed);
        float phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / samples.Length;
            phase += Mathf.Lerp(start, end, t) * (2 * Mathf.PI / sampleRate);
            float attack = Mathf.Min(1, t * 90);
            float envelope = attack * (1 - t) * (1 - t);
            float noise = (float)(random.NextDouble() * 2 - 1);
            samples[i] = envelope * (.53f * Mathf.Sin(phase) + noiseMix * .45f * noise + .14f * Mathf.Sin(phase * 1.67f));
        }
        var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
