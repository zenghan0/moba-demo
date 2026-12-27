using System.Collections;
using UnityEngine;

// 生命圣杯：挂在英雄身上。血太少时自己触发，几秒内慢慢回血，身边自己雇的佣兵也跟着回
public class Grail : MonoBehaviour
{
    public float trigger = 0.4f;
    public float healRatio = 0.25f;
    public float healTime = 3f;
    public float cooldown = 45f;
    public float reach = 8f;

    private static readonly Color Light = new Color(0.45f, 1f, 0.6f);
    private const int Steps = 6;

    private Hero owner;
    private float readyAt;

    void Awake() { owner = GetComponent<Hero>(); }

    void Update()
    {
        if (owner.IsDead || Time.time < readyAt || owner.health >= owner.MaxHealth * trigger) return;
        readyAt = Time.time + cooldown;
        StartCoroutine(Pour());
    }

    // 分成几小份来回，每份之间等一会儿
    IEnumerator Pour()
    {
        Effects.Flash(owner.Center, Light, 4f, 0.4f);
        for (int i = 0; i < Steps; i++)
        {
            // 倒下就停，剩下的不留到复活以后
            if (owner.IsDead) yield break;

            foreach (Unit unit in Unit.All)
            {
                bool friend = unit == owner || unit is Mercenary helper && helper.Owner == owner;
                if (!friend || unit.IsDead || unit.FlatDistance(owner.transform.position) > reach) continue;
                unit.Heal(Mathf.RoundToInt(unit.MaxHealth * healRatio / Steps));
                Effects.Burst(unit.Center, Light, 12, 2.5f, 0.28f, 0.7f);
            }
            Effects.Shockwave(owner.transform.position, Light, 2.4f, 0.5f);
            yield return new WaitForSeconds(healTime / Steps);
        }
    }
}
