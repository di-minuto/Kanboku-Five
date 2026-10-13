using System;
using UnityEngine;
using UnityEngine.UI;

namespace HoopQuest.Core
{
    /// <summary>
    /// Construye la jerarquía uGUI del menú principal (Canvas, fondo ilustrado, personajes, logo, botones, panel inferior y ventana modal).
    /// Se usa en el Editor (Kanboku Five/16 - Build Main Menu: la deja guardada en la escena) y, si la escena no la trae, MainMenuScreen la crea al arrancar.
    /// Los sprites viven en Resources/UI/MainMenu. Resolución de referencia 1920x1080 (se escala por altura).
    /// </summary>
    public static class MainMenuBuilder
    {
        public const string SpritePath = "UI/MainMenu/";
        public static readonly Vector2 Ref = new Vector2(1920f, 1080f);

        public static readonly Color Ink = new Color(0.02f, 0.04f, 0.16f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.28f, 1f);

        private static Font font;
        public static Font MenuFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Spr(string name)
        {
            var s = Resources.Load<Sprite>(SpritePath + name);
            if (s == null) Debug.LogWarning("[MainMenu] Falta el sprite Resources/" + SpritePath + name);
            return s;
        }

        // ------------------------------------------------------------ helpers
        public static RectTransform NewRT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform r, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = amin; r.anchorMax = amax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        public static Image AddImage(RectTransform r, Sprite s, bool sliced = false, bool preserveAspect = false)
        {
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = preserveAspect;
            if (sliced) img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        public static Text AddText(RectTransform r, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.BoldAndItalic, bool outline = true)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = MenuFont; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor; t.fontStyle = style;
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            if (outline)
            {
                var o = r.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.01f, 0.03f, 0.14f, 0.95f); o.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return t;
        }

        // ------------------------------------------------------------ construcción
        public static MainMenuView Build(Transform parent)
        {
            var canvasGo = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            var view = canvasGo.AddComponent<MainMenuView>();
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = Ref;
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 1f;   // escala por altura
            view.canvas = canvas;
            var root = (RectTransform)canvasGo.transform;

            // ---- Fondo ilustrado (llena la pantalla sin deformarse) + viñeta izquierda para leer los botones
            view.background = NewRT("Background", root); Stretch(view.background);
            var clip = view.background.gameObject.AddComponent<RectMask2D>();
            var art = NewRT("Art", view.background); Stretch(art);
            var bg = AddImage(art, Spr("menu_bg"));
            bg.preserveAspect = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1672f / 941f;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            var vigL = NewRT("VignetteLeft", view.background); Stretch(vigL); AddImage(vigL, Spr("ui_vignette_left"));
            var vigB = NewRT("VignetteBottom", view.background); Place(vigB, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 520)); AddImage(vigB, Spr("ui_vignette_bottom"));

            // ---- Personajes (a la derecha, Raiki detrás y Ryu delante, dominando la composición)
            view.characters = NewRT("Characters", root); Stretch(view.characters);
            view.raiki = NewRT("Raiki", view.characters);
            Place(view.raiki, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-190, -10), new Vector2(660, 930));
            var rk = AddImage(view.raiki, Spr("menu_raiki"), false, true); rk.color = new Color(0.82f, 0.84f, 0.95f, 1f);
            view.ryu = NewRT("Ryu", view.characters);
            Place(view.ryu, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(-610, -30), new Vector2(790, 1050));
            AddImage(view.ryu, Spr("menu_ryu"), false, true);

            // ---- Logo
            view.logo = NewRT("Logo", root);
            Place(view.logo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -26), new Vector2(740, 306));
            AddImage(view.logo, Spr("menu_logo"), false, true);

            // ---- Botones (columna a la izquierda)
            view.buttonColumn = NewRT("ButtonColumn", root);
            Place(view.buttonColumn, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -372), new Vector2(640, 480));
            string[] icons = { "icon_newgame", "icon_continue", "icon_options", "icon_credits", "icon_exit" };
            view.buttons = new MenuButtonView[5];
            for (int i = 0; i < 5; i++)
            {
                var b = new MenuButtonView();
                b.root = NewRT("Button_" + MainMenuTexts.Labels[i].Replace(' ', '_'), view.buttonColumn);
                Place(b.root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -i * 96), new Vector2(620, 84));
                var g = NewRT("Glow", b.root); Place(g, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620 + 56, 84 + 56));
                b.glow = AddImage(g, Spr("ui_btn_glow"), true); b.glow.color = new Color(1, 1, 1, 0);
                var f = NewRT("Frame", b.root); Stretch(f); b.frame = AddImage(f, Spr("ui_btn_normal"), true);
                var ic = NewRT("Icon", b.root); Place(ic, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(66, 66));
                b.icon = AddImage(ic, Spr(icons[i]), false, true);
                var lb = NewRT("Label", b.root); Place(lb, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(-170, 0));
                b.label = AddText(lb, MainMenuTexts.Labels[i], 40, Color.white, TextAnchor.MiddleLeft);
                var ar = NewRT("Arrow", b.root); Place(ar, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(-18, 0), new Vector2(64, 64));
                b.arrow = AddImage(ar, Spr("ui_arrow"), false, true); b.arrow.color = new Color(1, 1, 1, 0);
                view.buttons[i] = b;
            }

            // ---- Panel inferior: pestaña con nombre + texto + ayuda de botones
            view.panel = NewRT("InfoPanel", root);
            Place(view.panel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(-80, 176));
            AddImage(view.panel, Spr("ui_panel"), true);
            var body = NewRT("Body", view.panel); Stretch(body); body.offsetMin = new Vector2(72, 22); body.offsetMax = new Vector2(-600, -34);
            view.panelBody = AddText(body, "", 38, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            view.tab = NewRT("NameTab", view.panel); Place(view.tab, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(56, -2), new Vector2(250, 62));
            AddImage(view.tab, Spr("ui_tab"), true);
            var sp = NewRT("Speaker", view.tab); Stretch(sp); view.panelSpeaker = AddText(sp, MainMenuTexts.PanelSpeaker, 34, Color.white, TextAnchor.MiddleCenter);
            MakeHelp(view.panel, "Help_A", "ui_badge_a", MainMenuTexts.HelpConfirm, -340);
            MakeHelp(view.panel, "Help_B", "ui_badge_b", MainMenuTexts.HelpBack, -70);

            // ---- Ventana modal (opciones / créditos / confirmación)
            var modalRoot = NewRT("Modal", root); Stretch(modalRoot);
            view.modal = modalRoot.gameObject.AddComponent<CanvasGroup>();
            var dim = NewRT("Dim", modalRoot); Stretch(dim); var dimImg = dim.gameObject.AddComponent<Image>(); dimImg.color = new Color(0.01f, 0.03f, 0.12f, 0.72f); dimImg.raycastTarget = false;
            view.modalPanel = NewRT("ModalPanel", modalRoot);
            Place(view.modalPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1060, 700));
            AddImage(view.modalPanel, Spr("ui_panel"), true);
            var mt = NewRT("Title", view.modalPanel); Place(mt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(0, 70));
            view.modalTitle = AddText(mt, "", 52, Gold, TextAnchor.MiddleCenter);
            var mb = NewRT("Body", view.modalPanel); Place(mb, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(-150, 120));
            view.modalBody = AddText(mb, "", 34, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            view.modalRows = new MenuRowView[8];
            for (int i = 0; i < view.modalRows.Length; i++)
            {
                var rw = new MenuRowView();
                rw.root = NewRT("Row_" + i, view.modalPanel);
                Place(rw.root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150 - i * 88), new Vector2(900, 76));
                var rf = NewRT("Frame", rw.root); Stretch(rf); rw.frame = AddImage(rf, Spr("ui_btn_normal"), true);
                var l = NewRT("Label", rw.root); Place(l, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-160, 0), new Vector2(-440, 0));
                rw.label = AddText(l, "", 34, Color.white, TextAnchor.MiddleLeft);
                var v = NewRT("Value", rw.root); Place(v, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(320, 0), new Vector2(-660, 0));
                rw.value = AddText(v, "", 34, Gold, TextAnchor.MiddleCenter);
                view.modalRows[i] = rw;
            }

            // ---- Fundido a negro (entrada / salida)
            var fadeRt = NewRT("Fade", root); Stretch(fadeRt);
            var fi = fadeRt.gameObject.AddComponent<Image>(); fi.color = Color.black; fi.raycastTarget = false;
            view.fade = fadeRt.gameObject.AddComponent<CanvasGroup>(); view.fade.alpha = 1f;
            view.modal.alpha = 0f;
            return view;
        }

        private static void MakeHelp(RectTransform panel, string name, string badge, string text, float xFromRight)
        {
            var g = NewRT(name, panel);
            Place(g, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(xFromRight, 28), new Vector2(240, 56));
            var b = NewRT("Badge", g); Place(b, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(56, 56)); AddImage(b, Spr(badge), false, true);
            var t = NewRT("Text", g); Place(t, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(68, 0), new Vector2(-68, 0));
            AddText(t, text, 30, Color.white, TextAnchor.MiddleLeft);
        }
    }
}
