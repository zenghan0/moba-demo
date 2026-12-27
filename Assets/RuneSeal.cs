using System.Collections;
using UnityEngine;

// 符文开关：地上的开关，管着自己这边的镇守法阵。放在敌方神秘商店通往水晶的侧路上。
// 攻方英雄站满 2 秒，镇守法阵关掉一会儿；守方英雄站满 2 秒，镇守法阵提前重新打开。
// 挨打会从头来，两边的人同时站着就谁也读不了。小兵和佣兵踩了没用
public class RuneSeal : MonoBehaviour
{
    public WardField field;
    public float radius = 1.7f;
    public float standTime = 2f;
    public float offTime = 60f;
    // 只限制攻方：从镇守法阵被关掉那一刻算起，过这么久才能再关一次
    public float restTime = 90f;

    // 灯：最外面的圈看镇守法阵开没开，八个符文看读条和冷却
    public Renderer frame;
    public Renderer[] runes;

    private static readonly Color Ally = new Color(0.16f, 0.62f, 1f), Foe = new Color(1f, 0.26f, 0.14f);
    private static readonly Color Dark = new Color(0.10f, 0.12f, 0.15f);

    private Hero stander;
    private float stood;
    private float readyAt;

    // 0 到 1，站了多久
    public float Progress => stood / standTime;
    public bool CanTurnOff => field != null && !field.IsOff && Time.time >= readyAt;
    public bool CanTurnOn => field != null && field.IsOff;

    void Update()
    {
        Hero hero = WhoStands();
        // 换了人、走开了、刚挨过打，都从头开始
        if (hero != stander || hero == null || Time.time - hero.LastHurtTime < 0.2f) stood = 0f;
        stander = hero;

        if (hero != null)
        {
            stood += Time.deltaTime;
            if (stood >= standTime) Switch(hero);
        }
        Paint();
    }

    // 现在站在阵上、又确实有事可做的英雄。两边都有人就算没有
    Hero WhoStands()
    {
        if (field == null) return null;

        Hero found = null;
        foreach (Unit unit in Unit.All)
        {
            if (!(unit is Hero hero) || hero.IsDead || hero.FlatDistance(transform.position) > radius) continue;
            if (found != null && found.isEnemy != hero.isEnemy) return null;
            found = hero;
        }
        if (found == null) return null;
        bool owner = found.isEnemy == field.isEnemy;
        return (owner ? CanTurnOn : CanTurnOff) ? found : null;
    }

    void Switch(Hero hero)
    {
        stood = 0f;
        Color color = hero.isEnemy ? Foe : Ally;
        Effects.Shockwave(transform.position, color, radius * 1.8f, 0.6f);
        Effects.Burst(transform.position + Vector3.up * 0.3f, color, 40, 5f, 0.3f, 0.8f);

        StartCoroutine(SendLight(color));
        if (hero.isEnemy == field.isEnemy) field.TurnOn();
        else
        {
            readyAt = Time.time + restTime;
            field.TurnOff(offTime);
        }
    }

    // 一道光贴着地面从开关跑到法阵中心，让人看出它们是连着的
    IEnumerator SendLight(Color color)
    {
        Transform spark = new GameObject("Spark").transform;
        Vector3 from = transform.position + Vector3.up * 0.3f, to = field.transform.position + Vector3.up * 0.3f;
        spark.position = from;
        Effects.AddTrail(spark.gameObject, color, 0.8f, 0.7f);
        ParticleSystem dust = Effects.AddSparkles(spark, color, 90f, 0.35f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            spark.position = Vector3.Lerp(from, to, t);
            yield return null;
        }
        spark.position = to;
        Effects.Release(dust);
        Effects.Shockwave(to, color, 3f, 0.5f);
        Destroy(spark.gameObject, 0.8f);
    }

    void Paint()
    {
        bool on = field != null && !field.IsOff;
        frame.material.color = on ? (field.isEnemy ? Foe : Ally) * 1.8f : Dark;

        // 有人在读条，就按读条亮；没人时，攻方能用几成了就亮几个
        Color color = stander != null ? stander.isEnemy ? Foe : Ally : new Color(1f, 0.8f, 0.3f) * 0.7f;
        float full = field == null ? 0f : stander != null ? Progress : 1f - Mathf.Clamp01((readyAt - Time.time) / restTime);
        for (int i = 0; i < runes.Length; i++)
            runes[i].material.color = Color.Lerp(Dark, color * 2.2f, Mathf.Clamp01(full * runes.Length - i));
    }
}
