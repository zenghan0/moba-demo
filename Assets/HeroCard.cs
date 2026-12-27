using UnityEngine;
using UnityEngine.UI;

// 选人物界面上的一张卡片：选中时亮一些、大一点，没选中时暗下去
public class HeroCard : MonoBehaviour
{
    public Image border;
    public Image picture;

    public void SetPicked(bool picked)
    {
        border.color = picture.color = picked ? Color.white : new Color(0.5f, 0.5f, 0.55f);
        transform.localScale = Vector3.one * (picked ? 1.05f : 0.97f);
    }
}
