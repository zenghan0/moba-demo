using System.Collections.Generic;
using UnityEngine;

// 寻路：地图上放好一些路点，先算出任意两个路点之间最近怎么走，用的时候只要查表。
// 能直着走就直着走；走不通，才去找“绕哪个路点最近”
public static class Route
{
    private static Vector3[] spots;
    private static float[,] far;
    private static float builtFor;

    // 从 from 去 to，现在该朝哪里走
    public static Vector3 NextStop(Vector3 from, Vector3 to, Vector2 half)
    {
        if (IsClear(from, to, half)) return to;
        if (spots == null || builtFor != half.x) Build(half);

        // 最后要经过哪个路点才能看见终点：先把每个路点到终点的距离算好
        float[] toEnd = new float[spots.Length];
        for (int i = 0; i < spots.Length; i++)
            toEnd[i] = IsClear(spots[i], to, half) ? Ground.Distance(spots[i], to) : float.MaxValue;

        Vector3 best = to;
        float shortest = float.MaxValue;
        for (int i = 0; i < spots.Length; i++)
        {
            float rest = float.MaxValue;
            for (int k = 0; k < spots.Length; k++)
                if (toEnd[k] < float.MaxValue) rest = Mathf.Min(rest, far[i, k] + toEnd[k]);

            float whole = Ground.Distance(from, spots[i]) + rest;
            // 已经站在这个路点上了，就该看下一个
            if (whole >= shortest || Ground.Distance(from, spots[i]) < 0.15f) continue;
            if (!IsClear(from, spots[i], half)) continue;
            shortest = whole;
            best = spots[i];
        }

        best.y = to.y;
        return best;
    }

    // 两点之间的直线是不是全在能走的地方
    static bool IsClear(Vector3 from, Vector3 to, Vector2 half)
    {
        int steps = Mathf.CeilToInt(Ground.Distance(from, to) / 0.6f);
        for (int i = 0; i <= steps; i++)
            if (Ground.OutsideBy(Vector3.Lerp(from, to, steps == 0 ? 0f : (float)i / steps), half) > 0.08f) return false;
        return true;
    }

    static void Build(Vector2 half)
    {
        builtFor = half.x;
        List<Vector3> list = new List<Vector3>();
        for (int side = -1; side <= 1; side += 2)
        {
            // 横空地的内角、水路的两个口和中间
            float x = side * (half.x - 0.3f);
            list.Add(new Vector3(x, 0f, side * (Ground.Lane[3].z - Ground.WingHalf + 0.4f)));
            foreach (float bank in new[] { -1f, 1f })
                list.Add(new Vector3(x, 0f, Ground.RiverZ(x) + bank * (Ground.PathHalf - 0.3f)));
            foreach (float along in new[] { 12f, 16f, 20f, 24f })
                list.Add(new Vector3(side * along, 0f, Ground.RiverZ(side * along)));
        }
        foreach (Vector3[] trail in Ground.Trails) list.AddRange(trail);
        list.AddRange(Ground.Bays);
        // 弧形转角的正中间
        foreach (Ground.Bend bend in Ground.Bends)
            list.Add(bend.Center - bend.into.normalized * (bend.radius + 0.3f));
        spots = list.ToArray();

        // 先只填能直着走到的，再逐个试“从 m 那里绕一下会不会更近”
        int count = spots.Length;
        far = new float[count, count];
        for (int a = 0; a < count; a++)
        for (int b = 0; b < count; b++)
            far[a, b] = IsClear(spots[a], spots[b], half) ? Ground.Distance(spots[a], spots[b]) : 9999f;

        for (int m = 0; m < count; m++)
        for (int a = 0; a < count; a++)
        for (int b = 0; b < count; b++)
            far[a, b] = Mathf.Min(far[a, b], far[a, m] + far[m, b]);
    }
}
