using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Consulta las reglas de elementos (ElementRules si existe, si no valores por defecto).</summary>
    public static class ElementChart
    {
        private static ElementRules rules;
        private static bool triedLoad;
        private static ElementRules defaults;

        public static ElementRules Rules
        {
            get
            {
                if (!triedLoad) { triedLoad = true; rules = Resources.Load<ElementRules>("ElementRules"); }
                if (rules != null) return rules;
                if (defaults == null) defaults = ScriptableObject.CreateInstance<ElementRules>();
                return defaults;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { rules = null; triedLoad = false; iconCache.Clear(); }

        public static float Advantage => 1f + Rules.advantageBonus;
        public static float Disadvantage => 1f - Rules.advantageBonus;

        /// <summary>Multiplicador que recibe el atacante frente al defensor (1.2 / 0.8 / 1).</summary>
        public static float GetMultiplier(Element attacker, Element defender)
        {
            if (attacker == Element.None || defender == Element.None) return 1f;
            if (Beats(attacker, defender)) return Advantage;
            if (Beats(defender, attacker)) return Disadvantage;
            return 1f;
        }

        /// <summary>true si a tiene ventaja directa sobre b.</summary>
        public static bool Beats(Element a, Element b)
        {
            var c = Rules.cycle;
            if (c == null || c.Count < 2) return false;
            int i = c.IndexOf(a);
            if (i < 0) return false;
            return c[(i + 1) % c.Count] == b;
        }

        private static readonly Dictionary<Element, Texture2D> iconCache = new Dictionary<Element, Texture2D>();

        /// <summary>Icono (hexágono con el símbolo) del elemento, o null si es Neutro / no existe.</summary>
        public static Texture2D Icon(Element e)
        {
            if (e == Element.None) return null;
            if (iconCache.TryGetValue(e, out var t) && t != null) return t;
            var info = Info(e);
            t = info != null ? info.icon : null;
            if (t == null)
            {
                string key;
                switch (e)
                {
                    case Element.Fire: key = "blaze"; break;
                    case Element.Water: key = "tide"; break;
                    case Element.Lightning: key = "volt"; break;
                    case Element.Earth: key = "gaia"; break;
                    case Element.Ice: key = "frost"; break;
                    default: key = "eclipse"; break;
                }
                t = Resources.Load<Texture2D>("ElementIcons/element_" + key);
            }
            if (t != null) { t.filterMode = FilterMode.Point; iconCache[e] = t; }
            return t;
        }

        public static ElementRules.Info Info(Element e)
        {
            foreach (var i in Rules.infos) if (i.element == e) return i;
            return null;
        }
    }
}
