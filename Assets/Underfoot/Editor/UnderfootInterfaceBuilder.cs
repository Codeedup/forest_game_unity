using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        const string Page = "221B2B", PaperText = "FFF5DB", AcornGold = "FFD58B", Fern = "A9E8CD";

        static void AccessibleUI(UnderfootDemo demo, UnderfootSoundscape sound)
        {
            var canvas = new GameObject("Underfoot interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var ui = demo.gameObject.AddComponent<UnderfootSettings>();
            demo.settings = demo.player.orbit.settings = ui;
            ui.demo = demo;
            ui.canvas = canvas.GetComponent<Canvas>();
            ui.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Only explicit keys navigate. The legacy axes also contain WASD and Space.
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            var cards = new List<Image>();
            RectTransform Card(string name, Vector2 anchor, float x, float y, float w, float h)
            {
                var panel = UIObject(name, canvas.transform, new Vector2(x, y), new Vector2(w, h));
                panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
                cards.Add(CardBackground(panel));
                return panel;
            }

            var quest = Card("The journey", Vector2.up, 18, -16, 442, 94);
            Sprig(quest);
            Inscription(quest, "U N D E R F O O T", 51, 5, 340, 25, 14, AcornGold, TextAnchor.MiddleLeft, true);
            demo.questLabel = Inscription(quest, "", 51, 27, 382, 61, 18, PaperText, TextAnchor.MiddleLeft);
            ui.pauseButton = JournalButton(canvas.transform, "Settings   [Esc]", 18, 117, 193, 36, out _);
            ui.muteButton = JournalButton(canvas.transform, "Sound on   [M]", 219, 117, 182, 36, out var soundText);
            sound.soundLabel = soundText;

            var size = Card("Height", Vector2.one, -18, -16, 330, 117);
            ui.heightTitle = Inscription(size, "HEIGHT   [Tab]", 16, 5, 207, 30, 15, AcornGold, TextAnchor.MiddleLeft, true);
            demo.heightLabel = Inscription(size, "1.70 m", 195, 4, 119, 31, 19, PaperText, TextAnchor.MiddleRight, true);
            ui.heightFocus = UIObject("Focused height control", size, Vector2.zero, size.sizeDelta).gameObject;
            var focus = ui.heightFocus.transform;
            Inlay(focus, "Top", 165, 0, 326, 4, Fern);
            Inlay(focus, "Bottom", 165, 117, 326, 4, Fern);
            Inlay(focus, "Left", 0, 58.5f, 4, 117, Fern);
            Inlay(focus, "Right", 330, 58.5f, 4, 117, Fern);
            ui.heightFocus.SetActive(false);
            demo.sizeSlider = AcornSlider(size);
            ui.tinyButton = JournalButton(size, "Tiny   [1]", 14, 72, 146, 34, out _);
            ui.humanButton = JournalButton(size, "Human   [2]", 170, 72, 146, 34, out _);

            var footer = Card("Prompt and keys", Vector2.right * .5f, 0, 14, 850, 66);
            var caption = Card("Story captions", Vector2.right * .5f, 0, 88, 850, 76);
            demo.promptLabel = Inscription(footer, "", 16, 7, 818, 25, 19, AcornGold, TextAnchor.MiddleCenter, true);
            demo.messageLabel = Inscription(caption, "", 16, 10, 818, 56, 21, PaperText, TextAnchor.MiddleCenter);
            var layout = caption.gameObject.AddComponent<UnderfootMessagePanel>();
            layout.footer = footer;
            layout.subtitle = caption;
            layout.message = demo.messageLabel;
            layout.prompt = demo.promptLabel;
            layout.controls = ui.controls = Inscription(footer,
                "WASD  Walk    ·    Arrows or right-drag  Look    ·    Space  Jump    ·    E  Interact    ·    R  Reset",
                16, 36, 818, 22, 15, PaperText, TextAnchor.MiddleCenter);
            FiresideUI(demo, canvas.transform);
            Journal(ui, cards);
            ui.cards = cards.ToArray();
        }

        static void FiresideUI(UnderfootDemo demo, Transform canvas)
        {
            var scene = demo.fireside = demo.gameObject.AddComponent<UnderfootFireside>();
            scene.demo = demo;
            // The journal sits above both layers and is available during the close-up.
            RectTransform Layer(string name)
            {
                var layer = UIObject(name, canvas, Vector2.zero, Vector2.zero);
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                return layer;
            }
            var hud = Layer("Journey controls");
            while (canvas.GetChild(0) != hud) canvas.GetChild(0).SetParent(hud, false);
            scene.hud = hud.gameObject.AddComponent<CanvasGroup>();
            var veil = Layer("Firelight");
            scene.veil = veil.gameObject.AddComponent<Image>();
            scene.veil.color = WithAlpha("271526", 0);
            scene.veil.raycastTarget = false;
            var ending = Layer("A different perspective");
            scene.ending = ending.gameObject.AddComponent<CanvasGroup>();
            scene.ending.alpha = 0;
            scene.ending.blocksRaycasts = scene.ending.interactable = false;
            var panel = UIObject("The oak sings", ending, Vector2.zero, new Vector2(1000, 360));
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            const string path = Root + "/Materials/Fireside.png";
            var wood = (TextureImporter)AssetImporter.GetAtPath(path);
            if (wood.npotScale != TextureImporterNPOTScale.None || !wood.alphaIsTransparency || wood.mipmapEnabled || wood.maxTextureSize < 2400)
            {
                wood.npotScale = TextureImporterNPOTScale.None;
                wood.alphaIsTransparency = true;
                wood.mipmapEnabled = false;
                wood.maxTextureSize = 4096;
                wood.textureCompression = TextureImporterCompression.Uncompressed;
                wood.SaveAndReimport();
            }
            var plaque = UIObject("Carved oak and acorns", panel, new Vector2(-100, 80), new Vector2(1200, 520))
                .gameObject.AddComponent<RawImage>();
            plaque.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            plaque.raycastTarget = false;
            Inscription(panel, "U N D E R F O O T", 200, 28, 600, 48, 18, AcornGold, TextAnchor.MiddleCenter, true);
            Inscription(panel, "Thank you for looking at things", 85, 78, 830, 61, 36, PaperText, TextAnchor.MiddleCenter);
            Inscription(panel, "from a different perspective.", 85, 137, 830, 64, 40, AcornGold, TextAnchor.MiddleCenter, true)
                .fontStyle = FontStyle.BoldAndItalic;
            scene.explore = JournalButton(panel, "Keep exploring", 211, 253, 275, 52, out _);
            scene.replay = JournalButton(panel, "Play again   [R]", 514, 253, 275, 52, out _);
            foreach (var choice in new[] {scene.explore, scene.replay})
            {
                var colors = choice.colors;
                colors.fadeDuration = 0;
                colors.normalColor = Hex("723C28");
                colors.disabledColor = colors.normalColor;
                colors.highlightedColor = Hex("436141");
                colors.selectedColor = Hex("295840");
                colors.pressedColor = Hex("203B2A");
                choice.colors = colors;
                var trim = choice.gameObject.AddComponent<Outline>();
                trim.effectDistance = new Vector2(1.5f, -1.5f);
                trim.effectColor = Hex("DEA35E");
            }
            scene.selection = Inlay(panel, "Current choice", 233, 279, 12, 12, AcornGold).rectTransform;
            scene.selection.localRotation = Quaternion.Euler(0, 0, 45);
            Inscription(panel, "Tab   Choose      ·      Enter   Select", 0, 315, 1000, 34, 15, PaperText, TextAnchor.MiddleCenter);
        }

        static Image CardBackground(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = .55f;
            image.color = WithAlpha(Page, .93f);
            image.raycastTarget = false;
            return image;
        }

        static Text Inscription(Transform parent, string title, float x, float y, float width, float height, int points,
            string color, TextAnchor align, bool bold = false)
        {
            var label = TextAt(title, parent, new Vector2(x, -y), new Vector2(width, height), points, color);
            label.alignment = align;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            return label;
        }

        static Image Inlay(Transform parent, string name, float x, float y, float w, float h, string color, bool round = false)
        {
            var rect = UIObject(name, parent, new Vector2(x, -y), new Vector2(w, h));
            rect.pivot = new Vector2(.5f, .5f);
            var image = rect.gameObject.AddComponent<Image>();
            if (round) image.sprite = BuiltinSprite("UI/Skin/Knob.psd");
            image.raycastTarget = false;
            image.color = Hex(color);
            return image;
        }

        static void Sprig(RectTransform parent)
        {
            Inlay(parent, "Stem", 26, 52, 2, 53, AcornGold);
            for (int i = 0; i < 3; i++)
                for (int side = -1; side <= 1; side += 2)
                    Inlay(parent, "Leaf", 26 + side * 7, 63 - i * 14 + side * 2, 16 - i * 2, 7, i == 2 ? AcornGold : Fern, true)
                        .transform.localRotation = Quaternion.Euler(0, 0, side * 44);
            Inlay(parent, "Bud", 26, 20, 8, 8, AcornGold).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        static Button JournalButton(Transform parent, string title, int x, int y, int w, int h, out Text label)
        {
            var rect = UIObject(title.Length == 0 ? "Choice" : title, parent, new Vector2(x, -y), new Vector2(w, h));
            var button = rect.gameObject.AddComponent<Button>();
            var face = CardBackground(rect);
            face.raycastTarget = true;
            face.color = Color.white;
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = Hex("343146");
            colors.highlightedColor = Hex("3F575C");
            colors.pressedColor = Hex("674667");
            colors.selectedColor = Hex("25544E");
            colors.fadeDuration = .08f;
            button.colors = colors;
            label = title.Length == 0 ? null :
                Inscription(rect, title, 0, 0, w, h, 16, PaperText, TextAnchor.MiddleCenter, true);
            return button;
        }

        static Slider AcornSlider(RectTransform size)
        {
            var area = UIObject("Continuous height", size, new Vector2(12, -33), new Vector2(306, 37));
            area.gameObject.AddComponent<Image>().color = Color.clear;
            var slider = area.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            Inlay(area, "Trail", 153, 19, 278, 5, Fern);
            var track = UIObject("Track", area, new Vector2(14, -6), new Vector2(278, 25));
            var handle = Inlay(track, "Acorn", 0, 0, 20, 0, AcornGold, true);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            handle.raycastTarget = true;
            Inlay(handle.rectTransform, "Cap", 10, 6, 25, 13, "C67C43", true);
            Inlay(handle.rectTransform, "Stalk", 11, 0, 3, 8, AcornGold).transform.localRotation = Quaternion.Euler(0, 0, -20);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = 1;
            return slider;
        }

        static void Journal(UnderfootSettings ui, List<Image> cards)
        {
            var dim = UIObject("Paused", ui.canvas.transform, Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.gameObject.AddComponent<Image>().color = WithAlpha("100D19", .68f);
            var page = UIObject("Settings", dim, Vector2.zero, new Vector2(730, 672));
            page.anchorMin = page.anchorMax = page.pivot = Vector2.one * .5f;
            var background = CardBackground(page);
            background.color = Hex(Page);
            cards.Add(background);
            Inscription(page, "Rest beneath the oak", 25, 9, 470, 40, 22, AcornGold, TextAnchor.MiddleLeft, true);
            Inscription(page, "PAUSED", 502, 9, 201, 40, 15, Fern, TextAnchor.MiddleRight, true);
            string[] titles = {
                "Resume", "Text size", "High contrast", "Reduce camera motion", "Reduce visual effects",
                "Extra guidance", "Look sensitivity", "Invert vertical look", "Mute all sound", "Music",
                "Ambience", "Effects and voice", "Restart journey"
            };
            ui.rows = new UnderfootSettings.Row[titles.Length];
            for (int i = 0; i < titles.Length; i++)
            {
                var row = new UnderfootSettings.Row();
                row.button = JournalButton(page, "", 23, 56 + i * 43, 684, 39, out _);
                var rect = row.button.transform;
                rect.name = titles[i];
                row.cursor = Inlay(rect, "Keyboard selection", 20, 20, 10, 10, AcornGold);
                row.cursor.transform.localRotation = Quaternion.Euler(0, 0, 45);
                row.cursor.enabled = false;
                Inscription(rect, titles[i], 40, 0, 380, 39, 18, PaperText, TextAnchor.MiddleLeft);
                row.value = Inscription(rect, "", 475, 0, 150, 39, 17, Fern, TextAnchor.MiddleCenter, true);
                if (i > 0 && i < titles.Length - 1)
                {
                    row.less = JournalButton(rect, "<", 429, 0, 46, 39, out _);
                    row.more = JournalButton(rect, ">", 625, 0, 46, 39, out _);
                }
                else row.value.text = i == 0 ? "Esc" : "R";
                ui.rows[i] = row;
            }
            Inscription(page, "Up / Down  Choose   ·   Left / Right  Change   ·   Enter  Select",
                15, 622, 700, 34, 16, PaperText, TextAnchor.MiddleCenter);
            ui.menu = dim.gameObject;
            ui.menu.SetActive(false);
        }
    }
}
