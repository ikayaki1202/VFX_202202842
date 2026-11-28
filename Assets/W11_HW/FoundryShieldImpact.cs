using UnityEngine;

public sealed class FoundryShieldImpact : MonoBehaviour
{
    [SerializeField] private Renderer shell;

    private static readonly int HitPosition = Shader.PropertyToID("_ImpactPosition");
    private static readonly int HitTime = Shader.PropertyToID("_ImpactTime");
    private static readonly int HitMode = Shader.PropertyToID("_ImpactMode");
    private static readonly int HitColor = Shader.PropertyToID("_ImpactColor");
    private static readonly int WaveProfile = Shader.PropertyToID("_WaveProfile");

    private static readonly Vector4 BulletWave = new Vector4(3.48f, .057f, .56f, .09f);
    private static readonly Vector4 BeamWave = new Vector4(2.61f, .104f, 1.02f, .135f);
    private static readonly Vector4 BoltWave = new Vector4(1.72f, .163f, 1.39f, .28f);

    private MaterialPropertyBlock hitProperties;
    private Light bounceLight;
    private AudioSource speaker;
    private AudioClip metalTap;
    private AudioClip arcTone;
    private AudioClip coilRelease;
    private float startedAt = -2f;
    private float exposure;
    private float duration = .1f;

    private void Awake()
    {
        hitProperties = new MaterialPropertyBlock();
        var contact = new GameObject("Foundry contact light and sound", typeof(Light), typeof(AudioSource));
        contact.transform.SetParent(transform, false);
        bounceLight = contact.GetComponent<Light>();
        bounceLight.type = LightType.Point;
        bounceLight.shadows = LightShadows.None;
        bounceLight.range = 3.15f;
        bounceLight.intensity = 0f;
        speaker = contact.GetComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = .65f;
        speaker.rolloffMode = AudioRolloffMode.Linear;
        speaker.minDistance = 2.6f;
        speaker.maxDistance = 17f;
        metalTap = CreateTone("Metal panel tap", .18f, 820f, 460f, .66f);
        arcTone = CreateTone("Induction rail surge", .27f, 190f, 365f, .18f);
        coilRelease = CreateTone("Coil discharge", .48f, 248f, 64f, .32f);
    }

    public void Bullet(Vector3 point, Vector3 normal)
    {
        SetContact(point, normal, 0, new Color(.67f, 2.87f, 5.45f), BulletWave, 3.3f, .14f, metalTap);
    }

    public void Beam(Vector3 point, Vector3 normal)
    {
        SetContact(point, normal, 1, new Color(5.72f, 1.63f, .19f), BeamWave, 4.4f, .23f, arcTone);
    }

    public void Bolt(Vector3 point, Vector3 normal)
    {
        SetContact(point, normal, 2, new Color(3.94f, .42f, 6.27f), BoltWave, 6.1f, .35f, coilRelease);
    }

    private void SetContact(Vector3 point, Vector3 normal, int mode, Color color, Vector4 wave, float power, float hold, AudioClip sound)
    {
        shell.GetPropertyBlock(hitProperties);
        hitProperties.SetVector(HitPosition, point);
        hitProperties.SetFloat(HitTime, Time.timeSinceLevelLoad);
        hitProperties.SetFloat(HitMode, mode);
        hitProperties.SetColor(HitColor, color);
        hitProperties.SetVector(WaveProfile, wave);
        shell.SetPropertyBlock(hitProperties);

        bounceLight.transform.position = point + normal * .25f;
        bounceLight.color = color / color.maxColorComponent;
        startedAt = Time.time;
        exposure = power;
        duration = hold;
        speaker.PlayOneShot(sound, .41f);
    }

    private void Update()
    {
        float tail = 1f - Mathf.Clamp01((Time.time - startedAt) / duration);
        bounceLight.intensity = exposure * tail * tail;
    }

    private static AudioClip CreateTone(string title, float length, float initialPitch, float finalPitch, float texture)
    {
        const int samplesPerSecond = 32000;
        var samples = new float[Mathf.RoundToInt(samplesPerSecond * length)];
        float phase = 0f;
        for (int sample = 0; sample < samples.Length; sample++)
        {
            float t = sample / (float)samplesPerSecond;
            float progress = t / length;
            phase += Mathf.Lerp(initialPitch, finalPitch, progress) * (2f * Mathf.PI / samplesPerSecond);
            float envelope = Mathf.Min(1f, t * 210f) * Mathf.Exp(-progress * 5.3f) * (1f - progress);
            float transient = Mathf.Sin(phase * 4.17f + Mathf.Sin(phase * 6.11f)) * Mathf.Exp(-t * 22f) * texture;
            samples[sample] = envelope * (.52f * Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2.13f) + transient);
        }
        var sound = AudioClip.Create(title, samples.Length, 1, samplesPerSecond, false);
        sound.SetData(samples, 0);
        return sound;
    }

    private void OnDestroy()
    {
        Destroy(metalTap);
        Destroy(arcTone);
        Destroy(coilRelease);
    }
}
