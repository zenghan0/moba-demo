using System;
using System.Collections;
using UnityEngine;

// 回城和传送。两个都是“站着读条，读完换个地方”，所以共用一套读条，只有最后做的事不同
public class HeroTravel : MonoBehaviour
{
    [Header("B：回城，挨打会中断")]
    public float recallTime = 3f;

    [Header("D：传送到己方的塔或小兵身边")]
    public float teleportTime = 1.5f;
    public float teleportCooldown = 60f;

    private static readonly Color Blue = new Color(0.3f, 0.7f, 1f);
    private static readonly Color Purple = new Color(0.72f, 0.45f, 1f);

    // 正在读什么条，没在读时是 null
    public string Doing { get; private set; }
    public float Progress { get; private set; }
    public float TimeLeft { get; private set; }
    // 编辑器重新编译后，null 会变成空文字，所以两种都算“没在读条”
    public bool Busy => !string.IsNullOrEmpty(Doing);
    public float TeleportReadyIn => Mathf.Max(0f, teleportReadyTime - Time.time);

    private Hero hero;
    private float teleportReadyTime;
    private bool stopsWhenHurt;
    private Coroutine channel;
    private GameObject ring;
    private GameObject mark;
    private ParticleSystem sparkles;

    void Awake()
    {
        hero = GetComponent<Hero>();
    }

    // ---------- 两个技能 ----------

    public void Recall()
    {
        if (Busy || !hero.CanAttack) return;

        Begin("回城", recallTime, Blue, true, () => hero.AppearAt(hero.SpawnPoint));
    }

    public void Teleport(Vector3 aim)
    {
        if (Busy || !hero.CanAttack || TeleportReadyIn > 0f) return;

        Unit friend = FindFriend(aim);
        if (friend == null) return;

        Begin("传送", teleportTime, Purple, false, () =>
        {
            // 读条时小兵死了，就传不过去，也不进入冷却
            if (friend == null) return;
            teleportReadyTime = Time.time + teleportCooldown;
            // 落在靠自己家的那一边
            Vector3 home = (hero.SpawnPoint - friend.transform.position).normalized;
            hero.AppearAt(friend.transform.position + home * (friend.radius + 1.5f));
        });
        // 在目标脚下也画个圈，自己和对手都能看见要落在哪里
        mark = Effects.AddRing(friend.transform, Purple, 1.8f);
    }

    // 离鼠标最近的己方塔或小兵
    Unit FindFriend(Vector3 aim)
    {
        Unit best = null;
        foreach (Unit unit in Unit.All)
        {
            if (unit.isEnemy != hero.isEnemy || unit.IsNeutral || unit.IsDead) continue;
            if (!(unit is TowerHealth) && !(unit is MinionAI)) continue;
            if (best == null || unit.FlatDistance(aim) < best.FlatDistance(aim)) best = unit;
        }
        return best;
    }

    // ---------- 读条 ----------

    // finish 是一段“读完再做的事”，像数据一样交进来，先存着，到时候才执行
    void Begin(string name, float seconds, Color color, bool stopsWhenHurt, Action finish)
    {
        hero.Stop();
        Doing = name;
        this.stopsWhenHurt = stopsWhenHurt;
        ring = Effects.AddRing(transform, color, 1.5f);
        sparkles = Effects.AddSparkles(transform, color, 60f, 0.35f);
        channel = StartCoroutine(Channel(seconds, color, finish));
    }

    IEnumerator Channel(float seconds, Color color, Action finish)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Progress = t / seconds;
            TimeLeft = seconds - t;
            yield return null;
        }

        Vector3 from = transform.position;
        CleanUp();
        finish();
        foreach (Vector3 place in new[] { from, transform.position })
        {
            Effects.Shockwave(place, color, 2.4f, 0.5f);
            Effects.Burst(place + Vector3.up, color, 35, 6f, 0.35f, 0.6f);
        }
    }

    // 走路、攻击、放技能、死亡都会打断
    public void Interrupt()
    {
        if (!Busy) return;
        StopCoroutine(channel);
        CleanUp();
    }

    public void OnHurt()
    {
        if (stopsWhenHurt) Interrupt();
    }

    void CleanUp()
    {
        Doing = null;
        Destroy(ring);
        if (mark != null) Destroy(mark);
        Effects.Release(sparkles);
    }
}
