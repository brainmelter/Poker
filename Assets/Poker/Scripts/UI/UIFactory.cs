using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VelvetAce
{
    /// <summary>Small helpers for building the UGUI interface in code.</summary>
    public static class UIFactory
    {
        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _font;
            }
        }

        // ------------------------------------------------------------------ rectangles
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        public static RectTransform At(this RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform StretchFill(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static RectTransform Container(Transform parent, string name, float x, float y, float w, float h)
        {
            return Rect(name, parent).At(x, y, w, h);
        }

        // ------------------------------------------------------------------ images
        public static Image Img(Transform parent, string name, Sprite sprite, Color color, Image.Type type = Image.Type.Simple, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = raycast;
            return image;
        }

        /// <summary>Adds a stretched image filling the given parent rectangle.</summary>
        public static Image Fill(RectTransform parent, string name, Sprite sprite, Color color, bool sliced = true, bool raycast = false, float inset = 0f)
        {
            Image image = Img(parent, name, sprite, color, sliced ? Image.Type.Sliced : Image.Type.Simple, raycast);
            ((RectTransform)image.transform).StretchFill(inset);
            return image;
        }

        /// <summary>Adds a 9-sliced blurred drop shadow that sits behind a container's children.</summary>
        public static Image AddShadow(RectTransform target, int radius, int blur, float alpha = 0.4f, float offsetX = 0f, float offsetY = -4f, int grow = 0)
        {
            float margin = blur + 2 + grow;
            var rt = Stretch("Shadow", target);
            rt.offsetMin = new Vector2(-margin, -margin + offsetY);
            rt.offsetMax = new Vector2(margin, margin + offsetY);

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UISprites.SoftShadow(radius, blur);
            image.type = Image.Type.Sliced;
            image.color = new Color(0f, 0f, 0f, alpha);
            image.raycastTarget = false;
            rt.SetAsFirstSibling();
            return image;
        }

        /// <summary>
        /// Creates a rounded panel container with optional soft shadow and outline.
        /// Returns the root so callers can add content on top.
        /// </summary>
        public static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, int radius, Color fill,
            Color? stroke = null, float strokeThickness = 2f, int shadowBlur = 0, float shadowAlpha = 0.4f, float shadowY = -4f, bool raycast = false)
        {
            RectTransform root = Container(parent, name, x, y, w, h);
            if (shadowBlur > 0)
            {
                AddShadow(root, radius, shadowBlur, shadowAlpha, 0f, shadowY);
            }

            Image bg = Fill(root, "Background", UISprites.Rounded(radius), fill, true, raycast);
            bg.name = "Background";
            if (stroke.HasValue)
            {
                Fill(root, "Outline", UISprites.RoundedStroke(radius, strokeThickness), stroke.Value);
            }

            return root;
        }

        // ------------------------------------------------------------------ text
        public static Text Label(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment,
            float x, float y, float w, float h, FontStyle style = FontStyle.Normal, bool shadow = false, bool richText = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.At(x, y, w, h);

            var text = go.GetComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = richText;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(0f, -1.5f);
                sh.useGraphicAlpha = true;
            }

            return text;
        }

        /// <summary>Creates a text element that fills its parent, with optional padding.</summary>
        public static Text FillText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment,
            FontStyle style = FontStyle.Bold, float padLeft = 0f, float padRight = 0f, float padTop = 0f, float padBottom = 0f, bool shadow = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padLeft, padBottom);
            rt.offsetMax = new Vector2(-padRight, -padTop);

            var text = go.GetComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.5f);
                sh.effectDistance = new Vector2(0f, -1.5f);
                sh.useGraphicAlpha = true;
            }

            return text;
        }

        public static void AutoFit(Text text, int minSize, int maxSize)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = maxSize;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public static SuitIcon Suit(Transform parent, string name, int suit, Color color, float x, float y, float size)
        {
            return SuitAt(parent, name, suit, color, x, y, size, size);
        }

        public static SuitIcon SuitAt(Transform parent, string name, int suit, Color color, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.At(x, y, w, h);

            var icon = go.AddComponent<SuitIcon>();
            icon.Configure(suit, color);
            return icon;
        }

        // ------------------------------------------------------------------ buttons
        public static Button Button(Transform parent, string name, float x, float y, float w, float h, int radius, Color background,
            Color textColor, string label, int fontSize, UnityAction onClick, out Text labelText,
            Color? stroke = null, float strokeThickness = 1.8f, int minFont = 0)
        {
            RectTransform root = Container(parent, name, x, y, w, h);
            Image bg = Fill(root, "Background", UISprites.Rounded(radius), background, true, true);
            if (stroke.HasValue)
            {
                Fill(root, "Outline", UISprites.RoundedStroke(radius, strokeThickness), stroke.Value);
            }

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.07f;
            button.colors = colors;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            if (onClick != null) button.onClick.AddListener(onClick);

            labelText = FillText(root, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, 6f, 6f, 0f, 0f);
            if (minFont > 0)
            {
                AutoFit(labelText, minFont, fontSize);
            }

            return button;
        }

        public static Button Button(Transform parent, string name, float x, float y, float w, float h, int radius, Color background,
            Color textColor, string label, int fontSize, UnityAction onClick, Color? stroke = null, float strokeThickness = 1.8f, int minFont = 0)
        {
            return Button(parent, name, x, y, w, h, radius, background, textColor, label, fontSize, onClick, out _, stroke, strokeThickness, minFont);
        }
    }
}
