using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// 菜单“打包”：把游戏做成不用 Unity 也能运行的程序
public static class BuildSetup
{
    private const string Scene = "Assets/Scenes/LaneDemo.unity";

    // 放在 Assets 外面，免得 Unity 把打好的包又当成素材
    private const string Folder = "Build";

    // 玩家看到的名字：exe 文件名和窗口标题
    private const string GameName = "moba demo";

    [MenuItem("打包/1 设置场景、全屏和图标")]
    public static void Settings()
    {
        // 只有列在这里的场景才会被装进去，第一个就是启动时打开的
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };

        PlayerSettings.productName = GameName;

        // 全屏，分辨率跟着玩家的显示器走
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;

        Texture2D face = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/FaceKnight.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { face }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("打包设置好了");
    }

    [MenuItem("打包/2 生成 exe")]
    public static void Build()
    {
        string path = Path.GetFullPath(Path.Combine(Folder, PlayerSettings.productName + ".exe"));

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("打包失败，看上面的红色报错");
            return;
        }

        Debug.Log("打包完成：" + path);
        // 批处理模式下没有窗口可开
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(path);
    }
}
