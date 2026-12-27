using UnityEngine;
using UnityEngine.UI;

// 开局选人物：选好以后再选地图。对手从另外两类里随机
[DefaultExecutionOrder(-90)] // 排在选地图后面、其他脚本前面
public class HeroSelect : MonoBehaviour
{
    // 和选地图一样用 static，“重新开始”之后还记得。-1 表示还没选、对手随机
    private static int chosen = -1;
    private static int fixedFoe = -1;

    public static bool IsOpen { get; private set; }

    [Header("能选的职业")]
    public SkillSet[] kinds;

    [Header("界面")]
    public GameObject panel;
    public HeroCard[] cards;
    public Image[] noteIcons;
    public Text[] noteTitles;
    public Text[] noteWords;

    [Header("选完要跟着换的头像和图标")]
    public GameHUD hud;
    public Minimap minimap;
    public Image portrait;
    public Image passive;
    public Image allyFace;
    public Image enemyFace;

    private int picked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget()
    {
        chosen = fixedFoe = -1;
        IsOpen = false;
    }

    // 不经过界面直接指定双方
    public static void Preselect(int hero, int foe)
    {
        chosen = hero;
        fixedFoe = foe;
    }

    void Start()
    {
        panel.transform.SetAsLastSibling();
        picked = Mathf.Max(chosen, 0);
        Enter();
        if (chosen < 0) Open();
        else panel.SetActive(false);
    }

    // 打开这个界面。选地图界面上的“上一步”也调用它
    public void Open()
    {
        IsOpen = true;
        panel.SetActive(true);
        GameManager.Instance.SetPaused(true);
        Pick(picked);
    }

    // 点一张卡片：亮起来，下面换成它的技能
    public void Pick(int index)
    {
        picked = index;
        for (int i = 0; i < cards.Length; i++) cards[i].SetPicked(i == index);

        SkillSet kind = kinds[index];
        SkillNote[] notes = { kind.passive, kind.q, kind.w, kind.e, kind.r };
        for (int i = 0; i < notes.Length; i++)
        {
            noteIcons[i].sprite = notes[i].icon;
            noteTitles[i].text = (i == 0 ? "被动" : "QWER"[i - 1].ToString()) + "  " + notes[i].title;
            noteWords[i].text = notes[i].words;
        }
    }

    // “下一步”按钮：关掉自己，露出下面的选地图界面
    public void Next()
    {
        chosen = picked;
        Enter();
        IsOpen = false;
        panel.SetActive(false);
        if (!MapSelect.IsOpen) GameManager.Instance.SetPaused(false);
    }

    // 双方变成选好的职业，界面上的头像和技能图标跟着换
    void Enter()
    {
        int foe = fixedFoe;
        // 往后数一个或两个，绕一圈，就不会和自己一样
        if (foe < 0) foe = (picked + Random.Range(1, kinds.Length)) % kinds.Length;

        SkillSet mine = kinds[picked], theirs = kinds[foe];
        foreach (Unit unit in Unit.All.ToArray())
            if (unit is Hero hero) hero.Become(hero.isEnemy ? theirs : mine);

        portrait.sprite = allyFace.sprite = minimap.playerFace = mine.face;
        enemyFace.sprite = minimap.enemyFace = theirs.face;
        passive.sprite = mine.passive.icon;
        hud.q.icon.sprite = mine.q.icon;
        hud.w.icon.sprite = mine.w.icon;
        hud.e.icon.sprite = mine.e.icon;
        hud.r.icon.sprite = mine.r.icon;
    }
}
