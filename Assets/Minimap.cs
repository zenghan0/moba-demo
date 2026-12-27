using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 小地图：把世界坐标按比例换算成图片上的位置。点小地图等于点那里的地面
public class Minimap : MonoBehaviour
{
    public static Minimap Instance { get; private set; }

    // 底图对应的世界范围，和拍底图时用的是同一个数
    private static float WorldHalf => Ground.MinimapHalf;

    public RectTransform map;
    public RectTransform view;
    public Sprite dot;
    public Sprite building;
    public Sprite playerFace;
    public Sprite enemyFace;
    public Sprite shop;

    private static readonly Color Ally = new Color(0.35f, 0.7f, 1f);
    private static readonly Color Enemy = new Color(1f, 0.35f, 0.3f);

    private readonly List<Image> marks = new List<Image>();
    private int used;
    private RuneSeal[] seals = { };

    void Awake()
    {
        Instance = this;
    }

    void Start() { seals = FindObjectsByType<RuneSeal>(); }

    void LateUpdate()
    {
        used = 0;

        foreach (Vector3 place in Ground.Shops) Mark(place, shop, 26f, Color.white);
        foreach (RuneSeal seal in seals)
        {
            // 深色圆底加一个亮点，不能用的时候亮点变灰
            Mark(seal.transform.position, dot, 17f, new Color(0.05f, 0.09f, 0.14f));
            Mark(seal.transform.position, dot, 11f, seal.CanTurnOff || seal.CanTurnOn ? new Color(1f, 0.85f, 0.4f) : Color.gray);
        }

        // 后画的盖在上面：先建筑，再小兵，最后英雄
        foreach (Unit unit in Unit.All)
            if (unit.IsStructure && !unit.IsDead)
                Mark(unit, building, unit is Nexus ? 24f : unit is TowerHealth ? 16f : 13f, ColorOf(unit));
            else if (unit is Guardian guardian && guardian.CanBeTargeted)
                Mark(unit, dot, 20f, ColorOf(unit));

        foreach (Unit unit in Unit.All)
            if (unit is Monster monster && !monster.IsDead)
                Mark(unit, monster.face, 26f, Color.white);

        foreach (Unit unit in Unit.All)
            if (unit is MinionAI)
                Mark(unit, dot, 7f, ColorOf(unit));
            else if (unit is Mercenary && !unit.IsNeutral && !unit.IsDead)
                Mark(unit, dot, 11f, ColorOf(unit));

        foreach (Unit unit in Unit.All)
        {
            if (!(unit is Hero hero) || hero.IsDead || hero.OutOfSight) continue;
            Mark(unit, dot, 30f, ColorOf(unit));
            Mark(unit, unit.isEnemy ? enemyFace : playerFace, 26f, Color.white);
        }

        for (int i = used; i < marks.Count; i++) marks[i].enabled = false;

        ShowCameraView();
    }

    static Color ColorOf(Unit unit)
    {
        return unit.isEnemy ? Enemy : Ally;
    }

    // 图标用完不删，下一帧接着用，省得反复创建
    void Mark(Unit unit, Sprite sprite, float size, Color color) { Mark(unit.transform.position, sprite, size, color); }

    void Mark(Vector3 place, Sprite sprite, float size, Color color)
    {
        if (used == marks.Count)
        {
            Image made = new GameObject("Mark", typeof(Image)).GetComponent<Image>();
            made.transform.SetParent(map, false);
            made.raycastTarget = false;
            made.rectTransform.anchorMin = made.rectTransform.anchorMax = Vector2.zero;
            marks.Add(made);
        }

        Image mark = marks[used++];
        mark.enabled = true;
        mark.sprite = sprite;
        mark.color = color;
        mark.rectTransform.sizeDelta = Vector2.one * size;
        mark.rectTransform.anchoredPosition = ToMap(place);
    }

    // 世界坐标 → 小地图：先变成 0 到 1 的比例，再乘图片大小
    Vector2 ToMap(Vector3 world)
    {
        return new Vector2(
            (world.x / WorldHalf + 1f) / 2f * map.rect.width,
            (world.z / WorldHalf + 1f) / 2f * map.rect.height
        );
    }

    // 小地图 → 世界坐标：上面的步骤倒过来
    public bool TryGetWorldPoint(Vector2 screen, out Vector3 world)
    {
        world = Vector3.zero;
        if (!RectTransformUtility.RectangleContainsScreenPoint(map, screen)) return false;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(map, screen, null, out Vector2 local);
        float x = Mathf.InverseLerp(map.rect.xMin, map.rect.xMax, local.x);
        float z = Mathf.InverseLerp(map.rect.yMin, map.rect.yMax, local.y);
        world = new Vector3((x * 2f - 1f) * WorldHalf, 0f, (z * 2f - 1f) * WorldHalf);
        return true;
    }

    // 白框：屏幕四个角对应的地面范围
    void ShowCameraView()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        for (int i = 0; i < 4; i++)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(i % 2, i / 2, 0f));
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) continue;

            Vector2 corner = ToMap(ray.GetPoint(distance));
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }

        min = Vector2.Max(min, Vector2.zero);
        max = Vector2.Min(max, map.rect.size);
        view.anchoredPosition = min;
        view.sizeDelta = max - min;
        view.SetAsLastSibling();
    }
}
