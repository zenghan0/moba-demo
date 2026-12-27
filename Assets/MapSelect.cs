using UnityEngine;
using UnityEngine.UI;

// 开局选地图：只打开选中的那张，其他的关掉
[DefaultExecutionOrder(-100)] // 比其他脚本先醒来，保证它们看到的已经是选好的地图
public class MapSelect : MonoBehaviour
{
    // static 的变量不跟着场景走，所以“重新开始”之后还记得选了哪张。-1 表示还没选
    private static int chosen = -1;

    public MapTheme[] maps;
    public GameObject panel;
    public Image minimapPicture;

    public static bool IsOpen { get; private set; }
    // 现在用的是第几张地图
    public static int Current => Mathf.Max(chosen, 0);

    // 每次开始运行时忘掉上次的选择
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget()
    {
        chosen = -1;
        IsOpen = false;
    }

    // 不经过界面直接指定地图
    public static void Preselect(int index)
    {
        chosen = index;
    }

    void Awake()
    {
        ShowOnly(Current);
    }

    void Start()
    {
        IsOpen = chosen < 0;
        panel.SetActive(IsOpen);
        if (IsOpen) GameManager.Instance.SetPaused(true);
    }

    // 三张卡片的按钮调用它，index 是第几张
    public void Choose(int index)
    {
        chosen = index;
        ShowOnly(index);
        IsOpen = false;
        panel.SetActive(false);
        GameManager.Instance.SetPaused(false);
    }

    void ShowOnly(int index)
    {
        for (int i = 0; i < maps.Length; i++)
            if (i != index) maps[i].gameObject.SetActive(false);

        maps[index].Show();
        minimapPicture.sprite = maps[index].minimap;
    }

    // “重选人物和地图”按钮：忘掉选择再重开，就会回到选人物界面
    public void ChangeMap()
    {
        Forget();
        HeroSelect.Forget();
        GameManager.Instance.Restart();
    }
}
