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
    public ImpulseFeedback(Transform camera, Transform parent, Material metal, Material light, Material line)
    {
        this.camera = camera;
        cameraRest = camera.localPosition;
        gun = new GameObject("Herramienta de impulso").transform;
        gun.SetParent(camera, false);
        gun.localPosition = gunRest;
        gun.localScale = Vector3.one * .73f;
        gun.localRotation = Quaternion.Euler(-3, -7, 2);

        LabGeometry.Primitive(gun, "Cubo del arma", PrimitiveType.Cube,
            new Vector3(0, 0, .209f), new Vector3(.17f, .13f, .86f), metal);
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

    public void Reset()
    {
        firedAt = impactAt = -10;
        Tick(Time.unscaledTime, 0);
    }

    public void Tick(float now, float shake)
    {
        float shotAge = now - firedAt;
        float recoil = Mathf.Max(0, 1 - shotAge / .21f);
        gun.localPosition = gunRest + new Vector3(0, -.021f * recoil, -.096f * recoil);
        gun.localRotation = Quaternion.Euler(-3 - 8 * recoil, -7, 2);
        camera.localPosition = cameraRest + new Vector3(Mathf.Sin(shotAge * 79), Mathf.Sin(shotAge * 99), 0) *
            (shake * recoil);
        bool burst = shotAge < .06f;
        flash.gameObject.SetActive(burst);
        lamp.enabled = burst;
        if (burst)
        {
            flash.localScale = Vector3.one * Mathf.Lerp(.035f, .145f, recoil);
            lamp.intensity = 2.3f * recoil;
        }
        trace.enabled = shotAge < .13f;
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
