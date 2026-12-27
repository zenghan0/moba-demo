using System.Collections.Generic;
using UnityEngine;

// 贴着地面往前推开的扇形光，越远越淡。只管好看，伤害在 MageSkills 里算
public class ConeWave : MonoBehaviour
{
    private const float Life = 0.45f;

    private Color color;
    private Material skin;
    private float age;

    public static void Create(Vector3 from, Vector3 direction, float angle, float range, Color color)
    {
        GameObject made = new GameObject("ConeWave", typeof(MeshFilter), typeof(MeshRenderer));
        made.transform.SetPositionAndRotation(from + Vector3.up * 0.25f, Quaternion.LookRotation(direction));
        made.GetComponent<MeshFilter>().mesh = Fan(angle, range);
        Renderer renderer = made.GetComponent<Renderer>();
        Effects.MakeGlow(renderer, color);

        ConeWave wave = made.AddComponent<ConeWave>();
        wave.color = color;
        wave.skin = renderer.material;
        wave.Update();
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / Life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        // 先快后慢地张开，后半段变淡
        transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, 1f - (1f - t) * (1f - t));
        skin.color = color * (1.6f * (1f - t * t));
    }

    void OnDestroy()
    {
        Destroy(skin);
        Destroy(GetComponent<MeshFilter>().sharedMesh);
    }

    // 由里到外几道弧光拼成的扇形：每道弧里面暗、外沿亮
    static Mesh Fan(float angle, float range)
    {
        const int slices = 24, arcs = 3;
        List<Vector3> points = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> corners = new List<int>();

        for (int arc = 0; arc < arcs; arc++)
        {
            float inner = range * (arc + 0.15f) / arcs, outer = range * (arc + 1f) / arcs;
            float strength = 0.45f + 0.55f * (arc + 1f) / arcs;
            for (int i = 0; i <= slices; i++)
            {
                float side = i / (float)slices * 2f - 1f;
                Vector3 toward = Quaternion.Euler(0f, side * angle / 2f, 0f) * Vector3.forward;
                // 两边慢慢淡掉，不会像刀切的一样
                float edge = 1f - Mathf.Pow(Mathf.Abs(side), 4f);
                int at = points.Count;
                points.Add(toward * inner);
                points.Add(toward * outer);
                colors.Add(new Color(1f, 1f, 1f, 0.03f * edge));
                colors.Add(new Color(1f, 1f, 1f, strength * edge));
                if (i < slices) corners.AddRange(new[] { at, at + 1, at + 3, at, at + 3, at + 2 });
            }
        }

        Mesh mesh = new Mesh { name = "Fan" };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(corners, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
