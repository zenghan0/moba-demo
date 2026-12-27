using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 菜单“界面”：把 HUD 的画布搭进场景。搭好以后可以直接在场景里拖动调整，不需要再运行
public static class UISetup
{
    private const string Folder = "Assets/UI/";
    private static readonly Color Gold = new Color(0.93f, 0.78f, 0.45f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // 从正上方拍一张当前地图，存成 name.png。会动的东西要先藏好
    public static Sprite MinimapPicture(string name)
    {
        const int size = 800;

        Camera camera = new GameObject("MinimapCamera").AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(Vector3.up * 60f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
        camera.orthographic = true;
        camera.orthographicSize = Ground.MinimapHalf;
        camera.aspect = 1f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.1f, 0.2f, 0.15f);

        // 相机离地很远，不关雾的话底图会是一片灰
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;

        RenderTexture target = new RenderTexture(size, size, 24) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();

        RenderSettings.fog = fog;

        RenderTexture.active = target;
        Texture2D picture = new Texture2D(size, size, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
        System.IO.File.WriteAllBytes(Folder + name + ".png", picture.EncodeToPNG());
        RenderTexture.active = null;

        Object.DestroyImmediate(camera.gameObject);
        AssetDatabase.Refresh();
        return Sprite(name);
    }

    [MenuItem("界面/1 搭 HUD")]
    public static void BuildHud()
    {
        // 去掉旧的 HUD，重复运行也只会有一份
        foreach (GameHUD old in Object.FindObjectsByType<GameHUD>())
            if (old.GetComponent<Canvas>() != null) Object.DestroyImmediate(old.gameObject);
            else Object.DestroyImmediate(old);

        GameObject root = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        // 按 1920×1080 设计，其他屏幕按高度等比缩放
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameHUD hud = root.AddComponent<GameHUD>();
        HeroPanel(root.transform, hud);
        ScorePanel(root.transform, hud);
        MinimapPanel(root.transform);
        Hints(root.transform, hud);
        Result(root.transform, hud);
        PausePanel();
        BuffPanel();
        TravelPanel();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        foreach (Hero hero in Object.FindObjectsByType<Hero>())
        {
            hero.barWidth = 110f;
            EditorUtility.SetDirty(hero);
        }

        Undo.RegisterCreatedObjectUndo(root, "搭 HUD");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
    }

    // 加到已有的 HUD 上，不会动其他面板的位置
    [MenuItem("界面/2 加 Esc 菜单")]
    public static void PausePanel()
    {
        Transform root = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform old = root.Find("Pause");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        if (!root.TryGetComponent(out PauseMenu menu)) menu = root.gameObject.AddComponent<PauseMenu>();

        Image shade = Picture("Pause", root, Center, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0.65f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        // 挡住后面的按钮
        shade.raycastTarget = true;
        menu.panel = shade.gameObject;

        Transform panel = Panel("Panel", shade.transform, Center, new Vector2(0f, 40f), new Vector2(480f, 660f)).transform;
        Label("Title", panel, Center, new Vector2(0f, 255f), new Vector2(400f, 90f), 54, Gold).text = "暂停";
        MusicVolume(panel, 172f);
        TextButton("Continue", panel, 65f, "继续 (Esc)", menu.Continue);
        TextButton("Restart", panel, -35f, "重新开始", menu.Restart);
        if (root.TryGetComponent(out MapSelect select))
            TextButton("ChangeMap", panel, -135f, "重选人物和地图", select.ChangeMap);
        TextButton("Quit", panel, -235f, "退出游戏", menu.Quit);
        shade.gameObject.SetActive(false);

        // 开局提示里也写上
        Transform keys = root.Find("Hints/Keys");
        if (keys != null && !keys.GetComponent<Text>().text.Contains("Esc"))
            keys.GetComponent<Text>().text = keys.GetComponent<Text>().text.Replace("停下", "停下　　Esc　菜单");

        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
    }

    // 一行字，下面一根可以拖的滑块
    static void MusicVolume(Transform panel, float y)
    {
        Image track = Picture("MusicVolume", panel, Center, new Vector2(0f, y - 18f), new Vector2(340f, 12f), null, new Color(0.05f, 0.08f, 0.13f));
        // 点在滑块旁边也要管用，所以铺一块看不见的大一点的区域
        Image touch = Picture("Touch", track.transform, Center, Vector2.zero, new Vector2(360f, 44f), null, Color.clear);
        touch.raycastTarget = true;

        Image fill = Picture("Fill", track.transform, Center, Vector2.zero, Vector2.zero, null, Gold);
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        Image knob = Picture("Knob", track.transform, Center, Vector2.zero, new Vector2(16f, 34f), null, Color.white);
        knob.raycastTarget = true;

        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = knob.rectTransform;
        slider.targetGraphic = knob;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        knob.rectTransform.sizeDelta = new Vector2(16f, 22f);

        VolumeSlider volume = track.gameObject.AddComponent<VolumeSlider>();
        volume.slider = slider;
        volume.words = Label("Words", panel, Center, new Vector2(0f, y + 14f), new Vector2(340f, 40f), 24, Color.white);
    }

    // 加到已有的 HUD 上：两个增益图标、更宽的小地图、一句提示
    [MenuItem("界面/4 加增益图标，换方形小地图")]
    public static void BuffPanel()
    {
        Transform hud = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform root = hud.Find("HeroPanel");
        Transform old = root.Find("Buffs");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject holder = new GameObject("Buffs", typeof(RectTransform));
        holder.transform.SetParent(root, false);
        BuffIcon(holder.transform, BuffKind.Violet, -100f, "灼烧 回血 加速");
        BuffIcon(holder.transform, BuffKind.Amber, 170f, "受到伤害 -20%");
        BuffIcon(holder.transform, BuffKind.Shadow, 35f, "隐身", 58f);

        RectTransform map = Object.FindAnyObjectByType<Minimap>().map;
        RectTransform frame = (RectTransform)map.parent;
        map.sizeDelta = Vector2.one * 326f;
        frame.sizeDelta = Vector2.one * 346f;
        frame.anchoredPosition = new Vector2(-10f - frame.sizeDelta.x / 2f, frame.anchoredPosition.y);

        hud.Find("Hints/Goal").GetComponent<Text>().text = "按顺序拆：防御塔、召唤水晶、基地\n岩甲兽和守护龙会轮流守水晶\n打倒河两头的石灵能拿到增益";
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    // 技能栏右边的回城和传送，以及读条
    [MenuItem("界面/5 加回城和传送")]
    public static void TravelPanel()
    {
        GameHUD hud = Object.FindAnyObjectByType<GameHUD>();
        Transform root = hud.transform.Find("HeroPanel");
        foreach (string name in new[] { "Travel", "Channel" })
        {
            Transform old = root.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        Transform panel = Panel("Travel", root, Center, new Vector2(396f, 0f), new Vector2(84f, 148f)).transform;
        hud.b = Skill("B", panel, 0f);
        hud.d = Skill("D", panel, 0f);
        foreach (SkillIcon icon in new[] { hud.b, hud.d })
        {
            icon.transform.localScale = Vector3.one * 0.72f;
            ((RectTransform)icon.transform).anchoredPosition = new Vector2(0f, icon == hud.b ? 33f : -33f);
        }

        Image back = Panel("Channel", root, Center, new Vector2(0f, 176f), new Vector2(360f, 64f));
        ChannelBar bar = back.gameObject.AddComponent<ChannelBar>();
        bar.fill = Bar("Progress", back.transform, new Vector2(0f, -14f), new Vector2(320f, 10f), new Color(0.55f, 0.7f, 1f));
        bar.words = Label("Words", back.transform, Center, new Vector2(0f, 9f), new Vector2(320f, 36f), 22, Color.white);
        bar.group = back.gameObject.AddComponent<CanvasGroup>();
        bar.group.alpha = 0f;

        Text keys = hud.transform.Find("Hints/Keys").GetComponent<Text>();
        if (!keys.text.Contains("回城")) keys.text = keys.text.Replace("技能", "技能\nB　回城　　D　传送");
        EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
    }

    static void BuffIcon(Transform parent, BuffKind kind, float x, string words, float up = 0f)
    {
        Image back = Panel(kind.ToString(), parent, Center, new Vector2(x + 12f, 104f + up), new Vector2(256f, 52f));
        Picture("Face", back.transform, Center, new Vector2(-100f, 0f), Vector2.one * 42f, kind == BuffKind.Shadow ? "ItemPotion" : "Golem" + kind);
        Color color = Color.Lerp(Hero.BuffColor(kind), Color.white, 0.35f);
        Label("Words", back.transform, Center, new Vector2(2f, 0f), new Vector2(160f, 40f), 19, color).text = words;

        BuffBadge badge = back.gameObject.AddComponent<BuffBadge>();
        badge.kind = kind;
        badge.seconds = Label("Seconds", back.transform, Center, new Vector2(102f, 0f), new Vector2(50f, 40f), 22, Color.white);
        badge.group = back.gameObject.AddComponent<CanvasGroup>();
        badge.group.alpha = 0f;
    }

    [MenuItem("界面/6 加播报")]
    public static void NewsPanel()
    {
        Transform root = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform old = root.Find("News");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Image back = Panel("News", root, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(760f, 56f));
        Announcer news = back.gameObject.AddComponent<Announcer>();
        news.words = Label("Words", back.transform, Center, Vector2.zero, new Vector2(730f, 44f), 26, Color.white);
        news.group = back.gameObject.AddComponent<CanvasGroup>();
        news.group.blocksRaycasts = false;
        news.group.alpha = 0f;
        // 菜单和选地图界面要盖在它上面
        back.transform.SetAsFirstSibling();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    [MenuItem("界面/7 加金币和商店")]
    public static void ShopUI()
    {
        Transform root = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform hero = root.Find("HeroPanel");
        foreach (Transform old in new[] { root.Find("Shop"), root.Find("BaseShop"), hero.Find("Gold") })
            if (old != null) Object.DestroyImmediate(old.gameObject);

        // 金币
        Image back = Panel("Gold", hero, Center, new Vector2(-512f, -48f), new Vector2(150f, 50f));
        Picture("Coin", back.transform, Center, new Vector2(-48f, 0f), Vector2.one * 34f, "ItemCoin");
        GoldBadge badge = back.gameObject.AddComponent<GoldBadge>();
        badge.amount = Label("Amount", back.transform, Center, new Vector2(18f, 0f), new Vector2(96f, 40f), 26, Gold);
        badge.gain = Label("Gain", back.transform, Center, new Vector2(10f, 34f), new Vector2(120f, 40f), 26, Color.clear);

        ShopCards(root, "BaseShop", "基地商店", false);
        ShopCards(root, "Shop", "神秘商店", true);

        Minimap map = Object.FindAnyObjectByType<Minimap>();
        map.shop = Sprite("ItemShop");
        EditorUtility.SetDirty(map);
        root.Find("Hints/Goal").GetComponent<Text>().text = "按顺序拆：防御塔、召唤水晶、基地\n补刀、击杀、打石灵赚金币\n基地买装备，神秘商店雇佣兵";
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    // 一块商店面板：标题下面一列卡片
    static void ShopCards(Transform root, string id, string title, bool mystery)
    {
        ShopItem[] items = Shop.ItemsOf(mystery);
        float height = 78f * items.Length + 74f;
        Image panel = Panel(id, root, new Vector2(0f, 0.5f), new Vector2(222f, items.Length > 6 ? -80f : -60f), new Vector2(404f, height));
        ShopPanel shop = panel.gameObject.AddComponent<ShopPanel>();
        shop.group = panel.gameObject.AddComponent<CanvasGroup>();
        shop.group.alpha = 0f;
        shop.group.interactable = shop.group.blocksRaycasts = false;
        Label("Title", panel.transform, Center, new Vector2(0f, height / 2f - 34f), new Vector2(380f, 44f), 28, Gold).text = title;

        shop.mystery = mystery;
        shop.cards = new ShopCard[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            Image face = Panel("Item" + i, panel.transform, Center, new Vector2(0f, height / 2f - 100f - 78f * i), new Vector2(376f, 74f));
            face.raycastTarget = true;
            Button button = face.gameObject.AddComponent<Button>();
            UnityEventTools.AddIntPersistentListener(button.onClick, shop.Buy, i);

            ShopCard card = shop.cards[i] = face.gameObject.AddComponent<ShopCard>();
            card.group = face.gameObject.AddComponent<CanvasGroup>();
            Color pale = new Color(0.8f, 0.84f, 0.9f);
            Label("Key", face.transform, Center, new Vector2(-169f, 0f), new Vector2(24f, 40f), 20, pale).text = (i + 1).ToString();
            Picture("Icon", face.transform, Center, new Vector2(-126f, 0f), Vector2.one * 54f, items[i].icon);
            Text name = Label("Name", face.transform, Center, new Vector2(4f, 15f), new Vector2(190f, 32f), 23, Color.white);
            Text words = Label("Words", face.transform, Center, new Vector2(9f, -15f), new Vector2(200f, 28f), 16, pale);
            name.alignment = words.alignment = TextAnchor.MiddleLeft;
            name.text = items[i].name;
            words.text = items[i].words;
            card.price = Label("Price", face.transform, Center, new Vector2(138f, 13f), new Vector2(90f, 32f), 23, Gold);
            card.owned = Label("Owned", face.transform, Center, new Vector2(138f, -15f), new Vector2(90f, 26f), 17, pale);
            card.flash = Picture("Flash", face.transform, Center, Vector2.zero, new Vector2(368f, 66f), null, Color.clear);
        }

        // 菜单和结算要盖在商店上面
        panel.transform.SetAsFirstSibling();
    }

    // 选地图界面：每张地图一张卡片。加新地图后再点一次就会多一张
    [MenuItem("界面/3 加选地图界面")]
    public static void MapPanel()
    {
        Transform root = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform old = root.Find("MapSelect");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        if (!root.TryGetComponent(out MapSelect select)) select = root.gameObject.AddComponent<MapSelect>();
        MapSetup.RefreshTitles();
        select.maps = GameObject.Find("Maps").GetComponentsInChildren<MapTheme>(true);
        select.minimapPicture = root.Find("Minimap/Map").GetComponent<Image>();

        // Esc 菜单和结算界面上各加一个“重选人物和地图”
        PausePanel();
        Transform again = root.Find("Result/Panel/Again");
        Transform change = root.Find("Result/Panel/ChangeMap");
        if (change != null) Object.DestroyImmediate(change.gameObject);
        TextButton("ChangeMap", again.parent, -118f, "重选人物和地图", select.ChangeMap);
        ((RectTransform)again).anchoredPosition = new Vector2(-165f, -118f);
        ((RectTransform)root.Find("Result/Panel/ChangeMap")).anchoredPosition = new Vector2(165f, -118f);

        Image back = Picture("MapSelect", root, Center, Vector2.zero, Vector2.zero, null, new Color(0.03f, 0.05f, 0.09f, 1f));
        back.rectTransform.anchorMin = Vector2.zero;
        back.rectTransform.anchorMax = Vector2.one;
        back.raycastTarget = true;
        select.panel = back.gameObject;

        Label("Title", back.transform, Center, new Vector2(0f, 370f), new Vector2(800f, 100f), 64, Gold).text = "选择地图";
        for (int i = 0; i < select.maps.Length; i++)
            MapCard(back.transform, select, i, (i - (select.maps.Length - 1) / 2f) * 500f);
        TextButton("Quit", back.transform, -400f, "退出游戏", root.GetComponent<PauseMenu>().Quit);
        if (root.TryGetComponent(out HeroSelect heroes))
        {
            TextButton("Back", back.transform, -400f, "上一步：选人物", heroes.Open);
            SideBySide(back.transform.Find("Quit"), back.transform.Find("Back"));
        }

        EditorUtility.SetDirty(select);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
    }

    static void MapCard(Transform parent, MapSelect select, int index, float x)
    {
        MapTheme theme = select.maps[index];
        Image card = Panel("Map" + index, parent, Center, new Vector2(x, 0f), new Vector2(460f, 520f));
        card.raycastTarget = true;
        Picture("Preview", card.transform, Center, new Vector2(0f, 78f), new Vector2(424f, 330f), null).sprite = theme.preview;
        Label("Name", card.transform, Center, new Vector2(0f, -132f), new Vector2(420f, 60f), 38, Gold).text = theme.title;
        Label("Description", card.transform, Center, new Vector2(0f, -196f), new Vector2(400f, 70f), 20, new Color(0.82f, 0.86f, 0.92f)).text = theme.description;

        Button button = card.gameObject.AddComponent<Button>();
        UnityEventTools.AddIntPersistentListener(button.onClick, select.Choose, index);

        // 平时稍暗，鼠标移上去变亮
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f);
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.targetGraphic = card.transform.Find("Preview").GetComponent<Image>();
    }

    // 两个按钮左右并排
    static void SideBySide(Transform left, Transform right)
    {
        ((RectTransform)left).anchoredPosition += Vector2.left * 165f;
        ((RectTransform)right).anchoredPosition += Vector2.right * 165f;
    }

    // 选人物界面：上面三张卡片，下面是选中那位的被动和四个技能
    [MenuItem("界面/8 加选人物界面")]
    public static void CharacterPanel()
    {
        Transform root = Object.FindAnyObjectByType<GameHUD>().transform;
        Transform old = root.Find("HeroSelect");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        if (!root.TryGetComponent(out HeroSelect select)) select = root.gameObject.AddComponent<HeroSelect>();

        // 选地图界面要多一个“上一步”，所以重做一遍
        MapPanel();

        select.kinds = HeroSetup.Kinds();
        select.hud = root.GetComponent<GameHUD>();
        select.minimap = root.GetComponentInChildren<Minimap>(true);
        select.portrait = root.Find("HeroPanel/Portrait").GetComponent<Image>();
        select.passive = root.Find("HeroPanel/Passive").GetComponent<Image>();
        select.allyFace = root.Find("ScorePanel/AllyFace").GetComponent<Image>();
        select.enemyFace = root.Find("ScorePanel/EnemyFace").GetComponent<Image>();

        Image back = Picture("HeroSelect", root, Center, Vector2.zero, Vector2.zero, null, new Color(0.03f, 0.05f, 0.09f, 1f));
        back.rectTransform.anchorMin = Vector2.zero;
        back.rectTransform.anchorMax = Vector2.one;
        back.raycastTarget = true;
        select.panel = back.gameObject;

        Color pale = new Color(0.82f, 0.86f, 0.92f);
        Label("Title", back.transform, Center, new Vector2(0f, 470f), new Vector2(800f, 90f), 58, Gold).text = "选择人物";
        Label("Foe", back.transform, Center, new Vector2(0f, 420f), new Vector2(800f, 40f), 20, pale).text = "对手从另外两类里随机";

        select.cards = new HeroCard[select.kinds.Length];
        for (int i = 0; i < select.kinds.Length; i++)
            select.cards[i] = CharacterCard(back.transform, select, i, (i - (select.kinds.Length - 1) / 2f) * 500f);

        Transform notes = Panel("Skills", back.transform, Center, new Vector2(0f, -248f), new Vector2(1460f, 230f)).transform;
        select.noteIcons = new Image[5];
        select.noteTitles = new Text[5];
        select.noteWords = new Text[5];
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 284f;
            select.noteIcons[i] = Picture("Icon" + i, notes, Center, new Vector2(x, 58f), Vector2.one * 78f, "SkillPassive");
            Frame(select.noteIcons[i].transform, 86f);
            select.noteTitles[i] = Label("Title" + i, notes, Center, new Vector2(x, -6f), new Vector2(270f, 36f), 24, Gold);
            select.noteWords[i] = Label("Words" + i, notes, Center, new Vector2(x, -58f), new Vector2(270f, 70f), 20, pale);
            select.noteWords[i].alignment = TextAnchor.UpperCenter;
        }

        TextButton("Quit", back.transform, -430f, "退出游戏", root.GetComponent<PauseMenu>().Quit);
        TextButton("Next", back.transform, -430f, "下一步：选地图", select.Next);
        SideBySide(back.transform.Find("Quit"), back.transform.Find("Next"));

        EditorUtility.SetDirty(select);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
    }

    static HeroCard CharacterCard(Transform parent, HeroSelect select, int index, float x)
    {
        SkillSet kind = select.kinds[index];
        Image card = Panel("Hero" + index, parent, Center, new Vector2(x, 138f), new Vector2(460f, 500f));
        card.raycastTarget = true;
        HeroCard made = card.gameObject.AddComponent<HeroCard>();
        made.border = card;
        made.picture = Picture("Picture", card.transform, Center, new Vector2(0f, 52f), new Vector2(424f, 360f), null);
        made.picture.sprite = kind.picture;
        Picture("Weapon", card.transform, Center, new Vector2(-160f, -92f), Vector2.one * 92f, null).sprite = kind.badge;
        Label("Name", card.transform, Center, new Vector2(0f, -164f), new Vector2(420f, 56f), 36, Gold).text = kind.title;
        Label("Words", card.transform, Center, new Vector2(0f, -212f), new Vector2(430f, 40f), 20, new Color(0.82f, 0.86f, 0.92f)).text = kind.words;

        Button button = card.gameObject.AddComponent<Button>();
        // 颜色由 HeroCard 管，按钮自己不变色
        button.transition = Selectable.Transition.None;
        UnityEventTools.AddIntPersistentListener(button.onClick, select.Pick, index);
        return made;
    }

    // ---------- 各个面板 ----------

    static void HeroPanel(Transform root, GameHUD hud)
    {
        Vector2 bottom = new Vector2(0.5f, 0f);
        Transform panel = Panel("HeroPanel", root, bottom, new Vector2(30f, 98f), new Vector2(700f, 148f)).transform;

        // 头像和等级
        Transform portrait = Picture("Portrait", panel, Center, new Vector2(-345f, 4f), Vector2.one * 156f, "FaceKnight").transform;
        Image shade = Picture("DeadShade", portrait, Center, Vector2.zero, Vector2.one * 150f, "Disc");
        shade.color = new Color(0f, 0f, 0f, 0.7f);
        hud.deadShade = shade.gameObject;
        hud.respawnSeconds = Label("Seconds", shade.transform, Center, Vector2.zero, new Vector2(150f, 90f), 64, Color.white);
        shade.gameObject.SetActive(false);
        Picture("Ring", portrait, Center, Vector2.zero, Vector2.one * 170f, "Ring");
        Transform badge = Picture("LevelBadge", portrait, Center, new Vector2(0f, -74f), Vector2.one * 46f, "Disc", new Color(0.06f, 0.09f, 0.15f)).transform;
        Picture("Ring", badge, Center, Vector2.zero, Vector2.one * 50f, "Ring");
        hud.level = Label("Level", badge, Center, Vector2.zero, Vector2.one * 50f, 24, Gold);

        // 被动和四个技能
        Transform passive = Picture("Passive", panel, Center, new Vector2(-222f, 30f), Vector2.one * 50f, "SkillPassive").transform;
        Frame(passive, 54f);
        hud.q = Skill("Q", panel, -138f);
        hud.w = Skill("W", panel, -48f);
        hud.e = Skill("E", panel, 42f);
        hud.r = Skill("R", panel, 132f);

        hud.stats = Label("Stats", panel, Center, new Vector2(262f, 28f), new Vector2(140f, 70f), 21, new Color(0.85f, 0.88f, 0.92f));

        // 血条和经验条
        hud.health = Bar("Health", panel, new Vector2(47f, -36f), new Vector2(580f, 28f), new Color(0.25f, 0.8f, 0.32f));
        hud.healthText = Label("Number", hud.health.transform.parent, Center, Vector2.zero, new Vector2(300f, 30f), 20, Color.white);
        hud.exp = Bar("Exp", panel, new Vector2(47f, -58f), new Vector2(580f, 8f), new Color(0.66f, 0.45f, 1f));
    }

    static SkillIcon Skill(string key, Transform panel, float x)
    {
        Image icon = Picture("Skill" + key, panel, Center, new Vector2(x, 28f), Vector2.one * 78f, "Skill" + key);
        SkillIcon skill = icon.gameObject.AddComponent<SkillIcon>();
        skill.icon = icon;

        // 冷却遮罩：图片类型选 Filled、Radial 360，就能像时钟一样转着消失
        skill.shade = Picture("Shade", icon.transform, Center, Vector2.zero, Vector2.one * 78f, "Bar", new Color(0f, 0f, 0f, 0.72f));
        skill.shade.type = Image.Type.Filled;
        skill.shade.fillMethod = Image.FillMethod.Radial360;
        skill.shade.fillOrigin = (int)Image.Origin360.Top;
        skill.shade.fillClockwise = false;
        skill.shade.fillAmount = 0f;

        skill.flash = Picture("Flash", icon.transform, Center, Vector2.zero, Vector2.one * 78f, null, Color.clear);
        Frame(icon.transform, 86f);
        skill.seconds = Label("Seconds", icon.transform, Center, Vector2.zero, Vector2.one * 78f, 34, Color.white);

        Transform tag = Picture("Key", icon.transform, Center, new Vector2(-29f, -31f), new Vector2(24f, 22f), null, new Color(0.05f, 0.08f, 0.13f, 0.95f)).transform;
        Label("Letter", tag, Center, Vector2.zero, new Vector2(30f, 26f), 17, Gold).text = key;
        return skill;
    }

    static void ScorePanel(Transform root, GameHUD hud)
    {
        Vector2 top = new Vector2(0.5f, 1f);
        Transform panel = Panel("ScorePanel", root, top, new Vector2(0f, -46f), new Vector2(420f, 84f)).transform;

        Picture("AllyFace", panel, Center, new Vector2(-172f, 0f), Vector2.one * 56f, "FaceKnight");
        Picture("EnemyFace", panel, Center, new Vector2(172f, 0f), Vector2.one * 56f, "FaceRogue");
        hud.allyKills = Label("AllyKills", panel, Center, new Vector2(-112f, 0f), new Vector2(60f, 60f), 42, new Color(0.45f, 0.75f, 1f));
        hud.enemyKills = Label("EnemyKills", panel, Center, new Vector2(112f, 0f), new Vector2(60f, 60f), 42, new Color(1f, 0.45f, 0.4f));
        hud.clock = Label("Clock", panel, Center, new Vector2(0f, 13f), new Vector2(150f, 40f), 28, Color.white);
        hud.progress = Label("Progress", panel, Center, new Vector2(0f, -17f), new Vector2(180f, 30f), 17, Gold);
    }

    static void MinimapPanel(Transform root)
    {
        Vector2 corner = new Vector2(1f, 0f);
        Image panel = Panel("Minimap", root, corner, new Vector2(-98f, 182f), new Vector2(176f, 344f));
        Image picture = Picture("Map", panel.transform, Center, Vector2.zero, new Vector2(150f, 326f), "Minimap");
        picture.color = new Color(0.85f, 0.85f, 0.85f);
        picture.gameObject.AddComponent<RectMask2D>();

        Image view = Picture("View", picture.transform, Vector2.zero, Vector2.zero, Vector2.one * 50f, "Outline");
        view.type = Image.Type.Sliced;
        view.rectTransform.pivot = Vector2.zero;

        Minimap minimap = panel.gameObject.AddComponent<Minimap>();
        minimap.map = picture.rectTransform;
        minimap.view = view.rectTransform;
        minimap.dot = Sprite("Disc");
        minimap.building = Sprite("Building");
        minimap.playerFace = Sprite("FaceKnight");
        minimap.enemyFace = Sprite("FaceRogue");
    }

    static void Hints(Transform root, GameHUD hud)
    {
        Vector2 left = new Vector2(0f, 1f);
        Image panel = Panel("Hints", root, left, new Vector2(196f, -150f), new Vector2(360f, 268f));
        hud.hints = panel.gameObject.AddComponent<CanvasGroup>();
        hud.hints.blocksRaycasts = false;

        Text title = Label("Goal", panel.transform, Center, new Vector2(0f, 84f), new Vector2(320f, 70f), 19, Gold);
        title.text = "推掉红方防御塔，再摧毁红方基地\n跟着小兵走，别单独进塔";
        Text keys = Label("Keys", panel.transform, Center, new Vector2(0f, -34f), new Vector2(310f, 170f), 18, new Color(0.88f, 0.9f, 0.94f));
        keys.alignment = TextAnchor.MiddleLeft;
        keys.lineSpacing = 1.2f;
        keys.text = "右键　移动或攻击\nQ W E R　技能\nA　走过去，路上遇敌就打\nS　停下\nY　锁定镜头　　空格　回到英雄";
    }

    static void Result(Transform root, GameHUD hud)
    {
        Image shade = Picture("Result", root, Center, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0.65f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        hud.result = shade.gameObject;

        Transform panel = Panel("Panel", shade.transform, Center, new Vector2(0f, 40f), new Vector2(760f, 420f)).transform;
        hud.resultTitle = Label("Title", panel, Center, new Vector2(0f, 96f), new Vector2(700f, 160f), 110, Gold);
        hud.resultStats = Label("Stats", panel, Center, new Vector2(0f, -16f), new Vector2(700f, 50f), 28, Color.white);

        TextButton("Again", panel, -118f, "再来一局 (R)", hud.Restart);
        shade.gameObject.SetActive(false);
    }

    // ---------- 小工具 ----------

    static void TextButton(string name, Transform parent, float y, string words, UnityEngine.Events.UnityAction action)
    {
        Image face = Panel(name, parent, Center, new Vector2(0f, y), new Vector2(300f, 76f));
        face.raycastTarget = true;
        Button button = face.gameObject.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        Label("Text", face.transform, Center, Vector2.zero, new Vector2(280f, 60f), 28, Gold).text = words;
    }

    // 读取图片，第一次用到时设成界面用的 Sprite。border 是四边不拉伸的宽度
    public static Sprite Sprite(string name, float border = 0f)
    {
        string path = Folder + name + ".png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * border;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string sprite, Color? color = null)
    {
        Image image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite == null ? null : Sprite(sprite, sprite == "Outline" ? 6f : 0f);
        image.color = color ?? Color.white;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = anchor;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    // 带金边的面板。Sliced 模式只拉伸中间，四个角不变形
    static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Sprite("Panel", 20f);
        Image panel = Picture(name, parent, anchor, position, size, "Panel");
        panel.type = Image.Type.Sliced;
        return panel;
    }

    static void Frame(Transform parent, float size)
    {
        Picture("Frame", parent, Center, Vector2.zero, Vector2.one * size, "Frame");
    }

    static Image Bar(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        Transform back = Picture(name, parent, Center, position, size + Vector2.one * 4f, null, new Color(0f, 0f, 0f, 0.85f)).transform;
        Image fill = Picture("Fill", back, Center, Vector2.zero, size, "Bar", color);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        return fill;
    }

    static Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        Text text = new GameObject(name, typeof(Text), typeof(Outline)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        text.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        return text;
    }
}
