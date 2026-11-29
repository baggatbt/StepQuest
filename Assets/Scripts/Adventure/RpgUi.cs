using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public enum RpgButtonKind { Primary, Secondary, Navigation }

    // Shared component factory: every adventure screen uses the same palette,
    // sliced windows, type scale, slots, information rows, and button states.
    public sealed class RpgUi : IDisposable
    {
        public readonly RpgUiTheme Theme;
        public readonly TMP_FontAsset Font, BodyFont;
        public readonly Sprite Window, Inset, Surface, Parchment, EquipmentWell, PictureRim, GildedPanel;
        public readonly Sprite ManorWood, ManorStone, ManorParchment, ManorRim;
        public readonly Sprite RareWell, MeterFrame, HealthFill, EnemyHealthFill, ExperienceFill, EnergyFill;
        public readonly Sprite Steps, Check;
        readonly List<Sprite> sprites = new List<Sprite>();
        readonly List<Texture2D> textures = new List<Texture2D>();
        readonly Sprite primary, secondary, navigation, pressed, disabled, primaryDisabled, highlight, secondaryPressed, secondaryHighlight, sign;
        readonly bool ownsTheme;
        Sprite attackGlyph, defenseGlyph, speedGlyph, villageRibbon, villagePin, manorCrest, backArrow, bagGlyph;
        public float Scale { get; set; }
        public Sprite AttackGlyph => attackGlyph ??= PixelIcon("Attack", Theme.light,
            ".....##", "....###", "...###.", "#.###..", ".###...", ".##....", "#.#....");
        public Sprite DefenseGlyph => defenseGlyph ??= PixelIcon("Defense", Theme.light,
            ".#####.", "##...##", "#.....#", "#.....#", ".#...#.", "..#.#..", "...#...");
        public Sprite SpeedGlyph => speedGlyph ??= PixelIcon("Speed", Theme.light,
            "#..#...", ".#..#..", "..#..#.", "...#..#", "..#..#.", ".#..#..", "#..#...");
        public Sprite VillageRibbon => villageRibbon ??= BuildVillageRibbon();
        public Sprite VillagePin => villagePin ??= PixelIcon("Village pin", Theme.gold,
            "#######", ".#####.", "..###..", "..###..", "...#...");
        public Sprite ManorCrest => manorCrest ??= PixelIcon("Keep", Theme.gold,
            ".....##.....", ".....##.....", ".#.#.##.#.#.", ".###.##.###.", ".###.##.###.",
            ".##########.", ".##########.", ".##.#..#.##.", ".##.#..#.##.", ".####..####.");
        public Sprite BackArrow => backArrow ??= PixelIcon("Back arrow", Theme.light,
            "...##....", "..##.....", ".##......", "#########", ".##......", "..##.....", "...##....");
        public Sprite BagGlyph => bagGlyph ??= PixelIcon("Pack", Theme.light,
            "..#####..", "...###...", "..#####..", ".#######.", "#########", "###...###", "#########", ".#######.");

        public RpgUi(float scale)
        {
            Scale = scale;
            Theme = Resources.Load<RpgUiTheme>("Adventure/RpgUiTheme");
            if (Theme == null) { Theme = ScriptableObject.CreateInstance<RpgUiTheme>(); ownsTheme = true; }
            Font = PixelFont(Resources.Load<Font>("PixelUi/Righteous"), 32, .43f)
                ?? PixelFont(Theme.pixelFont, 32, 1);
            BodyFont = PixelFont(Resources.Load<Font>("PixelUi/m5x7"), 16, 1.35f);
            if (BodyFont != null && Font != null) BodyFont.fallbackFontAssetTable = new List<TMP_FontAsset> { Font };
            Window = PackSprite("panel_wood_dark") ?? Frame("RPG window", Theme.window, Theme.edge, false);
            Inset = PackSprite("panel_tooltip_dark") ?? Frame("RPG inset", Theme.inset, Theme.edge, false);
            Surface = Window;
            var brass = Color.Lerp(Theme.edge, Theme.accent, .54f);
            GildedPanel = Frame("Gilded walnut panel", Theme.inset, brass, true, clipped: true, layered: true);
            ManorWood = Window;
            ManorStone = PackSprite("panel_iron_dark") ?? Inset;
            Parchment = PackSprite("dark_ages") ?? Frame("RPG parchment", Theme.parchment, Theme.edge, true, clipped: true);
            ManorParchment = Parchment;
            ManorRim = Frame("Manor scenery rim", Color.clear, brass, true, clipped: true, layered: true);
            PictureRim = ManorRim;
            EquipmentWell = PackSprite("slot_common_normal") ?? Inset;
            RareWell = PackSprite("slot_rare_normal") ?? EquipmentWell;
            MeterFrame = PackSprite("bar_frame") ?? Inset;
            HealthFill = PackSprite("fill_stamina");
            EnemyHealthFill = PackSprite("fill_health");
            ExperienceFill = PackSprite("fill_xp");
            EnergyFill = PackSprite("fill_mana");
            primary = PackSprite("btn_wood_normal") ?? GildedPanel;
            secondary = PackSprite("btn_iron_normal") ?? Inset;
            navigation = secondary;
            highlight = PackSprite("btn_wood_hover") ?? primary;
            pressed = PackSprite("btn_wood_pressed") ?? primary;
            secondaryHighlight = PackSprite("btn_iron_hover") ?? secondary;
            secondaryPressed = PackSprite("btn_iron_pressed") ?? secondary;
            disabled = PackSprite("btn_iron_disabled") ?? Inset;
            primaryDisabled = PackSprite("btn_wood_disabled") ?? disabled;
            sign = Frame("RPG sign", Theme.secondary, Theme.ink, false, clipped: true);
            string[] footprints =
            {
                "..............", ".........##...", "........####..", ".......#####..",
                ".......####...", ".......###....", ".......##.....", "...##.........",
                "..####.##.....", ".#####.##.....", ".####.........", ".###..........",
                ".##...........", "..............", ".##...........", ".##..........."
            };
            Steps = PixelIcon("Footprints", Theme.energy, footprints);
            Check = PixelIcon("Check", Color.white,
                ".......", "......#", ".....##", "#...##.", "##.##..", ".###...", "..#....");
        }

        static Sprite PackSprite(string name) => Resources.Load<Sprite>("PixelUi/" + name);

        TMP_FontAsset PixelFont(Font source, int sampling, float metricScale)
        {
            if (source == null) return null;
            var font = TMP_FontAsset.CreateFontAsset(source, sampling, 1, GlyphRenderMode.RASTER_HINTED,
                512, 512, AtlasPopulationMode.Dynamic);
            // The two fonts use different face scales at their native raster sizes.
            var face = font.faceInfo;
            face.scale *= metricScale;
            font.faceInfo = face;
            if (Theme.pixelFontShader != null) font.material.shader = Theme.pixelFontShader;
            font.atlasTextures[0].filterMode = FilterMode.Point;
            return font;
        }

        Sprite PixelIcon(string name, Color color, params string[] rows)
        {
            var texture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    texture.SetPixel(x, rows.Length - 1 - y, rows[y][x] == '#' ? color : Color.clear);
            return FinishSprite(texture);
        }

        Sprite BuildVillageRibbon()
        {
            const int width = 36, height = 16;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "Village ribbon", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var face = Color.Lerp(Theme.secondary, new Color32(166, 65, 33, 255), .56f);
            var fold = Color.Lerp(face, Theme.ink, .5f);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int end = Mathf.Min(x, width - x - 1);
                // Stepped ends sit behind the straight face so the text remains clear.
                if (end >= 5 && y >= 3 && y <= 14)
                    pixels[y * width + x] = y == 3 || end == 5 ? Theme.ink : y == 14 ? Color.Lerp(face, Theme.gold, .23f) : face;
                else if (end < 10 && y >= 1 && y <= 11 && end >= Mathf.Max(0, 3 - Mathf.Abs(y - 6)))
                    pixels[y * width + x] = y == 1 ? Theme.ink : fold;
            }
            texture.SetPixels(pixels);
            return FinishSprite(texture, new Vector4(10, 0, 10, 0));
        }

        Sprite FinishSprite(Texture2D texture, Vector4 border = default)
        {
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, border);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.DontSave;
            textures.Add(texture);
            sprites.Add(sprite);
            return sprite;
        }

        Sprite Frame(string name, Color fill, Color border, bool studs, bool clipped = false, bool layered = false)
        {
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x), dy = Mathf.Min(y, size - 1 - y);
                int distance = clipped ? Mathf.Min(Mathf.Min(dx, dy), dx + dy - (layered ? 5 : 3)) : Mathf.Min(dx, dy);
                var rim = y >= size / 2 ? Color.Lerp(border, Theme.light, .26f) : border;
                Color color = distance < 0 ? Color.clear : distance == 0 ? Theme.ink : distance == 1 ? rim
                    : distance == 2 ? Color.Lerp(border, fill, .65f) : fill;
                if (layered)
                {
                    if (distance == 2) color = Color.Lerp(border, Theme.ink, .35f);
                    if (distance == 3) color = Color.Lerp(border, Theme.light, .35f);
                    if (distance == 4) color = Color.Lerp(fill, Theme.ink, .36f);
                }
                if ((x == 0 || x == size - 1) && (y == 0 || y == size - 1)) color = Color.clear;
                if (studs && (x == 2 || x == size - 3) && (y == 2 || y == size - 3)) color = Theme.light;
                pixels[y * size + x] = color;
            }
            texture.SetPixels(pixels); texture.Apply(); textures.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100,
                0, SpriteMeshType.FullRect, Vector4.one * (layered ? 8 : 6));
            sprite.name = name; sprite.hideFlags = HideFlags.DontSave; sprites.Add(sprite);
            return sprite;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer; go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); Stretch(rect); return rect;
        }
        public static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

        public Image Panel(Transform parent, string name, bool inset = false)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            ApplyFrame(image, inset ? Inset : Window); return image;
        }
        public RectTransform HeaderBackdrop(Transform parent)
        {
            var backing = Rect("Header backdrop", parent).gameObject.AddComponent<Image>();
            backing.color = Theme.surface;
            backing.raycastTarget = false;
            return backing.rectTransform;
        }
        public void ApplyFrame(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.color = Color.white;
            image.type = sprite == Window || sprite == ManorStone ? Image.Type.Tiled : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = sprite.texture.name.StartsWith("panel_", StringComparison.Ordinal)
                ? 1f / Scale : 1f / (2 * Scale);
        }

        public Image Nameplate(Transform parent, string name)
        {
            var plate = Rect(name, parent).gameObject.AddComponent<Image>();
            ApplyFrame(plate, sign);
            return plate;
        }
        public TMP_Text Text(Transform parent, string value, float size, Color? color = null)
        {
            var label = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) label.font = Font;
            label.text = value; label.fontSize = Mathf.Round(size * Scale);
            label.fontStyle = FontStyles.Normal; label.color = color ?? Theme.light;
            label.characterSpacing = 0;
            label.fontWeight = FontWeight.Regular;
            label.raycastTarget = false; label.lineSpacing = 5;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        public TMP_Text Body(Transform parent, string value, float size, Color? color = null)
        {
            var label = Text(parent, value, size, color);
            if (BodyFont != null) label.font = BodyFont;
            label.lineSpacing = 1;
            return label;
        }

        public TMP_Text IconValue(Transform parent, string name, Sprite sprite, string value, float size = 24, Color? color = null)
        {
            var group = Rect(name, parent);
            var label = Body(group, value, size, color);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMin = 17 * Scale;
            label.fontSizeMax = size * Scale;
            if (sprite == null) return label;
            var icon = Rect(name + " icon", group).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f);
            icon.rectTransform.pivot = new Vector2(0, .5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.rectTransform.sizeDelta = Vector2.one * (size + 2) * Scale;
            label.rectTransform.offsetMin = new Vector2((size + 10) * Scale, 0);
            return label;
        }

        public Button QuietButton(Transform parent, string name, UnityAction action, Color fill)
        {
            var graphic = Rect(name, parent).gameObject.AddComponent<Image>();
            graphic.color = fill;
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            if (action != null) button.onClick.AddListener(action);
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .94f, .78f);
            colors.pressedColor = new Color(.64f, .66f, .50f);
            button.colors = colors;
            return button;
        }
        public VerticalLayoutGroup Stack(Transform parent, float padding = 12, float gap = 8)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            int p = Mathf.RoundToInt(padding * Scale);
            layout.padding = new RectOffset(p, p, p, p); layout.spacing = gap * Scale;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            return layout;
        }
        public void Height(Component component, float height)
        {
            var sizing = component.GetComponent<LayoutElement>() ?? component.gameObject.AddComponent<LayoutElement>();
            sizing.minHeight = sizing.preferredHeight = height * Scale; sizing.flexibleHeight = 0;
            var buttonLayout = component.GetComponent<RpgButtonLayout>();
            if (buttonLayout != null) buttonLayout.minimumHeight = height * Scale;
        }
        public TMP_Text Heading(Transform parent, string value)
        {
            var label = Text(parent, value, Theme.headingSize); Height(label, 38); return label;
        }
        public TMP_Text Paragraph(Transform parent, string value)
        {
            var label = Body(parent, value, Theme.bodySize, Theme.muted);
            label.gameObject.AddComponent<LayoutElement>().minHeight = (Theme.bodySize + 8) * Scale;
            return label;
        }
        public Button Button(Transform parent, string title, UnityAction action, RpgButtonKind kind = RpgButtonKind.Secondary)
        {
            var panel = Panel(parent, title); var button = panel.gameObject.AddComponent<Button>();
            ApplyButton(button, kind);
            if (action != null) button.onClick.AddListener(action);
            Height(button, kind == RpgButtonKind.Primary ? 60 : kind == RpgButtonKind.Navigation ? 48 : 52);
            var label = Body(panel.transform, title, Theme.buttonSize);
            label.alignment = TextAlignmentOptions.Midline;
            label.margin = new Vector4(8, 5, 8, 5) * Scale;
            var layout = panel.gameObject.AddComponent<RpgButtonLayout>();
            layout.label = label; layout.minimumHeight = panel.GetComponent<LayoutElement>().minHeight;
            layout.padding = 8 * Scale;
            var visual = panel.gameObject.AddComponent<RpgButtonState>();
            visual.Initialize(button, label, Theme.light, Theme.muted);
            return button;
        }
        public void ApplyButton(Button button, RpgButtonKind kind)
        {
            var graphic = button.GetComponent<Image>();
            ApplyFrame(graphic, kind == RpgButtonKind.Primary ? primary : kind == RpgButtonKind.Navigation ? navigation : secondary);
            graphic.raycastTarget = true; button.targetGraphic = graphic;
            button.transition = Selectable.Transition.SpriteSwap;
            var focus = kind == RpgButtonKind.Primary ? highlight : secondaryHighlight;
            button.spriteState = new SpriteState { highlightedSprite = focus, selectedSprite = focus,
                pressedSprite = kind == RpgButtonKind.Primary ? pressed : secondaryPressed,
                disabledSprite = kind == RpgButtonKind.Primary ? primaryDisabled : disabled };
            var navigationSettings = button.navigation; navigationSettings.mode = Navigation.Mode.Automatic;
            button.navigation = navigationSettings;
        }

        public Button ManorButton(Transform parent, string title, UnityAction action, Sprite icon = null)
        {
            var button = Button(parent, title, action, RpgButtonKind.Primary);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.enableAutoSizing = true;
            label.fontSizeMin = Theme.secondarySize * Scale;
            label.fontSizeMax = Theme.headingSize * Scale;
            label.margin = new Vector4(4, 4, 4, 4) * Scale;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (icon != null)
            {
                var art = Rect("Button icon", button.transform).gameObject.AddComponent<Image>();
                art.sprite = icon;
                art.raycastTarget = false;
                art.preserveAspect = true;
                art.rectTransform.offsetMin = Vector2.one * 11 * Scale;
                art.rectTransform.offsetMax = -art.rectTransform.offsetMin;
                label.color = Color.clear;
                button.GetComponent<RpgButtonState>().Initialize(button, label, Color.clear, Color.clear);
            }
            return button;
        }
        public Image Slot(Transform parent, Sprite icon, float size = 44)
        {
            var panel = Panel(parent, "Icon slot", true); Height(panel, size);
            panel.gameObject.AddComponent<LayoutElement>().preferredWidth = size * Scale;
            var image = Rect("Icon", panel.transform).gameObject.AddComponent<Image>();
            image.sprite = icon; image.preserveAspect = true; image.raycastTarget = false;
            image.rectTransform.offsetMin = Vector2.one * 6 * Scale;
            image.rectTransform.offsetMax = Vector2.one * -6 * Scale;
            if (icon == null) image.enabled = false;
            return panel;
        }
        public TMP_Text InfoRow(Transform parent, string title, string value, Sprite icon = null)
        {
            var panel = Panel(parent, title, true); Height(panel, 42);
            var label = Body(panel.transform, title, Theme.secondarySize, Theme.muted);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.rectTransform.anchorMax = new Vector2(.40f, 1);
            label.margin = new Vector4(icon == null ? 12 : 40, 4, 0, 4) * Scale;
            var detail = Body(panel.transform, value, Theme.buttonSize);
            detail.alignment = TextAlignmentOptions.MidlineRight;
            detail.rectTransform.anchorMin = new Vector2(.40f, 0);
            detail.margin = new Vector4(0, 4, 12, 4) * Scale;
            if (icon != null)
            {
                var art = Rect("Resource icon", panel.transform).gameObject.AddComponent<Image>();
                art.sprite = icon; art.preserveAspect = true; art.raycastTarget = false;
                art.rectTransform.anchorMin = new Vector2(0, .15f); art.rectTransform.anchorMax = new Vector2(0, .85f);
                art.rectTransform.offsetMin = new Vector2(10 * Scale, 0); art.rectTransform.offsetMax = new Vector2(34 * Scale, 0);
            }
            return detail;
        }
        public void PartyMember(Transform parent, Sprite icon, string name, int level, int hp, int maxHp)
        {
            var row = Panel(parent, "Party member", true); Height(row, 60);
            var art = Slot(row.transform, icon, 48);
            art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0, .5f);
            art.rectTransform.pivot = new Vector2(0, .5f);
            art.rectTransform.anchoredPosition = new Vector2(8 * Scale, 0);
            art.rectTransform.sizeDelta = new Vector2(48, 48) * Scale;
            var label = Body(row.transform, name + "  Lv " + level, Theme.bodySize);
            label.rectTransform.offsetMin = new Vector2(66, 30) * Scale;
            label.rectTransform.offsetMax = new Vector2(-10, -5) * Scale;
            var health = Body(row.transform, "HP " + hp + " / " + maxHp, Theme.secondarySize, Theme.muted);
            health.rectTransform.offsetMin = new Vector2(66, 7) * Scale;
            health.rectTransform.offsetMax = new Vector2(-10, -32) * Scale;
        }
        public void Dispose()
        {
            foreach (var sprite in sprites) Destroy(sprite);
            foreach (var texture in textures) Destroy(texture);
            ReleaseFont(BodyFont);
            ReleaseFont(Font);
            if (ownsTheme) Destroy(Theme);
        }
        static void ReleaseFont(TMP_FontAsset font)
        {
            if (font == null) return;
            foreach (var atlas in font.atlasTextures) Destroy(atlas);
            Destroy(font.material);
            Destroy(font);
        }
        static void Destroy(UnityEngine.Object value)
        { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
    }
}
