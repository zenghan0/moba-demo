using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 顶部菜单“音乐”：把 Assets/Music 里的四首歌放进场景，并在 Esc 菜单里加上音量
public static class MusicSetup
{
    [MenuItem("音乐/1 放背景音乐，加音量滑块")]
    public static void Build()
    {
        foreach (Music old in Object.FindObjectsByType<Music>()) Object.DestroyImmediate(old.gameObject);
        Music music = new GameObject("Music").AddComponent<Music>();
        music.menu = Song("Menu", 1f, 0.8f, 84.4f);
        music.maps = new[]
        {
            Song("Forest", 0.78f, 2.1f, 153.5f),
            Song("Glacier", 0.46f, 0f, 82f),
            Song("Shadow", 0.4f, 0f, 42.5f),
        };
        UISetup.PausePanel();
        EditorSceneManager.MarkSceneDirty(music.gameObject.scene);
    }

    static Tune Song(string name, float level, float from, float to)
    {
        return new Tune { clip = Clip(name), level = level, from = from, to = to };
    }

    static AudioClip Clip(string name)
    {
        string path = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Music" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .First(file => System.IO.Path.GetFileNameWithoutExtension(file) == name);

        // 歌很长，边放边读，不用一次全装进内存
        AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
