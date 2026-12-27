using System.Collections.Generic;
using UnityEngine;

// 一片草丛。英雄站在里面时，外面的敌人看不见（规则写在 Hero.IsHiddenFrom 里）
public class Bush : MonoBehaviour
{
    public static readonly List<Bush> All = new List<Bush>();

    // 一半的长和宽
    public Vector2 halfSize = new Vector2(1.3f, 2.8f);

    private Material material;

    void Awake() { material = GetComponent<Renderer>().material; }
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        HeroMovement player = HeroMovement.Instance;
        bool inside = player != null && !player.IsDead && Contains(player.transform.position);
        material.SetFloat("_Inside", inside ? 1f : 0f);
    }

    public bool Contains(Vector3 point)
    {
        Vector3 away = point - transform.position;
        return Mathf.Abs(away.x) <= halfSize.x && Mathf.Abs(away.z) <= halfSize.y;
    }

    // 某个位置在哪片草丛里，不在草丛里就返回 null
    public static Bush At(Vector3 point)
    {
        foreach (Bush bush in All)
            if (bush.Contains(point)) return bush;
        return null;
    }
}
