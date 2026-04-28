using UnityEngine;

/// <summary>
/// Procedural 2D snow effect for a platformer.
///
/// SETUP:
///   1. Attach this script to an empty GameObject 
///   2. Tweak values in the Inspector.
/// </summary>
public class SnowEffect2D : MonoBehaviour
{
    [Header("General")]
    [Tooltip("The camera the snow follows. Auto-finds Main Camera if empty.")]
    public Camera targetCamera;
    [Tooltip("Offset the emitter above the camera top edge.")]
    public float emitterYOffset = 2f;

    [Header("Snowflake Appearance")]
    public Color snowColorMin = new Color(0.9f, 0.92f, 1f, 0.6f);
    public Color snowColorMax = new Color(1f, 1f, 1f, 1f);
    [Tooltip("Smallest snowflake size.")]
    public float sizeMin = 0.03f;
    [Tooltip("Largest snowflake size.")]
    public float sizeMax = 0.1f;

    [Header("Emission")]
    [Tooltip("Snowflakes emitted per second.")]
    public float emissionRate = 80f;
    [Tooltip("Maximum particles alive at once.")]
    public int maxParticles = 500;

    [Header("Fall Speed")]
    public float fallSpeedMin = 0.8f;
    public float fallSpeedMax = 2.5f;

    [Header("Wind")]
    [Tooltip("Base horizontal wind strength.")]
    public float windStrength = 0.5f;
    [Tooltip("How much the wind oscillates over time.")]
    public float windVariation = 0.8f;
    [Tooltip("Speed of wind direction changes.")]
    public float windChangeSpeed = 0.3f;

    [Header("Turbulence / Drift")]
    [Tooltip("Adds a gentle swirling motion to each flake.")]
    public float turbulenceStrength = 0.15f;
    public float turbulenceFrequency = 1.5f;

    [Header("Ground Accumulation (Optional)")]
    public bool useAccumulation = false;
    [Tooltip("Tag on ground objects where snow collects.")]
    public string groundTag = "Ground";
    [Tooltip("Color of accumulated snow patches.")]
    public Color accumulationColor = new Color(0.95f, 0.95f, 1f, 0.7f);
    [Tooltip("Max height the snow pile grows to.")]
    public float maxAccumulationHeight = 0.3f;
    [Tooltip("How fast snow accumulates.")]
    public float accumulationSpeed = 0.02f;

    [Header("Sorting")]
    [Tooltip("Sorting layer name for snowflakes.")]
    public string sortingLayerName = "Default";
    [Tooltip("Order in layer (set high to render in front).")]
    public int orderInLayer = 100;

    //  Private 
    private ParticleSystem snowPS;
    private ParticleSystem.Particle[] particles;
    private float currentWind;

    

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        CreateSnowParticleSystem();
    }

    private void Update()
    {
        FollowCamera();
        UpdateWind();
    }

    private void LateUpdate()
    {
        ApplyTurbulence();
    }

    // Particle System Setup (fully procedural) 

    private void CreateSnowParticleSystem()
    {
        // Create a child GameObject for the particle system
        GameObject psObj = new GameObject("_SnowParticles");
        psObj.transform.SetParent(transform);
        psObj.transform.localPosition = Vector3.zero;

        snowPS = psObj.AddComponent<ParticleSystem>();
        snowPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Main Module 
        var main = snowPS.main;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = maxParticles;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 10f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(snowColorMin, snowColorMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Emission 
        var emission = snowPS.emission;
        emission.rateOverTime = emissionRate;

        // Shape: box along top of camera 
        var shape = snowPS.shape;
        shape.shapeType = ParticleSystemShapeType.Rectangle;
        float camHeight = targetCamera.orthographicSize * 2f;
        float camWidth  = camHeight * targetCamera.aspect;
        shape.scale = new Vector3(camWidth + 4f, 0.1f, 1f);
        shape.rotation = new Vector3(0f, 0f, 0f);

        // Velocity over Lifetime (downward fall + wind) 
        var vel = snowPS.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.y = new ParticleSystem.MinMaxCurve(-fallSpeedMax, -fallSpeedMin);
        vel.x = new ParticleSystem.MinMaxCurve(-windStrength, windStrength);

        // Size over Lifetime (subtle fade-in)
        var sol = snowPS.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0f);
        sizeCurve.AddKey(0.05f, 1f);
        sizeCurve.AddKey(0.9f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // Rotation over Lifetime
        var rot = snowPS.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        // Renderer
        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerName = sortingLayerName;
        renderer.sortingOrder = orderInLayer;

        // Use the default particle material (white circle)
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        renderer.material.SetFloat("_Mode", 0); // Additive blending off
        renderer.material.color = Color.white;

        // Collision (for accumulation)
        if (useAccumulation)
        {
            var collision = snowPS.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision2D;
            collision.bounce = new ParticleSystem.MinMaxCurve(0f);
            collision.lifetimeLoss = new ParticleSystem.MinMaxCurve(1f);
            collision.sendCollisionMessages = true;
        }

        snowPS.Play();
        particles = new ParticleSystem.Particle[maxParticles];
    }

    // Follow Camera 

    private void FollowCamera()
    {
        if (targetCamera == null) return;

        Vector3 camPos = targetCamera.transform.position;
        float topY = camPos.y + targetCamera.orthographicSize + emitterYOffset;
        transform.position = new Vector3(camPos.x, topY, 0f);
    }

    // Wind

    private void UpdateWind()
    {
        currentWind = windStrength
                    + Mathf.Sin(Time.time * windChangeSpeed) * windVariation;

        var vel = snowPS.velocityOverLifetime;
        vel.x = new ParticleSystem.MinMaxCurve(currentWind - 0.3f, currentWind + 0.3f);
    }

    // Turbulence (gentle swirl per-particle)

    private void ApplyTurbulence()
    {
        if (snowPS == null || turbulenceStrength <= 0f) return;

        int count = snowPS.GetParticles(particles);
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = particles[i].position;
            float noise = Mathf.PerlinNoise(
                pos.x * turbulenceFrequency + Time.time,
                pos.y * turbulenceFrequency
            ) - 0.5f;

            Vector3 vel = particles[i].velocity;
            vel.x += noise * turbulenceStrength;
            particles[i].velocity = vel;
        }
        snowPS.SetParticles(particles, count);
    }

    //Accumulation (optional)

    private void OnParticleCollision(GameObject other)
    {
        if (!useAccumulation) return;
        if (!other.CompareTag(groundTag)) return;

        // Find or create a snow layer on this ground piece
        Transform snowLayer = other.transform.Find("_SnowLayer");
        if (snowLayer == null)
        {
            GameObject layerObj = new GameObject("_SnowLayer");
            layerObj.transform.SetParent(other.transform);

            // Position at the top of the ground collider
            Collider2D col = other.GetComponent<Collider2D>();
            if (col != null)
            {
                float topY = col.bounds.max.y - other.transform.position.y;
                layerObj.transform.localPosition = new Vector3(0f, topY, 0f);
            }
            else
            {
                layerObj.transform.localPosition = Vector3.zero;
            }

            SpriteRenderer sr = layerObj.AddComponent<SpriteRenderer>();
            sr.sprite = CreateWhitePixelSprite();
            sr.color  = accumulationColor;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = orderInLayer - 1;

            Collider2D groundCol = other.GetComponent<Collider2D>();
            float width = groundCol != null ? groundCol.bounds.size.x : 1f;
            layerObj.transform.localScale = new Vector3(width, 0.01f, 1f);

            snowLayer = layerObj.transform;
        }

        // Grow the snow layer
        Vector3 s = snowLayer.localScale;
        if (s.y < maxAccumulationHeight)
        {
            s.y += accumulationSpeed * Time.deltaTime;
            snowLayer.localScale = s;
        }
    }

    //  Helpers 

    /// <summary>Creates a 1×1 white sprite at runtime so no assets are needed.</summary>
    private Sprite CreateWhitePixelSprite()
    {
        Texture2D tex = new Texture2D(4, 4);
        Color[] pixels = new Color[16];
        for (int i = 0; i < 16; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f);
    }

    //  Public Controls

    /// <summary>Adjust snowfall intensity at runtime (0 = stop, 1 = normal, 2 = blizzard).</summary>
    public void SetIntensity(float multiplier)
    {
        var emission = snowPS.emission;
        emission.rateOverTime = emissionRate * Mathf.Max(0f, multiplier);

        var main = snowPS.main;
        main.maxParticles = Mathf.RoundToInt(maxParticles * Mathf.Max(0.1f, multiplier));
    }

    /// <summary>Smoothly transition to blizzard-like conditions.</summary>
    public void SetBlizzard(bool active)
    {
        if (active)
        {
            windStrength = 2.5f;
            windVariation = 1.5f;
            SetIntensity(3f);
        }
        else
        {
            windStrength = 0.5f;
            windVariation = 0.8f;
            SetIntensity(1f);
        }
    }
}