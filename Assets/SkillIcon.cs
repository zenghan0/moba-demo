using UnityEngine;
using UnityEngine.UI;

// 一个技能格子：图标、转着变亮的冷却遮罩、剩余秒数、没解锁时变灰
public class SkillIcon : MonoBehaviour
{
    public Image icon;
    public Image shade;
    public Image flash;
    public Text seconds;

    private bool wasCooling;
    private float glow;

    public void Show(float readyIn, float cooldown, bool unlocked = true)
    {
        bool cooling = unlocked && readyIn > 0f;

        icon.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f);
        shade.fillAmount = cooling ? readyIn / cooldown : 0f;

        // 最后 1 秒显示小数，看得更准
        if (!cooling) seconds.text = "";
        else seconds.text = readyIn < 1f ? readyIn.ToString("0.0") : Mathf.CeilToInt(readyIn).ToString();

        // 冷却刚结束时闪一下，提醒可以用了
        if (wasCooling && !cooling) glow = 1f;
        wasCooling = cooling;
        glow = Mathf.Max(0f, glow - Time.deltaTime * 2.5f);
        flash.color = new Color(1f, 0.95f, 0.7f, glow * 0.8f);
    }
}
