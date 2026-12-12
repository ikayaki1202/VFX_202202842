using UnityEngine;
using UnityEngine.Rendering;

public sealed class W11ImpactPulse : MonoBehaviour
{
    public Renderer Surface;
    [ColorUsage(false, true)] public Color BulletColor = new Color(6.5f, 2.25f, 0.32f);
    [ColorUsage(false, true)] public Color BeamColor = new Color(0.45f, 4.9f, 6.5f);
    [ColorUsage(false, true)] public Color BoltColor = new Color(4.6f, 0.8f, 6.8f);

    public string LastAttack { get; private set; }
    public Vector3 LastPoint { get; private set; }
    public float LastHitTime { get; private set; }

    private static readonly int ImpactPosition = Shader.PropertyToID("_ImpactPosition");
    private static readonly int ImpactTime = Shader.PropertyToID("_ImpactTime");
    private static readonly int ImpactColor = Shader.PropertyToID("_ImpactColor");

    private MaterialPropertyBlock surfaceProperties;
    private ParticleSystem sparks;
    private Material sparkMaterial;
    private Texture2D sparkTexture;

    private void Awake()
    {
        if (Surface == null)
            Surface = GetComponentInChildren<Renderer>();
        surfaceProperties = new MaterialPropertyBlock();
        CreateSparkSystem();
    }

    public void Bullet(Vector3 point, Vector3 normal)
    {
        SetRing("BULLET", point, BulletColor);
        EmitBurst(point, normal, SparkTint(BulletColor), count: 16, speed: 4.1f, size: .045f, lifetime: .17f, spread: .85f);
    }

    public void Beam(Vector3 point, Vector3 normal)
    {
        SetRing("BEAM", point, BeamColor);
        EmitBurst(point, normal, SparkTint(BeamColor), count: 10, speed: 2.7f, size: .06f, lifetime: .22f, spread: 1.65f);
        EmitBurst(point, normal, Color.white, count: 4, speed: 1.0f, size: .073f, lifetime: .11f, spread: .95f);
    }

    public void Bolt(Vector3 point, Vector3 normal)
    {
        SetRing("BOLT", point, BoltColor);
        EmitBurst(point, normal, SparkTint(BoltColor), count: 17, speed: 1.9f, size: .11f, lifetime: .42f, spread: 1.2f);
    }

    private void SetRing(string attack, Vector3 point, Color color)
    {
        LastAttack = attack;
        LastPoint = point;
        LastHitTime = Time.timeSinceLevelLoad;
        if (Surface == null)
            return;

        Surface.GetPropertyBlock(surfaceProperties);
        surfaceProperties.SetVector(ImpactPosition, point);
        surfaceProperties.SetFloat(ImpactTime, LastHitTime);
        surfaceProperties.SetColor(ImpactColor, color);
        Surface.SetPropertyBlock(surfaceProperties);
    }

    private static Color SparkTint(Color hdrColor)
    {
        float brightest = Mathf.Max(1f, hdrColor.maxColorComponent);
        var tint = new Color(hdrColor.r / brightest, hdrColor.g / brightest, hdrColor.b / brightest);
        return Color.Lerp(tint, Color.white, .19f);
    }

    private void EmitBurst(Vector3 point, Vector3 normal, Color tint, int count, float speed, float size, float lifetime, float spread)
    {
        if (sparks == null)
            return;

        normal = normal.sqrMagnitude > .0001f ? normal.normalized : transform.forward;
        Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.up).normalized;
        Vector3 bitangent = Vector3.Cross(normal, tangent);
        for (int i = 0; i < count; i++)
        {
            Vector2 scatter = Random.insideUnitCircle;
            Vector3 sideways = scatter.x * tangent + scatter.y * bitangent;
            var particle = new ParticleSystem.EmitParams
            {
                position = point + normal * .032f + sideways * size * .45f,
                velocity = (normal + sideways * spread).normalized * (speed * Random.Range(.36f, 1f)),
                startSize = size * Random.Range(.58f, 1.38f),
                startLifetime = lifetime * Random.Range(.68f, 1.35f),
                startColor = Color.Lerp(tint, Color.white, Random.Range(0f, .3f))
            };
            sparks.Emit(particle, 1);
        }
    }

    private void CreateSparkSystem()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            return;

        var emitter = new GameObject("Impact Sparks");
        emitter.transform.SetParent(transform, false);
        sparks = emitter.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = 96;
        main.gravityModifier = .14f;

        var emission = sparks.emission;
        emission.enabled = false;

        var fade = sparks.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .35f), new GradientAlphaKey(0, 1) }
        };

        var sparkRenderer = emitter.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        sparkRenderer.velocityScale = .045f;
        sparkRenderer.lengthScale = 1.3f;
        sparkRenderer.shadowCastingMode = ShadowCastingMode.Off;
        sparkRenderer.receiveShadows = false;
        sparkRenderer.sortingOrder = 2;
        sparkRenderer.sharedMaterial = CreateSparkMaterial(shader);

        sparks.Play();
    }

    private Material CreateSparkMaterial(Shader shader)
    {
        const int textureSize = 32;
        var pixels = new Color32[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                var offset = new Vector2(x + .5f, y + .5f) * (2f / textureSize) - Vector2.one;
                float strength = Mathf.Pow(Mathf.Clamp01(1f - offset.magnitude), 1.65f);
                pixels[y * textureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * strength));
            }
        }

        sparkTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, true)
        {
            name = "W11 Spark Falloff",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        sparkTexture.SetPixels32(pixels);
        sparkTexture.Apply(false, true);

        sparkMaterial = new Material(shader) { name = "W11 Additive Sparks", hideFlags = HideFlags.DontSave };
        sparkMaterial.SetTexture("_BaseMap", sparkTexture);
        sparkMaterial.SetColor("_BaseColor", new Color(2.8f, 2.8f, 2.8f, 1f));
        sparkMaterial.SetFloat("_Surface", 1f);
        sparkMaterial.SetFloat("_Blend", 2f);
        sparkMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        sparkMaterial.SetInt("_DstBlend", (int)BlendMode.One);
        sparkMaterial.SetInt("_SrcBlendAlpha", (int)BlendMode.Zero);
        sparkMaterial.SetInt("_DstBlendAlpha", (int)BlendMode.One);
        sparkMaterial.SetInt("_ZWrite", 0);
        sparkMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sparkMaterial.SetOverrideTag("RenderType", "Transparent");
        sparkMaterial.renderQueue = (int)RenderQueue.Transparent;
        return sparkMaterial;
    }

    private void OnDestroy()
    {
        if (sparks != null)
            Destroy(sparks.gameObject);
        if (sparkMaterial != null)
            Destroy(sparkMaterial);
        if (sparkTexture != null)
            Destroy(sparkTexture);
    }
}
