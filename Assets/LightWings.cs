using System.Collections.Generic;
using UnityEngine;

// 疾跑时背后的能量光翼，加上两条流光。
// 每片羽毛是一块拉长的光斑，几片叠成一只翅膀；停下来时翅膀张大、变淡、散成光点
public class LightWings : MonoBehaviour
{
    private const int Feathers = 6;
    private const float Height = 1.15f, Behind = 0.32f;

    private Hero owner;
    private Color color;
    private readonly Transform[] sides = new Transform[2];
    private readonly Renderer[] skins = new Renderer[2];
    private readonly TrailRenderer[] trails = new TrailRenderer[2];
    private ParticleSystem dust;
    private bool shown;
    // 0 完全收起，1 完全张开
    private float open;
    private static Mesh wing;

    public static LightWings Create(Hero owner)
    {
        LightWings wings = new GameObject(owner.name + " 光翼").AddComponent<LightWings>();
        wings.owner = owner;
        wings.color = owner.Glow;
        wings.Build();
        return wings;
    }

    public void Show(bool show)
    {
        if (show == shown) return;
        shown = show;
        if (show) Effects.Shockwave(owner.transform.position, color * 0.8f, 1.8f, 0.35f);
        else if (!owner.IsDead && !owner.OutOfSight) Effects.Burst(transform.position, color, 18, 2.2f, 0.25f, 0.6f);
    }

    void Build()
    {
        if (wing == null) wing = WingMesh();
        for (int i = 0; i < 2; i++)
        {
            GameObject side = new GameObject("Wing", typeof(MeshFilter), typeof(MeshRenderer));
            side.transform.SetParent(transform, false);
            side.GetComponent<MeshFilter>().sharedMesh = wing;
            skins[i] = side.GetComponent<Renderer>();
            Effects.UseGlow(skins[i], color);
            sides[i] = side.transform;

            // 流光从翅膀尖端拖出来
            GameObject tip = new GameObject("Tip");
            tip.transform.SetParent(transform, false);
            tip.transform.localPosition = new Vector3(i == 0 ? -0.55f : 0.55f, -0.55f, 0f);
            Effects.AddTrail(tip, color * 0.55f, 0.4f, 0.4f);
            trails[i] = tip.GetComponent<TrailRenderer>();
            trails[i].emitting = false;
        }
        dust = Effects.AddSparkles(transform, color, 26f, 0.22f);
        Refresh();
    }

    // 英雄都动完了再跟上去，不然会慢一帧
    void LateUpdate()
    {
        if (owner == null)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 feet = owner.transform.position;
        feet.y = Ground.HeightAt(feet);
        transform.rotation = Quaternion.Euler(0f, owner.transform.eulerAngles.y, 0f);
        transform.position = feet + Vector3.up * Height - transform.forward * Behind;
        Refresh();
    }

    void Refresh()
    {
        open = Mathf.MoveTowards(open, shown ? 1f : 0f, Time.deltaTime * (shown ? 5f : 3f));
        ParticleSystem.EmissionModule emission = dust.emission;
        emission.enabled = shown;

        // 往后斜着张开，从上面的镜头看哪个方向都是展开的。
        // 扇动：往下快，往上慢
        float beat = Mathf.Sin(Time.time * 9f + Mathf.Sin(Time.time * 9f) * 0.4f) * 16f;
        for (int i = 0; i < 2; i++)
        {
            float mirror = i == 0 ? -1f : 1f;
            trails[i].emitting = shown;
            skins[i].enabled = open > 0f;
            // 张开时从小变大；收起时反而更大，同时变淡，看着像散掉
            float size = shown ? Mathf.SmoothStep(0.2f, 1f, open) : Mathf.Lerp(1.35f, 1f, open);
            sides[i].localScale = new Vector3(mirror, 1f, 1f) * (size * 1.35f);
            sides[i].localRotation = Quaternion.Euler(0f, mirror * 10f, mirror * beat) * Quaternion.Euler(-68f, 0f, 0f);
            skins[i].material.color = color * (1.7f * open * open);
        }
    }

    // 右边的翅膀：羽毛从朝上慢慢转到朝外，中间的最长。左边用负的缩放翻过去
    static Mesh WingMesh()
    {
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> corners = new List<int>();

        void Feather(Vector3 from, float angle, float length, float width, Color tint)
        {
            Vector3 along = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
            Vector3 across = new Vector3(-along.y, along.x, 0f) * width / 2f;
            int first = points.Count;
            points.AddRange(new[] { from - across, from + across, from + along * length + across, from + along * length - across });
            uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
            for (int i = 0; i < 4; i++) colors.Add(tint);
            corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        for (int i = 0; i < Feathers; i++)
        {
            float t = i / (Feathers - 1f), angle = Mathf.Lerp(80f, 2f, t);
            float length = Mathf.Lerp(1.5f, 0.95f, t) + Mathf.Sin(t * Mathf.PI) * 0.45f;
            Vector3 root = new Vector3(0.02f + t * 0.1f, 0.05f - t * 0.2f, i * -0.015f);
            Feather(root, angle, length, 0.4f, Color.white);
            // 芯子更细更亮
            Feather(root, angle, length * 0.9f, 0.16f, Color.white);
        }

        Mesh mesh = new Mesh { name = "LightWing" };
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetColors(colors);
        mesh.SetTriangles(corners, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
