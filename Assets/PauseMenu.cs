using UnityEngine;
using UnityEngine.InputSystem;

// Esc 菜单：暂停、继续、重新开始、退出
public class PauseMenu : MonoBehaviour
{
    public GameObject panel;

    void Update()
    {
        // 选人物、选地图时还没开打，Esc 不起作用
        if (HeroSelect.IsOpen || MapSelect.IsOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Show(!panel.activeSelf);

        // 全屏时把鼠标留在游戏画面里，推屏幕边缘移动镜头时不会滑到别的屏幕
        if (!Application.isEditor && Screen.fullScreen)
        {
            bool free = panel.activeSelf || GameManager.Instance.IsOver;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Confined;
        }
    }

    void Show(bool open)
    {
        panel.SetActive(open);
        GameManager.Instance.SetPaused(open);
    }

    // 下面三个由按钮调用

    public void Continue()
    {
        Show(false);
    }

    public void Restart()
    {
        GameManager.Instance.Restart();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        // 编辑器里没有程序可以关，改成停止运行
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
