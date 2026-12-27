using UnityEngine;

// 特效工具箱：火花、冲击波、拖尾、发光。只管好看，不影响伤害
public static class Effects
{
    private static Material dot;
    private static Material ring;

    // 发光材质放在 Assets/Resources 里，第一次用到时加载
    private static Material Dot => dot != null ? dot : dot = Resources.Load<Material>("GlowDot");
    private static Material Ring => ring != null ? ring : ring = Resources.Load<Material>("GlowRing");

    // ---------- 一次性的效果，放完自己消失 ----------

    // 火花：从一点向四周炸开
    public static void Burst(Vector3 position, Color color, int count, float speed, float size, float life = 0.5f)
    {
        ParticleSystem sparks = NewParticles("Burst", position, color, speed, size, life);

        ParticleSystem.MainModule main = sparks.main;
        main.gravityModifier = 0.6f;
        // 默认会循环播放，那样永远不会结束，也就不会自动删除
        main.loop = false;
        main.duration = life;
        main.stopAction = ParticleSystemStopAction.Destroy;

        sparks.Emit(count);
        sparks.Play();
    }

    // 闪光：一团亮光，迅速熄灭
    public static void Flash(Vector3 position, Color color, float size, float life = 0.2f)
    {
        Burst(position, color, 1, 0f, size, life);
    }

    // 冲击波：贴着地面的光圈，从小变大再变淡
    public static void Shockwave(Vector3 position, Color color, float radius, float duration = 0.4f)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Shockwave";
        Object.Destroy(quad.GetComponent<Collider>());
        quad.transform.position = new Vector3(position.x, Ground.HeightAt(position) + 0.12f, position.z);
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Renderer renderer = quad.GetComponent<Renderer>();
        renderer.sharedMaterial = Ring;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        quad.AddComponent<Shockwave>().Begin(color, radius, duration);
    }

    // ---------- 跟着物体走的效果 ----------

    // 拖尾：物体身后的一条光带
    public static void AddTrail(GameObject owner, Color color, float width, float time)
    {
        TrailRenderer trail = owner.AddComponent<TrailRenderer>();
        trail.sharedMaterial = Dot;
        trail.time = time;
        trail.startWidth = width;
        trail.endWidth = 0f;
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // 光圈：一直停在脚下，用来标出技能范围
    public static GameObject AddRing(Transform owner, Color color, float radius)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "SkillRing";
        Object.Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(owner, false);
        quad.transform.localPosition = Vector3.up * 0.12f;
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = Vector3.one * radius * 2.3f;

        Renderer renderer = quad.GetComponent<Renderer>();
        renderer.sharedMaterial = Ring;
        renderer.material.color = color * 2f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return quad;
    }

    // 光晕加上一路洒落的光点
    public static ParticleSystem AddSparkles(Transform owner, Color color, float perSecond, float size)
    {
        ParticleSystem sparkles = NewParticles("Sparkles", owner.position, color, 0.6f, size, 0.45f);
        sparkles.transform.SetParent(owner, true);

        ParticleSystem.EmissionModule emission = sparkles.emission;
        emission.enabled = true;
        emission.rateOverTime = perSecond;

        sparkles.Play();
        return sparkles;
    }

    // 让发射的光点留在原地慢慢熄灭，而不是跟着物体一起突然消失
    public static void Release(ParticleSystem particles)
    {
        if (particles == null) return;

        particles.transform.SetParent(null, true);
        particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Object.Destroy(particles.gameObject, 1.5f);
    }

    // 照亮周围地面的灯
    public static void AddLight(GameObject owner, Color color, float range, float intensity)
    {
        Light light = owner.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
    }

    // 用柔边的光斑来画，适合羽毛这种一片片的光
    public static void UseGlow(Renderer renderer, Color color)
    {
        renderer.sharedMaterial = Dot;
        renderer.material.color = color;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // 把普通材质换成发光材质
    public static void MakeGlow(Renderer renderer, Color color)
    {
        renderer.sharedMaterial = Dot;
        renderer.material.mainTexture = null;
        renderer.material.color = color * 2f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---------- 共用的粒子设置 ----------

    static ParticleSystem NewParticles(string name, Vector3 position, Color color, float speed, float size, float life)
    {
        GameObject holder = new GameObject(name);
        holder.transform.position = position;

        ParticleSystem particles = holder.AddComponent<ParticleSystem>();
        particles.Stop();

        ParticleSystem.MainModule main = particles.main;
        main.startColor = color;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        // 越老越小，最后消失
        ParticleSystem.SizeOverLifetimeModule shrink = particles.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Dot;
        return particles;
    }
}
