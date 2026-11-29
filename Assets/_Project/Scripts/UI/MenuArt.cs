using System;
using UnityEngine;
using UnityEngine.UI;

namespace TiantaiDash
{
    internal enum MenuTone { Paper, Primary, Caution }

    internal static class MenuArt
    {
        internal static Color Ink => UiTheme.Ink;
        internal static Color Paper => UiTheme.Paper;
        internal static Color Rose => UiTheme.Rose;
        internal static Color Muted => UiTheme.Muted;
        internal static Color Rule => UiTheme.Rule;
        internal static Color Gold => UiTheme.Gold;
        internal static Color ShadowInk => UiTheme.ShadowInk;

        static readonly Sprite[] ControlIcons = new Sprite[6];
        static Font _font;
        static Sprite _soft, _round, _spark, _chevron;

        internal static Font SharedFont => _font != null
            ? _font : _font = Resources.Load<Font>("UI/TiantaiHUDRound-Medium");

        internal static Sprite Soft => _soft != null ? _soft : _soft = Rounded(13);
        internal static Sprite Round => _round != null ? _round : _round = Rounded(24);
        internal static Sprite Spark => _spark != null ? _spark : _spark = Symbol((x, y) =>
            0.92f - Mathf.Sqrt(Mathf.Abs(x - 1f)) - Mathf.Sqrt(Mathf.Abs(y - 1f)));
        internal static Sprite Chevron => _chevron != null ? _chevron : _chevron = LineSymbol(
            new Vector4(.7f, .48f, 1.24f, 1f), new Vector4(1.24f, 1f, .7f, 1.52f));

        internal static void Face(Text text, Color color)
        {
            if (text == null) return;
            if (SharedFont != null) text.font = SharedFont;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            foreach (Shadow edge in text.GetComponents<Shadow>()) edge.enabled = false;
        }

        internal static void Title(CanvasGroup group)
        {
            if (group == null) return;
            var title = group.transform.Find("TitleRect")?.GetComponent<Text>();
            if (title == null) title = group.GetComponentInChildren<Text>(true);
            Face(title, Paper);
            if (title == null) return;
            title.fontSize = 92;
            var outline = title.GetComponent<Outline>();
            if (outline == null) outline = title.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(2f, -2f);

            float titleWidth = Mathf.Min(title.preferredWidth, title.rectTransform.rect.width - 22f);
            Icon(group.transform, "TitleSpark", Spark, Gold,
                new Vector2(titleWidth + 2f, -24f), new Vector2(27f, 32f));
        }

        internal static void Panel(CanvasGroup group, RectTransform panel)
        {
            if (panel == null || group == null) return;
            Image dimmer = group.transform.Find("Dimmer")?.GetComponent<Image>();
            if (dimmer != null) dimmer.color = new Color32(49, 26, 50, 72);

            var fill = panel.Find("Fill")?.GetComponent<Image>();
            if (fill != null)
            {
                Shape(fill, Round, Rule);
                SurfaceBehind(fill, "PanelShadow", Round, ShadowInk, new Vector2(0f, -7f), Vector2.zero);
                var face = SurfaceBehind(fill, "PanelPaper", Round, Paper, Vector2.zero, new Vector2(-4f, -4f));
                face.transform.SetSiblingIndex(fill.transform.GetSiblingIndex() + 1);
            }

            foreach (Transform item in panel)
                if (item.name.StartsWith("Frame", StringComparison.Ordinal) || item.name == "InnerLine")
                    item.gameObject.SetActive(false);

            foreach (Text text in panel.GetComponentsInChildren<Text>(true))
                Face(text, text.name == "TitleRect" || text.name == "LabelRect" ? Ink : Muted);
            foreach (Image image in panel.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Rule") image.color = Rule;
                else if (image.name.StartsWith("Key_", StringComparison.Ordinal))
                    Shape(image, Soft, new Color32(246, 220, 228, 255));
            }
        }

        internal static void Guide(RectTransform panel)
        {
            if (panel == null) return;
            int i = 0;
            foreach (Transform item in panel)
            {
                if (item.name.StartsWith("Mechanism_", StringComparison.Ordinal))
                {
                    Hide(item, "Fill");
                    Hide(item, "Accent");
                    Hide(item, "NumRect");
                    var topLine = item.Find("TopLine")?.GetComponent<Image>();
                    if (topLine != null) topLine.color = Rule;
                    var title = item.Find("TitleRect") as RectTransform;
                    if (title != null) title.anchoredPosition = new Vector2(14f, title.anchoredPosition.y);
                }
                else if (item.name == "ControlsCard")
                {
                    Image fill = item.Find("Fill")?.GetComponent<Image>();
                    if (fill != null) Shape(fill, Soft, new Color32(222, 197, 231, 82));
                    Hide(item, "LineL");
                    Hide(item, "LineT");
                    foreach (Transform row in item)
                    {
                        if (!row.name.StartsWith("Control_", StringComparison.Ordinal)) continue;
                        Image icon = row.Find("Icon")?.GetComponent<Image>();
                        int symbol = ControlIndex(row.name, i);
                        if (icon != null)
                        {
                            icon.sprite = ControlIcon(symbol);
                            icon.color = Ink;
                        }
                        i++;
                    }
                }
            }
        }

        static int ControlIndex(string branch, int fallback)
        {
            switch (branch)
            {
                case "Control_跳跃": return 0;
                case "Control_攻击": return 1;
                case "Control_冲刺": return 2;
                case "Control_暂停": return 3;
                case "Control_重开": return 4;
                case "Control_临时道具": return 5;
                default: return Mathf.Clamp(fallback, 0, ControlIcons.Length - 1);
            }
        }

        static Sprite ControlIcon(int i)
        {
            if (ControlIcons[i] != null) return ControlIcons[i];
            switch (i)
            {
                case 0: return ControlIcons[i] = LineSymbol(new Vector4(.45f, .84f, 1f, 1.45f), new Vector4(1f, 1.45f, 1.55f, .84f));
                case 1: return ControlIcons[i] = LineSymbol(new Vector4(.43f, .43f, 1.55f, 1.55f), new Vector4(.48f, .89f, .89f, .48f));
                case 2: return ControlIcons[i] = LineSymbol(new Vector4(.34f, 1f, 1.58f, 1f), new Vector4(1.15f, 1.42f, 1.58f, 1f), new Vector4(1.58f, 1f, 1.15f, .58f));
                case 3: return ControlIcons[i] = LineSymbol(new Vector4(.77f, .47f, .77f, 1.53f), new Vector4(1.23f, .47f, 1.23f, 1.53f));
                case 4: return ControlIcons[i] = Symbol((x, y) => Mathf.Max(
                    x > 1.15f && y > 1.12f ? -1f : .095f - Mathf.Abs(new Vector2(x - 1f, y - 1f).magnitude - .48f),
                    Mathf.Max(Stroke(x, y, new Vector4(1.13f, 1.15f, 1.52f, 1.15f)), Stroke(x, y, new Vector4(1.52f, 1.15f, 1.52f, 1.53f)))));
                default: return ControlIcons[i] = Spark;
            }
        }

        internal static void Hide(Transform root, string name)
        {
            Transform child = root.Find(name);
            if (child != null) child.gameObject.SetActive(false);
        }

        internal static void Shape(Image image, Sprite shape, Color color)
        {
            image.sprite = shape;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = color;
        }

        internal static Image SurfaceBehind(Image reference, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            Image image = NewImage(reference.transform.parent, name);
            var rect = image.rectTransform;
            rect.anchorMin = reference.rectTransform.anchorMin;
            rect.anchorMax = reference.rectTransform.anchorMax;
            rect.pivot = reference.rectTransform.pivot;
            rect.anchoredPosition = reference.rectTransform.anchoredPosition + position;
            rect.sizeDelta = reference.rectTransform.sizeDelta + size;
            rect.SetSiblingIndex(reference.transform.GetSiblingIndex());
            Shape(image, sprite, color);
            return image;
        }

        internal static Image Icon(Transform parent, string name, Sprite sprite, Color color, Vector2 topLeft, Vector2 size)
        {
            Image image = NewImage(parent, name);
            image.sprite = sprite;
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
            return image;
        }

        static Image NewImage(Transform parent, string name)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            Image image = node.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        static Sprite Rounded(int radiusUnits)
        {
            int r = radiusUnits * 2;
            int side = 2 * r + 4;
            float midpoint = side * .5f;
            float border = r + 1f;
            return SpriteFrom(side, new Vector4(border, border, border, border), (x, y) =>
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - midpoint) - 1f);
                float dy = Mathf.Max(0f, Mathf.Abs(y - midpoint) - 1f);
                return Mathf.Clamp01(r + .5f - new Vector2(dx, dy).magnitude);
            });
        }

        static Sprite LineSymbol(params Vector4[] lines) => Symbol((x, y) =>
        {
            float shape = -1f;
            foreach (Vector4 line in lines) shape = Mathf.Max(shape, Stroke(x, y, line));
            return shape;
        });

        static float Stroke(float x, float y, Vector4 line)
        {
            var from = new Vector2(line.x, line.y);
            var segment = new Vector2(line.z, line.w) - from;
            var point = new Vector2(x, y) - from;
            float t = Mathf.Clamp01(Vector2.Dot(point, segment) / segment.sqrMagnitude);
            return .105f - (point - segment * t).magnitude;
        }

        static Sprite Symbol(Func<float, float, float> sdf) =>
            SpriteFrom(40, Vector4.zero, (x, y) => Mathf.Clamp01(.5f + 17f * sdf(x / 20f, y / 20f)));

        static Sprite SpriteFrom(int side, Vector4 border, Func<float, float, float> opacity)
        {
            const HideFlags runtimeOnly = HideFlags.HideInHierarchy | HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = runtimeOnly
            };
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
                pixels[y * side + x] = new Color32(255, 255, 255,
                    (byte)Mathf.RoundToInt(opacity(x + .5f, y + .5f) * 255f));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, side, side), new Vector2(.5f, .5f),
                200f, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = runtimeOnly;
            return sprite;
        }
    }
}
