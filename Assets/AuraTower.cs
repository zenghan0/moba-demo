using UnityEngine;

// 光环：每隔一会儿，让范围里的所有敌人变慢，还可以受一点伤。
// 霜符塔和镇守法阵共同的部分写在这里，各自特别的本事写在自己的类里
public abstract class AuraTower : Unit
{
    public float range = 13.5f;
    public int damage = 6;
    public float interval = 1f;
    // 减速的比例，和离开以后还慢多久
    public float slow = 0.25f;
    public float slowTime = 1.2f;
    public Light lamp;

    private float nextPulse;
    // 地上标出范围的那一圈
    protected GameObject ring { get; private set; }

    protected abstract Color Tint { get; }
    // 停着的时候不伤人
    protected virtual bool IsWorking => true;
    protected string Side => isEnemy ? "敌方" : "我方";

    public override bool IsStructure => true;

    protected virtual void Start()
    {
        // 地上淡淡的一圈，标出范围
        ring = Effects.AddRing(transform, Tint * 0.16f, range);
    }

    protected override void Update()
    {
        base.Update();
        if (!IsWorking || Time.time < nextPulse) return;
        nextPulse = Time.time + interval;

        // 从后往前数，因为单位死亡时可能会离开这个列表
        bool any = false;
        for (int i = All.Count - 1; i >= 0; i--)
        {
            Unit unit = All[i];
            if (!IsFoe(unit) || unit.IsNeutral || unit.IsStructure || !unit.CanBeTargeted) continue;
            if (!InRange(unit, range) || unit.IsHiddenFrom(this)) continue;

            any = true;
            unit.Chill(slow, slowTime);
            Caught(unit);
            // 伤害写 0 就只减速，不算挨打
            if (damage <= 0) continue;
            Effects.Burst(unit.transform.position + Vector3.up * 0.3f, Tint, 8, 1.6f, 0.22f, 0.6f);
            unit.TakeDamage(damage, this);
        }
        if (any) Effects.Shockwave(transform.position, Tint * 0.5f, range, 0.8f);
    }

    // 又被罩住了一次，子类可以加点效果
    protected virtual void Caught(Unit unit) { }

    protected void SetRange(float size)
    {
        range = size;
        ring.transform.localScale = Vector3.one * size * 2.3f;
    }

    protected override void Die()
    {
        Effects.Shockwave(transform.position, Tint, 5f, 0.8f);
        Effects.Burst(Center, Tint, 80, 9f, 0.4f, 0.9f);
        base.Die();
    }
}
