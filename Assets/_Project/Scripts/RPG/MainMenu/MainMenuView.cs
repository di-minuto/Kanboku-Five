using System;
using UnityEngine;
using UnityEngine.UI;

namespace HoopQuest.Core
{
    [Serializable]
    public class MenuButtonView
    {
        public RectTransform root;
        public Image frame, glow, icon, arrow;
        public Text label;
    }

    [Serializable]
    public class MenuRowView
    {
        public RectTransform root;
        public Image frame;
        public Text label, value;
    }

    /// <summary>Referencias a la jerarquía uGUI del menú principal (la rellena MainMenuBuilder; también sirve si se "hornea" en la escena).</summary>
    public class MainMenuView : MonoBehaviour
    {
        public Canvas canvas;
        public CanvasGroup fade;
        public RectTransform background, characters, ryu, raiki, logo, buttonColumn, panel, tab;
        public MenuButtonView[] buttons;
        public Text panelSpeaker, panelBody;
        // ventana modal (opciones, créditos, confirmación)
        public CanvasGroup modal;
        public RectTransform modalPanel;
        public Text modalTitle, modalBody;
        public MenuRowView[] modalRows;
    }
}
