using System;
using UnityEngine;
using UnityEngine.UI;
using HoopQuest.Data;

namespace HoopQuest.Core
{
    /// <summary>
    /// Menú principal (uGUI): Nueva partida, Continuar, Opciones, Créditos y Salir.
    /// Hereda la lógica anterior (guardado, prólogo, partido rápido, dificultad) y le añade navegación por teclado / ratón / mando,
    /// panel de descripción inferior y animaciones. La jerarquía la crea MainMenuBuilder (o viene guardada en la escena como MainMenuView).
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        // Música del menú: AudioManager.OnGameState(MainMenu) → PlayMusic(MusicMenu). Para usar una pista definitiva cambia ese caso allí.
        private enum Mode { Main, Options, Credits, Confirm }

        private class Row
        {
            public string label; public Func<string> value; public Action<int> adjust; public Action confirm;
        }

        private MainMenuView view;
        private Mode mode = Mode.Main;
        private int index;
        private float t;                        // tiempo desde que entró el menú
        private float[] sel, shiftX, pulse;     // animación suavizada por botón
        private Sprite spNormal, spSelected, spDisabled;
        private Vector2 lastMouse;
        private int lastShownIndex = -1;
        private float bodyT = 1f;
        private float modalAlpha;
        private Row[] rows = new Row[0];
        private int rowIndex;
        private bool leaving; private float leaveT; private Action leaveAction;

        // La intro antigua habla de "llegar a Japón"; hasta el arco de Japón, Nueva partida empieza por el prólogo en casa.
        private const bool ShowLegacyIntro = false;
        private int introPage = -1;   // -1 = menú; 0..n = páginas de la introducción antigua (IMGUI)

        private bool HasSave => RpgState.HasSave;
        private bool Enabled(int i) { return i != 1 || HasSave; }

        // ------------------------------------------------------------ ciclo de vida
        private void Awake()
        {
            view = GetComponentInChildren<MainMenuView>(true);
            if (view == null) view = MainMenuBuilder.Build(transform);
            spNormal = MainMenuBuilder.Spr("ui_btn_normal"); spSelected = MainMenuBuilder.Spr("ui_btn_selected"); spDisabled = MainMenuBuilder.Spr("ui_btn_disabled");
            int n = view.buttons.Length;
            sel = new float[n]; shiftX = new float[n]; pulse = new float[n];
            index = HasSave ? 1 : 0;
            view.fade.alpha = 1f; view.modal.alpha = 0f; view.modal.gameObject.SetActive(false);
            lastMouse = InputHelper.MouseScreen;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            if (introPage >= 0) { view.canvas.enabled = false; return; }
            view.canvas.enabled = true;

            if (leaving)
            {
                leaveT += dt;
                view.fade.alpha = Mathf.Clamp01(leaveT / 0.35f);
                if (leaveT >= 0.38f && leaveAction != null) { var a = leaveAction; leaveAction = null; a(); }
            }
            else
            {
                view.fade.alpha = Mathf.Clamp01(1f - t / 0.6f);
                if (t > 0.5f) HandleInput();
            }
            Animate(dt);
        }

        // ------------------------------------------------------------ entrada
        private void HandleInput()
        {
            if (mode == Mode.Main) MainInput(); else ModalInput();
        }

        private bool MouseMoved()
        {
            var m = InputHelper.MouseScreen;
            bool moved = (m - lastMouse).sqrMagnitude > 4f;
            lastMouse = m;
            return moved;
        }

        private int Hover(RectTransform[] rects, int count)
        {
            var m = InputHelper.MouseScreen;
            for (int i = 0; i < count; i++)
                if (rects[i] != null && rects[i].gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rects[i], m, null)) return i;
            return -1;
        }

        private void MainInput()
        {
            int dir = InputHelper.NavVertical;
            if (dir != 0) MoveSelection(dir);
            bool moved = MouseMoved();
            var rects = new RectTransform[view.buttons.Length];
            for (int i = 0; i < rects.Length; i++) rects[i] = view.buttons[i].root;
            int hov = Hover(rects, rects.Length);
            if (hov >= 0 && moved && hov != index && Enabled(hov)) { index = hov; Sfx.Play("ui_select", 0.4f, 0.02f); }
            bool click = InputHelper.LeftDown && hov >= 0;
            if (click && Enabled(hov)) { index = hov; Activate(); return; }
            if (click && !Enabled(hov)) { Sfx.Cancel(); return; }
            if (InputHelper.NavConfirm) Activate();
        }

        private void MoveSelection(int dir)
        {
            int n = view.buttons.Length;
            for (int k = 0; k < n; k++)
            {
                index = (index + dir + n) % n;
                if (Enabled(index)) break;
            }
            Sfx.Play("ui_select", 0.5f, 0.02f);
        }

        private void ModalInput()
        {
            if (rows.Length > 0)
            {
                int dir = InputHelper.NavVertical;
                if (dir != 0) { rowIndex = (rowIndex + dir + rows.Length) % rows.Length; Sfx.Play("ui_select", 0.5f, 0.02f); }
                int h = InputHelper.NavHorizontal;
                if (h != 0 && rows[rowIndex].adjust != null) { rows[rowIndex].adjust(h); Sfx.Play("ui_select", 0.5f, 0.04f); }
                bool moved = MouseMoved();
                var rects = new RectTransform[rows.Length];
                for (int i = 0; i < rects.Length; i++) rects[i] = view.modalRows[i].root;
                int hov = Hover(rects, rects.Length);
                if (hov >= 0 && moved && hov != rowIndex) { rowIndex = hov; Sfx.Play("ui_select", 0.4f, 0.02f); }
                bool click = InputHelper.LeftDown && hov >= 0;
                if (click) rowIndex = hov;
                if (click || InputHelper.NavConfirm) RowActivate();
            }
            else if (InputHelper.NavConfirm || InputHelper.LeftDown) CloseModal();
            if (InputHelper.NavCancel) CloseModal();
        }

        private void RowActivate()
        {
            var r = rows[rowIndex];
            if (r.confirm != null) { Sfx.Select(); r.confirm(); }
            else if (r.adjust != null) { r.adjust(1); Sfx.Select(); }
        }

        // ------------------------------------------------------------ acciones
        private void Activate()
        {
            switch (index)
            {
                case 0:
                    if (HasSave) { Sfx.Select(); OpenConfirm(); }
                    else { Sfx.Select(); StartNewGame(); }
                    break;
                case 1:
                    if (!HasSave) { Sfx.Cancel(); break; }
                    Sfx.Select();
                    Leave(() => { RpgState.Load(); GameManager.Instance.GoTo(RpgState.PrologueActive ? GameState.Prologue : GameState.Overworld); });
                    break;
                case 2: Sfx.Select(); OpenOptions(); break;
                case 3: Sfx.Select(); OpenCredits(); break;
                case 4:
                    Sfx.Select();
                    Leave(() =>
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    });
                    break;
            }
        }

        private void Leave(Action a) { leaving = true; leaveT = 0f; leaveAction = a; }

        private void StartNewGame()
        {
            if (ShowLegacyIntro) { RpgState.DeleteSave(); RpgState.NewGame(); introPage = 0; return; }
            Leave(() => { RpgState.DeleteSave(); RpgState.NewGame(); RpgState.BeginPrologue(); GameManager.Instance.GoTo(GameState.Prologue); });
        }

        private void QuickMatch()
        {
            var db = GameDatabase.Instance;
            if (db == null) return;
            var cfg = new MatchConfig
            {
                homeTeam = db.Team("aurora_high"),
                awayTeam = db.Team("bulwark_tech"),
                difficulty = GameManager.Instance.Difficulty,
                title = "Partido rápido",
                quarters = 2,
                quarterSeconds = 40f,
                fromCampaign = false
            };
            Leave(() => GameManager.Instance.StartMatch(cfg));
        }

        // ------------------------------------------------------------ ventana modal
        private void OpenConfirm()
        {
            rows = new[]
            {
                new Row { label = MainMenuTexts.ConfirmYes, confirm = () => { CloseModal(false); StartNewGame(); } },
                new Row { label = MainMenuTexts.ConfirmNo, confirm = () => CloseModal() }
            };
            rowIndex = 1;
            ShowModal(Mode.Confirm, MainMenuTexts.ConfirmTitle, MainMenuTexts.ConfirmBody);
        }

        private void OpenCredits()
        {
            rows = new Row[0];
            ShowModal(Mode.Credits, MainMenuTexts.CreditsTitle, MainMenuTexts.CreditsBody);
        }

        private void OpenOptions()
        {
            var am = AudioManager.Instance;
            var gm = GameManager.Instance;
            rows = new[]
            {
                new Row { label = MainMenuTexts.OptMusic, value = () => Mathf.RoundToInt((am != null ? am.MusicVolume : 0f) * 100) + "%",
                          adjust = d => { if (am != null) am.MusicVolume = Mathf.Clamp01(Mathf.Round((am.MusicVolume + d * 0.1f) * 10f) / 10f); } },
                new Row { label = MainMenuTexts.OptSfx, value = () => Mathf.RoundToInt((am != null ? am.SfxVolume : 0f) * 100) + "%",
                          adjust = d => { if (am != null) { am.SfxVolume = Mathf.Clamp01(Mathf.Round((am.SfxVolume + d * 0.1f) * 10f) / 10f); Sfx.Select(); } } },
                new Row { label = MainMenuTexts.OptTextSpeed, value = () => DialogueSettings.Label(DialogueSettings.TextSpeed),
                          adjust = d => DialogueSettings.TextSpeed = (DialogueTextSpeed)(((int)DialogueSettings.TextSpeed + d + 4) % 4) },
                new Row { label = MainMenuTexts.OptTextSfx, value = () => DialogueSettings.TextSfx ? "Sí" : "No",
                          adjust = d => DialogueSettings.TextSfx = !DialogueSettings.TextSfx },
                new Row { label = MainMenuTexts.OptDifficulty, value = () => MainMenuTexts.DifficultyNames[(int)(gm != null ? gm.Difficulty : Difficulty.Normal)],
                          adjust = d => { if (gm != null) gm.Difficulty = (Difficulty)(((int)gm.Difficulty + d + 3) % 3); } },
                new Row { label = MainMenuTexts.OptQuickMatch, value = () => "Jugar", confirm = QuickMatch },
                new Row { label = MainMenuTexts.OptBack, confirm = () => CloseModal() }
            };
            rowIndex = 0;
            ShowModal(Mode.Options, MainMenuTexts.OptionsTitle, "");
        }

        private void ShowModal(Mode m, string title, string body)
        {
            mode = m;
            view.modal.gameObject.SetActive(true);
            view.modalTitle.text = title;
            view.modalBody.text = body;
            bool hasBody = !string.IsNullOrEmpty(body);
            float bodyH = hasBody ? (m == Mode.Credits ? 380f : 130f) : 0f;
            var br = view.modalBody.rectTransform; br.sizeDelta = new Vector2(-150, Mathf.Max(bodyH, 10f));
            float rowsTop = 120f + bodyH;
            for (int i = 0; i < view.modalRows.Length; i++)
            {
                var rv = view.modalRows[i];
                bool on = i < rows.Length;
                rv.root.gameObject.SetActive(on);
                if (on) rv.root.anchoredPosition = new Vector2(0, -rowsTop - 10f - i * 88f);
            }
            float h = rowsTop + 40f + rows.Length * 88f + (rows.Length == 0 ? 60f : 0f);
            view.modalPanel.sizeDelta = new Vector2(1060, Mathf.Max(h, 300f));
            if (m == Mode.Credits) view.modalBody.alignment = TextAnchor.UpperCenter; else view.modalBody.alignment = TextAnchor.UpperCenter;
            modalAlpha = 0f;
            Sfx.Play("ui_select", 0.5f, 0.02f);
        }

        private void CloseModal(bool sound = true)
        {
            if (mode == Mode.Main) return;
            mode = Mode.Main;
            if (sound) Sfx.Cancel();
        }

        // ------------------------------------------------------------ animación
        private static float EaseOutBack(float x)
        {
            x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
        private static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        private void Animate(float dt)
        {
            float k = 1f - Mathf.Exp(-16f * dt);

            // fondo: zoom lentísimo; personajes: entrada desde la derecha + respiración
            float zoom = 1f + 0.045f * (0.5f - 0.5f * Mathf.Cos(t * 0.22f));
            view.background.GetChild(0).localScale = new Vector3(zoom, zoom, 1f);
            float cin = EaseOut((t - 0.15f) / 0.9f);
            var cg = view.ryu.GetComponent<Image>();
            view.ryu.anchoredPosition = new Vector2(-520 + (1 - cin) * 220, -30 + Mathf.Sin(t * 1.6f) * 7f);
            view.raiki.anchoredPosition = new Vector2(-250 + (1 - cin) * 300, -10 + Mathf.Sin(t * 1.3f + 1.5f) * 6f);
            cg.color = new Color(1, 1, 1, cin);
            var rk = view.raiki.GetComponent<Image>(); rk.color = new Color(0.82f, 0.84f, 0.95f, cin);

            // logo: cae con rebote y respira
            float lin = EaseOutBack((t - 0.1f) / 0.75f);
            view.logo.anchoredPosition = new Vector2(46, -26 + (1f - lin) * 330f);
            float lp = 1f + 0.012f * Mathf.Sin(t * 2.2f);
            view.logo.localScale = new Vector3(lp, lp, 1f);

            // botones
            for (int i = 0; i < view.buttons.Length; i++)
            {
                var b = view.buttons[i];
                bool en = Enabled(i);
                bool isSel = mode == Mode.Main && i == index && !leaving ? true : (leaving && i == index);
                sel[i] = Mathf.Lerp(sel[i], isSel ? 1f : 0f, k);
                float local = (t - 0.3f - i * 0.09f) / 0.45f;
                float intro = EaseOutBack(local);
                float x = -(1f - Mathf.Clamp01(intro)) * 720f + sel[i] * 28f;
                b.root.anchoredPosition = new Vector2(x, -i * 96f);
                float sc = 1f + sel[i] * 0.045f;
                b.root.localScale = new Vector3(sc, sc, 1f);
                var want = !en ? spDisabled : (isSel ? spSelected : spNormal);
                if (b.frame.sprite != want) b.frame.sprite = want;
                float glowA = sel[i] * (0.6f + 0.25f * Mathf.Sin(t * 4.2f));
                b.glow.color = new Color(1f, 1f, 1f, glowA);
                b.arrow.color = new Color(1f, 1f, 1f, sel[i]);
                b.arrow.rectTransform.anchoredPosition = new Vector2(-18f + Mathf.Sin(t * 7f) * 6f * sel[i], 0f);
                float a = Mathf.Clamp01(local * 1.6f);
                b.label.color = en ? new Color(1f, 1f, 1f, a) : new Color(0.62f, 0.68f, 0.82f, a);
                b.icon.color = en ? new Color(1f, 1f, 1f, a) : new Color(0.5f, 0.55f, 0.7f, a * 0.8f);
            }

            // panel inferior: sube al entrar; texto con pequeño fundido al cambiar de opción
            float pin = EaseOut((t - 0.55f) / 0.5f);
            view.panel.anchoredPosition = new Vector2(0, 34 - (1f - pin) * 260f);
            if (lastShownIndex != index) { lastShownIndex = index; bodyT = 0f; }
            bodyT = Mathf.Min(1f, bodyT + dt / 0.18f);
            string desc = !Enabled(index) ? MainMenuTexts.ContinueDisabled : MainMenuTexts.Descriptions[index];
            if (view.panelBody.text != desc) view.panelBody.text = desc;
            view.panelBody.color = new Color(1, 1, 1, bodyT);
            view.panelBody.rectTransform.anchoredPosition = new Vector2((1f - EaseOut(bodyT)) * 24f, 0);

            // ventana modal
            bool open = mode != Mode.Main;
            modalAlpha = Mathf.MoveTowards(modalAlpha, open ? 1f : 0f, dt * 6f);
            view.modal.alpha = modalAlpha;
            view.modal.gameObject.SetActive(modalAlpha > 0.001f || open);
            float ms = 0.94f + 0.06f * EaseOut(modalAlpha);
            view.modalPanel.localScale = new Vector3(ms, ms, 1f);
            if (open)
                for (int i = 0; i < rows.Length; i++)
                {
                    var rv = view.modalRows[i];
                    bool s = i == rowIndex;
                    rv.frame.sprite = s ? spSelected : spNormal;
                    rv.label.text = rows[i].label;
                    string v = rows[i].value != null ? rows[i].value() : "";
                    if (rows[i].adjust != null && s) v = "◀  " + v + "  ▶";
                    rv.value.text = v;
                }
        }

        // ------------------------------------------------------------ intro antigua (sin uso mientras ShowLegacyIntro = false)
        private void OnGUI()
        {
            if (introPage < 0) return;
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();
            UiKit.Box(new Rect(0, 0, W, H), new Color(0.04f, 0.06f, 0.12f, 1f));
            var box = new Rect(W * 0.18f, H * 0.2f, W * 0.64f, H * 0.55f);
            UiKit.Box(box, UiKit.Panel); UiKit.Outline(box, UiKit.Accent, 3f);
            UiKit.Label(new Rect(box.x + 30, box.y + 20, box.width - 60, box.height - fs * 4f), Story.IntroPages[introPage], Mathf.RoundToInt(fs * 1.1f), Color.white, TextAnchor.UpperLeft, false, true);
            bool last = introPage >= Story.IntroPages.Length - 1;
            if (UiKit.Button(new Rect(box.xMax - fs * 9f, box.yMax - fs * 2.8f, fs * 8f, fs * 2f), last ? "¡A jugar!" : "Siguiente", fs) || InputHelper.InteractDown)
            {
                if (last) { RpgState.Save(); GameManager.Instance.GoTo(GameState.Overworld); }
                else introPage++;
            }
        }
    }
}
