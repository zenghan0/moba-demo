using System.Collections;
using UnityEngine;

// 召唤水晶：塔还在时打不动。碎掉以后，对方每波多出一个超级兵，自己的基地也能被打了；
// 过一段时间会重新长出来
public class Crystal : Unit
{
    public TowerHealth guardTower;
    public float rebuildTime = 60f;
    // 会碎的那部分，底座一直留着
    public Transform gem;

    private const float GrowTime = 1.5f;
    private float rebuildAt;

    public override bool IsStructure => true;
    public override bool CanBeTargeted => base.CanBeTargeted && guardTower == null;
    // 还要多久长好，完好时是 0
    public float RebuildIn => IsDead ? Mathf.Max(0f, rebuildAt - Time.time) : 0f;

    // 某一方的水晶是不是碎着
    public static bool IsBroken(bool enemySide)
    {
        foreach (Unit unit in All)
            if (unit is Crystal crystal && crystal.isEnemy == enemySide) return crystal.IsDead;
        return false;
    }

    // 基地被打掉会删除自己；水晶只是碎了，还要留在场上等重生
    protected override void Die()
    {
        rebuildAt = Time.time + rebuildTime;
        Effects.Shockwave(transform.position, BarColor, 5f, 0.8f);
        Effects.Flash(Center, BarColor, 8f, 0.4f);
        Effects.Burst(Center, BarColor, 90, 11f, 0.5f, 1f);
        StartCoroutine(Rebuild());
    }

    IEnumerator Rebuild()
    {
        gem.gameObject.SetActive(false);
        yield return new WaitForSeconds(rebuildTime - GrowTime);

        // 从小到大长出来
        gem.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / GrowTime)
        {
            gem.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }

        gem.localScale = Vector3.one;
        health = MaxHealth;
        Effects.Shockwave(transform.position, BarColor, 3f, 0.8f);
    }
}
