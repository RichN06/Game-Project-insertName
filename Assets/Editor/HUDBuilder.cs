using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

//HUDBuilder.cs
//Tools > Harmonic Edge > Build HUD
//builds the WHOLE HUD (party, HP, stamina, E/Q, boss bar, waves, damage popups, Foresight tint,
//pause menu, game over screen) with every script already wired, skinned with the GUI_Parts kit,
//and saves it as Assets/_Project/_Prefabs/UI/HUD.prefab. also adds an EventSystem so buttons work
//
//safe to run again: it rebuilds the prefab (any hand edits to HUD.prefab get replaced)
//if a kit sprite can't be found it falls back to Unity's plain white UI sprite, so it always builds
public static class HUDBuilder
{
    private const string PrefabFolder = "Assets/_Project/_Prefabs/UI";
    private const string HudPath = PrefabFolder + "/HUD.prefab";
    private const string PopupPath = PrefabFolder + "/DamagePopupText.prefab";

    private static readonly Color DimBlack = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color Gold = new Color(0.95f, 0.82f, 0.55f);

    private static Dictionary<string, Sprite> kit;
    private static Sprite white;
    private static Sprite circle;
    private static ElementVisuals visuals;

    [MenuItem("Tools/Harmonic Edge/Build HUD")]
    public static void Build()
    {
        LoadSprites();
        visuals = FindAsset<ElementVisuals>("t:ElementVisuals");
        EnsureFolder(PrefabFolder);

        TMP_Text popupPrefab = BuildPopupPrefab();

        //---------- canvas ----------
        GameObject root = new GameObject("HUD", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        Transform r = root.transform;

        //order matters: later children draw on top
        BuildForesight(r);
        BuildPopups(r, popupPrefab);
        BuildPlayerStatus(r);
        BuildAbilities(r);
        BuildParty(r);
        BuildWaveTracker(r);
        BuildBossBar(r);
        BuildPauseMenu(r);
        BuildGameOver(r);

        //---------- save ----------
        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root, HudPath, InteractionMode.UserAction);
        Undo.RegisterCreatedObjectUndo(root, "Build HUD");
        EnsureEventSystem();

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log($"[HUDBuilder] Built {HudPath} and placed it in the open scene." +
                  (visuals == null ? " No ElementVisuals asset found: assign it on PartyHUD, PlayerStatusHUD, AbilityHUD and DamagePopups." : ""));
    }

    //================ sections ================

    private static void BuildForesight(Transform parent)
    {
        RectTransform rt = Stretch(parent, "ForesightOverlay", 0f);
        Image overlay = Img(rt, white, new Color(0.25f, 0.6f, 1f, 0f));

        RectTransform labelRt = MakeRect(rt, "Label", new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 80));
        CanvasGroup label = labelRt.gameObject.AddComponent<CanvasGroup>();
        label.alpha = 0f;
        MakeText(labelRt, "FORESIGHT", 54, TextAlignmentOptions.Center, new Color(0.7f, 0.9f, 1f), true);

        ForesightOverlayUI ui = rt.gameObject.AddComponent<ForesightOverlayUI>();
        Wire(ui, ("overlay", overlay), ("label", label));
    }

    private static void BuildPopups(Transform parent, TMP_Text popupPrefab)
    {
        RectTransform rt = Stretch(parent, "DamagePopups", 0f);
        DamagePopupUI ui = rt.gameObject.AddComponent<DamagePopupUI>();
        Wire(ui, ("elementVisuals", visuals), ("popupPrefab", popupPrefab));
    }

    private static void BuildPlayerStatus(Transform parent)
    {
        //bottom center
        RectTransform rt = MakeRect(parent, "PlayerStatus", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(620, 120));

        TMP_Text name = MakeText(MakeRect(rt, "Name", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 84), new Vector2(400, 36)),
                             "Ember", 28, TextAlignmentOptions.Center, Color.white, true);
        Image elementIcon = Img(MakeRect(rt, "ElementIcon", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150, 84), new Vector2(28, 28)), circle, Color.white);

        //stamina: thin bar above HP, fades when full
        RectTransform stam = MakeRect(rt, "Stamina", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 62), new Vector2(320, 10));
        CanvasGroup stamGroup = stam.gameObject.AddComponent<CanvasGroup>();
        UIBar stamina = Bar(stam, Kit("name_bar3"), white, new Color(0.65f, 0.95f, 0.45f), false, true);

        RectTransform hp = MakeRect(rt, "Health", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(580, 34));
        UIBar health = Bar(hp, Kit("name_bar3"), Kit("name_bar"), Color.white, true, false);
        Img(Stretch(hp, "Frame", -4f), Kit("Hp_frame"), Color.white);
        TMP_Text hpText = MakeText(Stretch(hp, "HPText", 0f), "", 20, TextAlignmentOptions.Center, Color.white, true);

        PlayerStatusHUD ui = rt.gameObject.AddComponent<PlayerStatusHUD>();
        Wire(ui, ("elementVisuals", visuals), ("nameText", name), ("elementIcon", elementIcon), ("healthBar", health),
                 ("healthText", hpText), ("staminaBar", stamina), ("staminaGroup", stamGroup));
    }

    private static void BuildAbilities(Transform parent)
    {
        //bottom right: small E, big Q
        RectTransform rt = MakeRect(parent, "Abilities", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40, 40), new Vector2(260, 140));
        AbilitySlotUI skill = AbilitySlot(rt, "Skill_E", new Vector2(-150, 0), 100f, "E", false);
        AbilitySlotUI ult = AbilitySlot(rt, "Ultimate_Q", new Vector2(0, 0), 130f, "Q", true);

        AbilityHUD ui = rt.gameObject.AddComponent<AbilityHUD>();
        Wire(ui, ("elementVisuals", visuals), ("skillSlot", skill), ("ultimateSlot", ult));
    }

    private static AbilitySlotUI AbilitySlot(RectTransform parent, string name, Vector2 pos, float size, string key, bool isUltimate)
    {
        RectTransform rt = MakeRect(parent, name, new Vector2(1f, 0f), new Vector2(1f, 0f), pos, new Vector2(size, size));

        Img(Stretch(rt, "Background", 0f), Kit("lil_roundbackground"), Color.white, true);
        Image icon = Img(Stretch(rt, "Icon", size * 0.16f), null, Color.white, true);

        Image energyRing = null;
        if (isUltimate)
        {
            energyRing = Img(Stretch(rt, "EnergyRing", -6f), circle, Color.white, true);
            Radial(energyRing);
            energyRing.transform.SetSiblingIndex(0);   //ring sits behind the button
        }

        Image cooldown = Img(Stretch(rt, "Cooldown", size * 0.08f), circle, DimBlack, true);
        Radial(cooldown);
        cooldown.fillAmount = 0f;

        Image border = Img(Stretch(rt, "Frame", 0f), Kit("lil_roundframe"), Color.white, true);

        GameObject glow = null;
        if (isUltimate)
        {
            glow = Img(Stretch(rt, "ReadyGlow", -10f), Kit("lil_roundframe_ready"), Gold, true).gameObject;
            glow.SetActive(false);
        }

        TMP_Text cdText = MakeText(Stretch(rt, "CooldownText", 0f), "", size * 0.32f, TextAlignmentOptions.Center, Color.white, true);
        TMP_Text keyText = MakeText(MakeRect(rt, "Key", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(40, 30)),
                                key, 22, TextAlignmentOptions.Center, Gold, true);
        TMP_Text charges = MakeText(MakeRect(rt, "Charges", new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10, -10), new Vector2(30, 30)),
                                "", 20, TextAlignmentOptions.Center, Color.white, true);

        AbilitySlotUI ui = rt.gameObject.AddComponent<AbilitySlotUI>();
        Wire(ui, ("icon", icon), ("border", border), ("cooldownOverlay", cooldown), ("cooldownText", cdText),
                 ("keyText", keyText), ("chargesText", charges), ("energyRing", energyRing), ("readyGlow", glow));
        return ui;
    }

    private static void BuildParty(Transform parent)
    {
        //right side, 4 cards stacked
        RectTransform rt = MakeRect(parent, "Party", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 40), new Vector2(330, 380));
        PartySlotUI[] slots = new PartySlotUI[4];
        for (int i = 0; i < 4; i++)
        {
            slots[i] = PartySlot(rt, i, new Vector2(0, 142 - i * 95));
        }

        PartyHUD ui = rt.gameObject.AddComponent<PartyHUD>();
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("elementVisuals").objectReferenceValue = visuals;
        SerializedProperty arr = so.FindProperty("slots");
        arr.arraySize = 4;
        for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static PartySlotUI PartySlot(RectTransform parent, int index, Vector2 pos)
    {
        RectTransform rt = MakeRect(parent, $"Slot{index + 1}", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), pos, new Vector2(320, 86));
        CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();

        Img(Stretch(rt, "Backing", 0f), Kit("mid_background"), new Color(1f, 1f, 1f, 0.85f));

        //portrait circle on the right edge
        RectTransform portrait = MakeRect(rt, "Portrait", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6, 0), new Vector2(76, 76));
        GameObject glow = Img(Stretch(portrait, "UltReadyGlow", -8f), Kit("lil_roundframe_ready"), Gold, true).gameObject;
        glow.SetActive(false);
        Img(Stretch(portrait, "Background", 2f), Kit("big_background"), Color.white, true);
        Image icon = Img(Stretch(portrait, "Icon", 10f), Kit("warrior_silhouette"), Color.white, true);
        Image swap = Img(Stretch(portrait, "SwapCooldown", 6f), circle, DimBlack, true);
        Radial(swap);
        swap.fillAmount = 0f;
        Image frame = Img(Stretch(portrait, "Frame", 0f), Kit("big_roundframe"), Color.white, true);
        TMP_Text key = MakeText(MakeRect(portrait, "Key", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(6, 8), new Vector2(26, 26)),
                            (index + 1).ToString(), 20, TextAlignmentOptions.Center, Gold, true);

        //name + bars on the left
        Image elementIcon = Img(MakeRect(rt, "ElementIcon", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12, -12), new Vector2(22, 22)), circle, Color.white);
        TMP_Text name = MakeText(MakeRect(rt, "Name", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, -8), new Vector2(180, 30)),
                             $"Member {index + 1}", 22, TextAlignmentOptions.Left, Color.white, true);

        RectTransform hp = MakeRect(rt, "Health", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14, 28), new Vector2(210, 14));
        UIBar health = Bar(hp, Kit("name_bar3"), Kit("name_bar"), Color.white, true, false);

        RectTransform en = MakeRect(rt, "Energy", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14, 14), new Vector2(210, 8));
        UIBar energy = Bar(en, Kit("name_bar3"), white, Color.white, false, true);

        PartySlotUI ui = rt.gameObject.AddComponent<PartySlotUI>();
        Wire(ui, ("icon", icon), ("frame", frame), ("elementIcon", elementIcon), ("nameText", name), ("keyText", key),
                 ("healthBar", health), ("energyBar", energy), ("ultReadyGlow", glow), ("swapCooldownOverlay", swap), ("group", group));
        return ui;
    }

    private static void BuildWaveTracker(Transform parent)
    {
        RectTransform rt = MakeRect(parent, "WaveTracker", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, -40), new Vector2(340, 96));
        Img(Stretch(rt, "Backing", 0f), Kit("mid_background"), new Color(1f, 1f, 1f, 0.85f));
        TMP_Text wave = MakeText(MakeRect(rt, "WaveText", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20, -10), new Vector2(300, 40)),
                             "", 30, TextAlignmentOptions.Left, Gold, true);
        TMP_Text remaining = MakeText(MakeRect(rt, "RemainingText", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20, -52), new Vector2(300, 32)),
                                  "", 22, TextAlignmentOptions.Left, Color.white, false);

        //big center banner ("WAVE 2", "BOSS INCOMING")
        RectTransform bannerRt = MakeRect(parent, "Banner", new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 130));
        CanvasGroup banner = bannerRt.gameObject.AddComponent<CanvasGroup>();
        banner.alpha = 0f;
        Img(Stretch(bannerRt, "Backing", 0f), Kit("mid_background"), new Color(1f, 1f, 1f, 0.9f));
        TMP_Text bannerText = MakeText(Stretch(bannerRt, "Text", 0f), "WAVE 1", 64, TextAlignmentOptions.Center, Gold, true);

        WaveTrackerUI ui = rt.gameObject.AddComponent<WaveTrackerUI>();
        Wire(ui, ("waveText", wave), ("remainingText", remaining), ("banner", banner), ("bannerText", bannerText));
    }

    private static void BuildBossBar(Transform parent)
    {
        RectTransform rt = MakeRect(parent, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(860, 96));
        CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        Image tell = Img(Stretch(rt, "TellFlash", -8f), white, Color.clear);
        TMP_Text name = MakeText(MakeRect(rt, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(600, 36)),
                             "Boss", 30, TextAlignmentOptions.Center, Gold, true);

        RectTransform hp = MakeRect(rt, "Health", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(820, 28));
        UIBar health = Bar(hp, Kit("name_bar3"), Kit("name_bar"), Color.white, true, false);
        Img(Stretch(hp, "Frame", -4f), Kit("Hp_frame"), Color.white);

        RectTransform st = MakeRect(rt, "Stun", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -74), new Vector2(820, 10));
        UIBar stun = Bar(st, Kit("name_bar3"), white, new Color(1f, 0.85f, 0.3f), false, true);
        GameObject stunned = MakeText(MakeRect(rt, "StunnedLabel", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(300, 30)),
                                  "STUNNED", 22, TextAlignmentOptions.Center, new Color(1f, 0.6f, 0.15f), true).gameObject;
        stunned.SetActive(false);

        BossBarUI ui = rt.gameObject.AddComponent<BossBarUI>();
        Wire(ui, ("group", group), ("nameText", name), ("healthBar", health), ("stunBar", stun), ("stunnedLabel", stunned), ("tellFlash", tell));
    }

    private static void BuildPauseMenu(Transform parent)
    {
        RectTransform rt = Stretch(parent, "PauseMenu", 0f);
        Img(rt, white, DimBlack).raycastTarget = true;     //blocks clicks to the game behind it
        CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;      //hidden in the editor too, so it doesn't cover the Scene view

        RectTransform panel = MakeRect(rt, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 600));
        Img(panel, Kit("Frame_big"), Color.white);
        MakeText(MakeRect(panel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(400, 70)),
             "PAUSED", 56, TextAlignmentOptions.Center, Gold, true);

        PauseMenu menu = rt.gameObject.AddComponent<PauseMenu>();
        AddListener(MakeButton(panel, "Resume", new Vector2(0, 110)), menu.Resume);
        AddListener(MakeButton(panel, "Restart", new Vector2(0, 20)), menu.Restart);
        AddListener(MakeButton(panel, "Main Menu", new Vector2(0, -70)), menu.QuitToMenu);
        AddListener(MakeButton(panel, "Quit Game", new Vector2(0, -160)), menu.QuitGame);
    }

    private static void BuildGameOver(Transform parent)
    {
        RectTransform rt = Stretch(parent, "GameOverScreen", 0f);
        Img(rt, white, new Color(0f, 0f, 0f, 0.7f)).raycastTarget = true;
        CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        RectTransform panel = MakeRect(rt, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 560));
        Img(panel, Kit("Frame_big"), Color.white);
        TMP_Text title = MakeText(MakeRect(panel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(640, 90)),
                              "ARENA CLEARED", 64, TextAlignmentOptions.Center, Gold, true);
        TMP_Text subtitle = MakeText(MakeRect(panel, "Subtitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(640, 44)),
                                 "", 28, TextAlignmentOptions.Center, Color.white, false);
        TMP_Text time = MakeText(MakeRect(panel, "Time", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(640, 40)),
                             "", 26, TextAlignmentOptions.Center, new Color(0.85f, 0.85f, 0.85f), false);

        RectTransform rewards = MakeRect(panel, "Rewards", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(560, 70));
        Img(rewards, Kit("Mini_background"), Color.white);
        MakeText(Stretch(rewards, "Text", 0f), "Rewards: Trinkets & Charms", 26, TextAlignmentOptions.Center, Gold, true);

        GameOverScreen screen = rt.gameObject.AddComponent<GameOverScreen>();
        Wire(screen, ("titleText", title), ("subtitleText", subtitle), ("timeText", time), ("rewardsPanel", rewards.gameObject));
        AddListener(MakeButton(panel, "Retry", new Vector2(-150, -190)), screen.Retry);
        AddListener(MakeButton(panel, "Main Menu", new Vector2(150, -190)), screen.ToMainMenu);
    }

    //================ prefabs + scene ================

    private static TMP_Text BuildPopupPrefab()
    {
        GameObject go = new GameObject("DamagePopupText", typeof(RectTransform));
        ((RectTransform)go.transform).sizeDelta = new Vector2(400, 80);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = "1,234";
        t.fontSize = 32;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, PopupPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<TMP_Text>();
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();   //the project uses the new Input System only
        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
    }

    //================ building blocks ================

    private static void LoadSprites()
    {
        kit = new Dictionary<string, Sprite>();
        white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        //find the kit folder from one known file, then load every sprite in it
        string[] marker = AssetDatabase.FindAssets("Hp_line t:Sprite");
        if (marker.Length == 0)
        {
            Debug.LogWarning("[HUDBuilder] GUI_Parts kit not found, using plain sprites.");
            return;
        }
        string folder = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(marker[0])).Replace('\\', '/');
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) kit[Key(Path.GetFileNameWithoutExtension(path))] = s;
        }
    }

    //"lil" and "lll" look the same in some fonts, so compare names loosely
    private static string Key(string name) => name.ToLowerInvariant().Replace('i', 'l');

    private static Sprite Kit(string name)
    {
        return kit != null && kit.TryGetValue(Key(name), out Sprite s) ? s : white;
    }

    private static RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    //fills the parent; negative inset grows past its edges
    private static RectTransform Stretch(Transform parent, string name, float inset)
    {
        RectTransform rt = MakeRect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    private static Image Img(RectTransform rt, Sprite sprite, Color color, bool preserveAspect = false)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.preserveAspect = preserveAspect;
        //frames with 9-slice borders stretch cleanly; everything else just scales
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    private static void Radial(Image img)
    {
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillOrigin = (int)Image.Origin360.Top;
        img.fillClockwise = false;
        img.fillAmount = 1f;
    }

    private static void Horizontal(Image img)
    {
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.fillAmount = 1f;
    }

    //background + (ghost) + fill, with a UIBar on the parent
    private static UIBar Bar(RectTransform rt, Sprite background, Sprite fillSprite, Color fillColor, bool ghost, bool smooth)
    {
        Img(Stretch(rt, "Background", 0f), background, Color.white);

        Image ghostImg = null;
        if (ghost)
        {
            ghostImg = Img(Stretch(rt, "Ghost", 2f), white, new Color(1f, 1f, 1f, 0.75f));
            Horizontal(ghostImg);
        }

        Image fill = Img(Stretch(rt, "Fill", 2f), fillSprite, fillColor);
        Horizontal(fill);

        UIBar bar = rt.gameObject.AddComponent<UIBar>();
        Wire(bar, ("fill", fill), ("ghostFill", ghostImg));
        SerializedObject so = new SerializedObject(bar);
        so.FindProperty("smoothFront").boolValue = smooth;
        so.ApplyModifiedPropertiesWithoutUndo();
        return bar;
    }

    private static TMP_Text MakeText(RectTransform rt, string text, float size, TextAlignmentOptions align, Color color, bool bold)
    {
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    private static Button MakeButton(RectTransform parent, string label, Vector2 pos)
    {
        RectTransform rt = MakeRect(parent, label.Replace(" ", "") + "Button", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(280, 70));
        Image img = Img(rt, Kit("button"), Color.white);
        img.raycastTarget = true;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        MakeText(Stretch(rt, "Label", 0f), label, 28, TextAlignmentOptions.Center, Color.white, true);
        return b;
    }

    private static void AddListener(Button button, UnityAction action)
    {
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    //fills [SerializeField] private fields by name
    private static void Wire(Object target, params (string field, Object value)[] pairs)
    {
        SerializedObject so = new SerializedObject(target);
        foreach ((string field, Object value) pair in pairs)
        {
            SerializedProperty p = so.FindProperty(pair.field);
            if (p == null)
            {
                Debug.LogWarning($"[HUDBuilder] {target.GetType().Name} has no field '{pair.field}'");
                continue;
            }
            p.objectReferenceValue = pair.value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T FindAsset<T>(string filter) where T : Object
    {
        string[] guids = AssetDatabase.FindAssets(filter);
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parentPath = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parentPath);
        AssetDatabase.CreateFolder(parentPath, Path.GetFileName(path));
    }
}
