using UnityEngine;
using UnityEngine.UI;

// 读条：回城和传送时显示在技能栏上方，平时透明
public class ChannelBar : MonoBehaviour
{
    public CanvasGroup group;
    public Text words;
    public Image fill;

    void Update()
    {
        HeroMovement hero = HeroMovement.Instance;
        bool busy = hero != null && hero.Travel.Busy;
        group.alpha = busy ? 1f : 0f;
        if (!busy) return;

        words.text = hero.Travel.Doing + "  " + hero.Travel.TimeLeft.ToString("0.0");
        fill.fillAmount = hero.Travel.Progress;
    }
}
