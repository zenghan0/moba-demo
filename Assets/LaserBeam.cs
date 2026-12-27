using UnityEngine;

// 一道激光：中间一条很亮的细线，外面包一层淡淡的光。
// 平时细，表示“正瞄着你”；开火那一下变粗，再慢慢收回去
public class LaserBeam : MonoBehaviour
{
    private const float AimWidth = 0.05f;
    private const float FireWidth = 0.34f;

    private LineRenderer core;
    private LineRenderer halo;
    private Color color;
    private float power;   // 1 是刚开火，慢慢降到 0

    private static Texture2D soft;

    public static LaserBeam Create(Color color)
    {
        LaserBeam beam = new GameObject("LaserBeam").AddComponent<LaserBeam>();
        beam.color = color;
        beam.halo = beam.NewLine("Halo", 1.6f);
        beam.core = beam.NewLine("Core", 3f);
        beam.Hide();
        return beam;
    }

    public void Show(Vector3 from, Vector3 to, float charge)
    {
        power = Mathf.MoveTowards(power, 0f, Time.deltaTime / 0.25f);
        // 蓄力时轻轻抖，越快开火抖得越厉害
        float aim = AimWidth * (1f + charge * (1.4f + Mathf.Sin(Time.time * 60f) * 0.5f));
        float width = Mathf.Lerp(aim, FireWidth, power * power);

        foreach (LineRenderer line in new[] { core, halo })
        {
            line.enabled = true;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }
        core.widthMultiplier = width;
        halo.widthMultiplier = width * 4.5f;
        Tint(core, Color.Lerp(color, Color.white, 0.55f), Mathf.Lerp(0.55f, 1f, power));
        Tint(halo, color, Mathf.Lerp(0.18f + charge * 0.15f, 0.8f, power));
    }

    public void Fire() { power = 1f; }

    public void Hide()
    {
        power = 0f;
        core.enabled = halo.enabled = false;
    }

    static void Tint(LineRenderer line, Color color, float alpha)
    {
        color.a = alpha;
        line.startColor = line.endColor = color;
    }

    LineRenderer NewLine(string name, float bright)
    {
        LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.positionCount = 2;
        line.numCapVertices = 4;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.sharedMaterial = Resources.Load<Material>("GlowDot");
        line.material.mainTexture = Soft();
        line.material.color = Color.white * bright;
        return line;
    }

    // 横着看中间亮、两边暗的小图，光束的边缘就是柔的
    static Texture2D Soft()
    {
        if (soft != null) return soft;
        soft = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++)
        {
            float edge = Mathf.Abs(y - 15.5f) / 15.5f, light = Mathf.Pow(1f - edge, 1.6f);
            soft.SetPixel(0, y, new Color(1f, 1f, 1f, light));
        }
        soft.Apply();
        return soft;
    }

    void OnDestroy()
    {
        Destroy(core.material);
        Destroy(halo.material);
    }
}
