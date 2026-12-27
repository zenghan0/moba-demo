using UnityEngine;
using UnityEngine.UI;

// 技能栏上方的增益图标：有增益时出现，显示还剩几秒
public class BuffBadge : MonoBehaviour
{
    public BuffKind kind;
    public Text seconds;
    public CanvasGroup group;

    void Update()
    {
        if (HeroMovement.Instance == null) return;

        float left = HeroMovement.Instance.BuffLeft(kind);
        group.alpha = left > 0f ? 1f : 0f;
        seconds.text = Mathf.CeilToInt(left).ToString();
    }
}
