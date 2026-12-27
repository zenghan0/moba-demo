using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 镇守法阵：兵线拐角地面上的一圈柔光，平时淡淡的，有敌人踏进来才亮一些。敌人走进去，脚下会被符文锁链缠住，走得慢。
// 它不伤人，也打不到、不挡路。敌人踩侧路上的符文开关能让它停一会儿，自己人也能踩开关提前打开
public class WardField : AuraTower
{
    // 从里到外各层圆环，每层里有阵营色的线条和金色的符文
    public Transform[] layers;
    // 锁链的样板，平时藏着，缠住谁就复制一份给谁
    public GameObject shackle;
    // 没人踩的时候，亮度是平时的几成
    public float calmLight = 0.6f;

    public bool IsOff => Time.time < offUntil;
    // 已经关了多久
    public float OffFor => IsOff ? Time.time - offSince : 0f;

    private static readonly Color Ally = new Color(0.16f, 0.62f, 1f), Foe = new Color(1f, 0.26f, 0.14f);
    private static readonly Color Ash = new Color(0.13f, 0.13f, 0.15f);

    private float offSince;
    private float offUntil;
    private bool wasOff;
    // 现在有多亮，和已经亮起来几层
    private float glow;
    private int litLayers;
    private float lampPower;
    private Material halo;
    private readonly Dictionary<Renderer, Color> bright = new Dictionary<Renderer, Color>();
    private readonly Dictionary<Unit, GameObject> chained = new Dictionary<Unit, GameObject>();

    protected override Color Tint => isEnemy ? Foe : Ally;
    protected override bool IsWorking => !IsOff;

    // 只是地上的图案，不是建筑
    public override bool IsStructure => false;
    public override bool CanBeTargeted => false;
    public override bool ShowBar => false;

    protected override void Start()
    {
        base.Start();
        glow = calmLight;
        litLayers = layers.Length;
        lampPower = lamp.intensity;
        halo = ring.GetComponent<Renderer>().material;
        foreach (Transform layer in layers)
            foreach (Renderer part in layer.GetComponentsInChildren<Renderer>()) bright[part] = part.material.color;
    }

    protected override void Update()
    {
        // 时间到了自己重新亮起来
        if (wasOff && !IsOff) Wake();
        base.Update();
        FreeThoseWhoLeft();
        Shine();
    }

    // 有人被缠住就慢慢变亮，都走了再暗下去
    void Shine()
    {
        glow = Mathf.MoveTowards(glow, chained.Count > 0 ? 1f : calmLight, Time.deltaTime * 2f);
        for (int i = 0; i < layers.Length; i++) Paint(layers[i], i < litLayers);
        lamp.intensity = IsOff ? 0f : lampPower * glow;
        // 柔光圈平时也要看得出边界，亮起来时再加一些
        halo.color = IsOff ? Ash * 0.5f : Tint * (0.25f + 0.75f * glow);
    }

    // ---------- 锁链 ----------

    protected override void Caught(Unit unit)
    {
        if (chained.ContainsKey(unit)) return;
        GameObject chain = Instantiate(shackle, unit.transform);
        chain.transform.position = new Vector3(unit.transform.position.x, Ground.HeightAt(unit.transform.position) + 0.12f, unit.transform.position.z);
        chain.transform.localScale = Vector3.one * Mathf.Max(1f, unit.radius * 1.8f) / unit.transform.lossyScale.x;
        chain.SetActive(true);
        chained[unit] = chain;
    }

    // 走出去、死了、躲起来，或者法阵关了，锁链就断开
    void FreeThoseWhoLeft()
    {
        foreach (Unit unit in new List<Unit>(chained.Keys))
        {
            if (unit != null && IsWorking && unit.CanBeTargeted && InRange(unit, range) && !unit.IsHiddenFrom(this)) continue;
            if (chained[unit] != null) Destroy(chained[unit]);
            chained.Remove(unit);
        }
    }

    // ---------- 开和关 ----------

    public void TurnOff(float seconds)
    {
        offSince = Time.time;
        offUntil = Time.time + seconds;
        wasOff = true;
        StopAllCoroutines();
        litLayers = 0;
        Effects.Shockwave(transform.position, Tint * 0.4f, 6f, 0.6f);
        Announcer.Say(isEnemy ? $"敌方镇守法阵关闭 {seconds:0} 秒！" : "我方镇守法阵被关了！踩亮符文开关可以重新打开", Tint);
    }

    public void TurnOn() { offUntil = 0f; }

    void Wake()
    {
        wasOff = false;
        Announcer.Say(Side + "镇守法阵重新亮起", Tint);
        StartCoroutine(LightUp());
    }

    // 从中心往外，一圈一圈亮起来
    IEnumerator LightUp()
    {
        while (litLayers < layers.Length)
        {
            litLayers++;
            yield return new WaitForSeconds(0.4f);
        }
        Effects.Shockwave(transform.position, Tint, range, 0.8f);
    }

    // 关着的时候是灰的，也不转
    void Paint(Transform layer, bool on)
    {
        foreach (KeyValuePair<Renderer, Color> pair in bright)
            if (pair.Key.transform.parent == layer) pair.Key.material.color = on ? pair.Value * glow : Ash;
        layer.GetComponent<Floater>().enabled = on;
    }
}
