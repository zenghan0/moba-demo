using UnityEngine;
using UnityEngine.UI;

// 头像旁边的金币数。一次赚到一笔时，上方飘出“+多少”；每秒自动给的零钱不飘
public class GoldBadge : MonoBehaviour
{
    public Text amount;
    public Text gain;

    private int shown;
    private float left;

    void Update()
    {
        Hero hero = HeroMovement.Instance;
        if (hero == null) return;

        int change = hero.Gold - shown;
        shown = hero.Gold;
        amount.text = shown.ToString();
        if (change > 5)
        {
            gain.text = "+" + change;
            left = 1f;
        }

        left = Mathf.Max(0f, left - Time.deltaTime);
        gain.color = new Color(1f, 0.85f, 0.4f, left);
        gain.rectTransform.anchoredPosition = new Vector2(10f, 34f + (1f - left) * 22f);
    }
}
