using UnityEngine;

// 霜符塔：站在水晶和基地之间，是主塔后面的第二道防线。符文开关关不掉它。
// 自己这边的主塔倒了，它会进化，打人更疼、范围更大。可以打掉，但不拆也能推进
public class FrostTower : AuraTower
{
    // 进化以后
    public int evolvedDamage = 20;
    public float evolvedRange = 16f;
    public GameObject evolvedParts;
    public Transform gem;

    public bool IsEvolved { get; private set; }

    private Unit mainTower;

    protected override Color Tint => new Color(0.45f, 0.85f, 1f);

    protected override void Start()
    {
        base.Start();
        foreach (Unit unit in All)
            if (unit is TowerHealth && unit.isEnemy == isEnemy) mainTower = unit;
    }

    protected override void Update()
    {
        // 主塔被打掉以后，引用会变成 null
        if (!IsEvolved && (mainTower == null || mainTower.IsDead)) Evolve();
        base.Update();
    }

    void Evolve()
    {
        IsEvolved = true;
        damage = evolvedDamage;
        SetRange(evolvedRange);
        evolvedParts.SetActive(true);
        gem.localScale *= 1.5f;
        lamp.intensity *= 2.2f;
        lamp.range *= 1.6f;

        Effects.Shockwave(transform.position, Tint, 7f, 1f);
        Effects.Burst(Center, Tint, 90, 8f, 0.4f, 1.1f);
        Announcer.Say(Side + "主塔倒下，霜符塔进化了！", Tint);
    }
}
