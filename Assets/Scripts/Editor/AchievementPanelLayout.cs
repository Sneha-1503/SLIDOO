using System.Linq;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class AchievementPanelLayout
{
    const string Action = "Style Achievements";
    static readonly Color Ink = new Color32(75, 31, 10, 255);

    static Sprite Art(string path) => AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/" + path + ".png")
        .OfType<Sprite>().OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();

    static void Place(Transform item, float x, float y, float w, float h)
    {
        var r = (RectTransform)item;
        r.anchorMin = r.anchorMax = Vector2.up;
        r.pivot = Vector2.one * .5f;
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
        r.localScale = Vector3.one;
    }

    static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        Place(go.transform, x, y, w, h);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Undo.RegisterCreatedObjectUndo(go, Action);
        return image;
    }

    static void Label(TMP_Text text, TMP_FontAsset font, int size, float x, float y, float w, float h,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        Place(text.transform, x, y, w, h);
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontStyle = FontStyles.Bold;
        text.color = Ink;
        text.margin = Vector4.zero;
        text.alignment = alignment;
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = 22;
        text.enableAutoSizing = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    // Achievement indices match the saved PlayGamesConfig order, independent of translated titles.
    static readonly string[] BadgeNames = {
        "Puzzle", "Map", "Trophy", "Crown", "Stars", "StarChest", "Palette", "Collection",
        "Week", "Month", "Stopwatch", "Move", "Memory", "Finish"
    };

    static Sprite[] LoadBadges()
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/UI/Sprites/Common/AchievementBadges.png")
            .OfType<Sprite>().ToDictionary(sprite => sprite.name);
        return BadgeNames.Select(name => sprites.TryGetValue(name, out var sprite) ? sprite : null).ToArray();
    }

    static void UpgradeBadges(PlayerProfileUI ui)
    {
        if (ui.woodenBadgesInstalled || ui.achievementCards.Length < BadgeNames.Length) return;
        var sprites = LoadBadges();
        if (sprites.Any(sprite => !sprite)) return;
        const string action = "Apply wooden achievement badges";
        Undo.RecordObject(ui, action);
        for (int i = 0; i < sprites.Length; i++)
        {
            var card = ui.achievementCards[i];
            if (!card) continue;
            var child = card.transform.Find("Badge");
            if (!child)
            {
                Picture(card.transform, "Badge", sprites[i], 20, 29, 138, 138);
                continue;
            }
            if (!child.TryGetComponent<Image>(out var badge)) continue;
            Undo.RecordObject(badge, action);
            badge.sprite = sprites[i];
            badge.preserveAspect = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(badge);
            // The old champion medal had a separate star baked into the layout.
            if (i == 2 && child.Find("Star") is Transform star)
            {
                Undo.RecordObject(star.gameObject, action);
                star.gameObject.SetActive(false);
            }
        }
        ui.woodenBadgesInstalled = true;
        EditorUtility.SetDirty(ui);
    }

    static void AddRewardLabels(PlayerProfileUI ui)
    {
        var config = Resources.Load<PlayGamesConfig>("PlayGamesConfig");
        if (!config || config.achievements == null) return;
        var coin = Art("Glossy Golden Star Coin");
        if (!coin) return;
        for (int i = 0; i < Mathf.Min(ui.achievementCards.Length, config.achievements.Length); i++)
        {
            var card = ui.achievementCards[i];
            if (!card || card.transform.Find("RewardCoins") || config.achievements[i] == null) continue;
            var row = card.transform;
            var title = row.Find("Name")?.GetComponent<TMP_Text>();
            if (!title || !title.font) continue;
            Undo.RecordObject(title.rectTransform, Action);
            title.rectTransform.offsetMax -= new Vector2(155, 0);
            Picture(row, "RewardIcon", coin, 639, 18, 48, 48);
            var go = new GameObject("RewardCoins", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = row.gameObject.layer;
            go.transform.SetParent(row, false);
            var label = go.GetComponent<TMP_Text>();
            Label(label, title.font, 35, 689, 13, 99, 58, TextAlignmentOptions.Center);
            label.text = "+" + config.achievements[i].RewardCoins;
            Undo.RegisterCreatedObjectUndo(go, Action);
        }
    }

    // Only migrate the old scene once. Keep every subsequent Inspector edit.
    public static void Apply(PlayerProfileUI ui)
    {
        var panel = ui.achievementsPopup.transform.Find("Panel") as RectTransform;
        if (!panel || !ui.achievementsScroll || !ui.achievementsCloseButton) return;
        if (panel.GetComponent<SocialPanelFit>())
        {
            UpgradeBadges(ui);
            AddRewardLabels(ui);
            return;
        }
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
        var back = Art("Common/ChatGPT Image Dec 10, 2026, 09_02_06 PM-1");
        var cream = Art("Leaderboard/Cream");
        var gold = Art("Leaderboard/Gold");
        var scroll = ui.achievementsScroll;
        var layout = scroll.content.GetComponent<VerticalLayoutGroup>();
        if (!font || !back || !cream || !gold || !layout || !ui.achievementsSummary ||
            ui.achievementCards.Any(c => !c || !c.transform.Find("Name") || !c.transform.Find("Requirement"))) return;

        Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, Action);
        Undo.RecordObject(ui, Action);
        if (panel.TryGetComponent<ProfilePanelFit>(out var old)) Undo.DestroyObjectImmediate(old);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
        panel.sizeDelta = new Vector2(980, 1550);
        panel.anchoredPosition = Vector2.zero;
        panel.localScale = Vector3.one;
        var frame = panel.GetComponent<Image>();
        if (!frame.sprite) frame.sprite = Art("Common/Glossy Floral Wooden Game Panel");
        frame.color = Color.white;
        var header = panel.Find("header");
        if (!header) header = Picture(panel, "header", Art("Common/ChatGPT Image Dec 23, 2026, 08_56_38 PM-1"), 68, 0, 844, 212).transform;
        Place(header, 68, 0, 844, 212);
        header.GetComponent<Image>().preserveAspect = true;
        if (panel.Find("Title") is Transform title) title.gameObject.SetActive(false);
        var button = ui.achievementsCloseButton;
        button.name = "Back";
        Place(button.transform, 10, 10, 108, 108);
        button.transform.SetAsLastSibling();
        button.image.sprite = back;
        button.image.type = Image.Type.Simple;
        button.image.color = Color.white;
        button.image.preserveAspect = true;
        if (button.transform.Find("Label") is Transform label) label.gameObject.SetActive(false);

        var ribbon = Picture(panel, "Unlocked plate", gold, 236, 231, 508, 90);
        ribbon.preserveAspect = false;
        ribbon.transform.SetSiblingIndex(ui.achievementsSummary.transform.GetSiblingIndex());
        Picture(ribbon.transform, "Crown", Art("streak/Slidoo legend crown badge-5"), 24, 4, 78, 78);
        Label(ui.achievementsSummary, font, 40, 335, 230, 375, 84, TextAlignmentOptions.Center);
        Place(scroll.transform, 84, 343, 812, 1050);
        scroll.GetComponent<Image>().color = Color.clear;
        scroll.scrollSensitivity = 75;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 10;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        scroll.content.anchoredPosition = Vector2.zero;

        var badges = LoadBadges();
        if (badges.Any(sprite => !sprite)) return;
        ui.achievementEarnedColor = new Color32(202, 255, 160, 255);
        ui.achievementLockedColor = Color.white;
        for (int i = 0; i < ui.achievementCards.Length; ++i)
        {
            var card = ui.achievementCards[i];
            var row = card.transform;
            card.sprite = cream;
            card.color = Color.white;
            card.type = Image.Type.Simple;
            card.preserveAspect = false;
            row.GetComponent<LayoutElement>().preferredHeight = 202;
            Picture(row, "Badge", i < badges.Length ? badges[i] : badges[0], 20, 29, 138, 138);
            var name = row.Find("Name").GetComponent<TMP_Text>();
            var goal = row.Find("Requirement").GetComponent<TMP_Text>();
            if (goal.text == "Complete 1 distinct levels") goal.text = "Complete your first level";
            if (goal.text == "Fully color 1 images across all four modes") goal.text = "Color one image in all four modes";
            Label(name, font, 42, 176, 13, 610, 58);
            Label(goal, font, 31, 176, 68, 610, 49);
            goal.fontStyle = FontStyles.Normal;
            goal.color = new Color32(118, 61, 26, 255);
            Label(ui.achievementProgressLabels[i], font, 32, 597, 119, 191, 52, TextAlignmentOptions.Center);
            var fill = ui.achievementFills[i];
            Place(fill.transform.parent, 178, 136, 412, 22);
            fill.transform.parent.GetComponent<Image>().color = new Color32(207, 151, 89, 255);
            fill.color = new Color32(97, 175, 33, 255);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }
        ui.woodenBadgesInstalled = true;
        AddRewardLabels(ui);
        Undo.AddComponent<SocialPanelFit>(panel.gameObject);
        EditorUtility.SetDirty(ui);
    }
}

