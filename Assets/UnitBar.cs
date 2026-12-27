using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 头顶血条：跟着单位走。英雄的血条更大，带等级和每 100 血一格的刻度
[DefaultExecutionOrder(100)] // 等镜头移动完再摆位置，血条才不会抖
public class UnitBar : MonoBehaviour
{
    private static RectTransform canvas;

    private Unit unit;
    private Hero hero;
    private RectTransform body;
    private Image border;
    private RectTransform fill;
    private RectTransform ghost;
    private Text level;
    private float ghostRatio = 1f;
    private int tickedHealth;
    private readonly List<GameObject> ticks = new List<GameObject>();

    public static void Create(Unit unit)
    {
        if (canvas == null) canvas = MakeCanvas();

        GameObject holder = new GameObject("Bar " + unit.name, typeof(RectTransform));
        holder.transform.SetParent(canvas, false);
        holder.AddComponent<UnitBar>().Build(unit);
    }

    void Build(Unit unit)
    {
        this.unit = unit;
        hero = unit as Hero;
        float height = hero != null ? 14f : unit is MinionAI || unit is Mercenary ? 7f : 12f;

        RectTransform self = (RectTransform)transform;
        self.anchorMin = self.anchorMax = Vector2.zero;
        self.sizeDelta = new Vector2(unit.barWidth, height);

        body = Box("Border", self, unit.BorderColor);
        border = body.GetComponent<Image>();
        body.offsetMin = new Vector2(-2f, -2f);
        body.offsetMax = new Vector2(2f, 2f);

        ghost = Box("Ghost", self, new Color(1f, 0.95f, 0.85f));
        fill = Box("Fill", self, unit.BarColor);

        // 上半截亮一点，看起来有厚度
        RectTransform shine = Box("Shine", fill, new Color(1f, 1f, 1f, 0.22f));
        shine.anchorMin = new Vector2(0f, 0.55f);

        if (hero != null) level = LevelBadge(self, height);
        LateUpdate();
    }

    void LateUpdate()
    {
        if (unit == null)
        {
            Destroy(gameObject);
            return;
        }

        Camera view = Camera.main;
        if (view == null) return;

        Vector3 screen = view.WorldToScreenPoint(unit.transform.position + Vector3.up * unit.barHeight);
        bool visible = unit.ShowBar && screen.z > 0f && !(hero != null && hero.OutOfSight);
        transform.localScale = visible ? Vector3.one : Vector3.zero;
        if (!visible)
        {
            ghostRatio = 1f;
            return;
        }

        ((RectTransform)transform).anchoredPosition = (Vector2)screen / canvas.localScale.x;

        // 绿条马上变短，白条慢慢追上来，能看出刚才掉了多少血
        float ratio = (float)unit.health / unit.MaxHealth;
        ghostRatio = Mathf.Max(ratio, Mathf.MoveTowards(ghostRatio, ratio, Time.deltaTime * 0.6f));
        fill.anchorMax = new Vector2(ratio, 1f);
        // 佣兵换了主人，细边也跟着换颜色
        border.color = unit.BorderColor;
        ghost.anchorMax = new Vector2(ghostRatio, 1f);

        if (hero == null) return;
        level.text = hero.Level.ToString();
        if (tickedHealth != unit.MaxHealth) DrawTicks();
    }

    void DrawTicks()
    {
        foreach (GameObject tick in ticks) Destroy(tick);
        ticks.Clear();
        tickedHealth = unit.MaxHealth;

        for (int amount = 100; amount < tickedHealth; amount += 100)
        {
            RectTransform tick = Box("Tick", transform, new Color(0f, 0f, 0f, 0.6f));
            float x = (float)amount / tickedHealth;
            tick.anchorMin = new Vector2(x, 0.35f);
            tick.anchorMax = new Vector2(x, 1f);
            tick.sizeDelta = new Vector2(1.5f, 0f);
            ticks.Add(tick.gameObject);
        }
    }

    // ---------- 搭建用的小工具 ----------

    static RectTransform MakeCanvas()
    {
        GameObject holder = new GameObject("UnitBars", typeof(Canvas), typeof(CanvasScaler));
        Canvas made = holder.GetComponent<Canvas>();
        made.renderMode = RenderMode.ScreenSpaceOverlay;
        made.sortingOrder = -1; // 排在 HUD 后面

        CanvasScaler scaler = holder.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        return (RectTransform)holder.transform;
    }

    // 铺满父物体的一个色块
    static RectTransform Box(string name, Transform parent, Color color)
    {
        GameObject box = new GameObject(name, typeof(Image));
        box.transform.SetParent(parent, false);
        Image image = box.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Text LevelBadge(Transform parent, float height)
    {
        RectTransform badge = Box("Level", parent, new Color(0.08f, 0.1f, 0.16f, 0.95f));
        badge.anchorMin = badge.anchorMax = new Vector2(0f, 0.5f);
        badge.sizeDelta = new Vector2(24f, height + 10f);
        badge.anchoredPosition = new Vector2(-15f, 0f);

        GameObject holder = new GameObject("Number", typeof(Text));
        holder.transform.SetParent(badge, false);
        Text text = holder.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 17;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(40f, 30f);
        return text;
    }
}
