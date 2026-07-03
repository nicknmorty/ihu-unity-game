using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IHU.UI
{
    // Code-built uGUI. Placeholder-art draft: colored panels, silhouette
    // portraits and clean typography, all constructed at runtime so the scene
    // needs zero hand wiring. Designed to read comfortably at 2560x1440 couch
    // distance (reference resolution is 2560x1440, big fonts, big hit targets).
    public static class UIFactory
    {
        static Font _font;
        public static Font UiFont
        {
            get
            {
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                    catch (System.Exception) { }
                    if (_font == null)
                    {
                        try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                        catch (System.Exception) { }
                    }
                    if (_font == null)
                        _font = Font.CreateDynamicFontFromOSFont("Arial", 40);
                }
                return _font;
            }
        }

        // ---- Palette ----
        public static readonly Color Bg = Hex("#10131C");
        public static readonly Color PanelDark = Hex("#171C29");
        public static readonly Color PanelMid = Hex("#1F2637");
        public static readonly Color PanelLight = Hex("#2A3349");
        public static readonly Color Accent = Hex("#E8B54D");   // bureau gold
        public static readonly Color AccentAlt = Hex("#5DBB8D"); // evidence green
        public static readonly Color Danger = Hex("#C24B4B");
        public static readonly Color TextMain = Hex("#ECEFF7");
        public static readonly Color TextDim = Hex("#9AA3B8");

        public static Color Hex(string hex)
        {
            Color c;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.magenta;
        }

        // ---- Canvas / event system ----
        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2560, 1440);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        // ---- Rect helpers ----
        public static RectTransform Stretch(GameObject go, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        // ---- Widgets ----
        public static GameObject Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            Stretch(go);
            return go;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = UiFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            Stretch(go);
            return t;
        }

        public static Button TextButton(Transform parent, string name, string label, int fontSize,
            Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var t = Label(go.transform, "Label", label, fontSize, fg, TextAnchor.MiddleCenter);
            Stretch(t.gameObject, 24, 24, 8, 8);
            return btn;
        }

        public static void SetButtonLabel(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        // Vertical scroll view. Returns the content transform to add children to.
        public static RectTransform ScrollView(Transform parent, string name, out ScrollRect scroll)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0, 0, 0, 0.18f);
            Stretch(root);
            scroll = root.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;

            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(root.transform, false);
            var vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(1, 1, 1, 0.01f);
            viewport.AddComponent<RectMask2D>();
            Stretch(viewport, 8, 8, 8, 8);

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var crt = content.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.spacing = 16;
            layout.padding = new RectOffset(16, 16, 16, 16);
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = crt;
            return crt;
        }

        // A layout-friendly text block for scroll content.
        public static Text Paragraph(Transform content, string text, int size, Color color)
        {
            var t = Label(content, "Paragraph", text, size, color);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1;
            return t;
        }

        // A layout-friendly button for scroll content.
        public static Button ListButton(Transform content, string label, int fontSize, Color bg, Color fg,
            float height, UnityEngine.Events.UnityAction onClick)
        {
            var b = TextButton(content, "ListButton", label, fontSize, bg, fg, onClick);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.alignment = TextAnchor.MiddleLeft;
            return b;
        }

        // Colored silhouette "portrait": rounded-ish block + big initial.
        public static GameObject Portrait(Transform parent, string name, Color color, string initial, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size * 1.25f);

            var head = new GameObject("Head");
            head.transform.SetParent(go.transform, false);
            var headImg = head.AddComponent<Image>();
            headImg.color = new Color(0f, 0f, 0f, 0.35f);
            Place(head, new Vector2(0.28f, 0.55f), new Vector2(0.72f, 0.95f), Vector2.zero, Vector2.zero);

            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            var bodyImg = body.AddComponent<Image>();
            bodyImg.color = new Color(0f, 0f, 0f, 0.35f);
            Place(body, new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.5f), Vector2.zero, Vector2.zero);

            var t = Label(go.transform, "Initial", initial, Mathf.RoundToInt(size * 0.42f), new Color(1, 1, 1, 0.9f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.gameObject);
            return go;
        }
    }
}
