using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>
    /// Reglas de los 6 elementos. Editable desde Unity: crea el asset con el menú
    /// Menú Kanboku Five (identificador interno) > Crear reglas de elementos (Assets/Resources/ElementRules.asset) y cambia el ciclo,
    /// el porcentaje de bonus/penalización, los nombres o los colores. Si no existe el asset se usan los valores por defecto.
    ///
    /// Ciclo por defecto (cada elemento vence al siguiente):
    /// Blaze -> Frost -> Gaia -> Tide -> Volt -> Eclipse -> Blaze
    /// </summary>
    [CreateAssetMenu(menuName = "Kanboku Five/Element Rules", fileName = "ElementRules")]
    public class ElementRules : ScriptableObject
    {
        [Serializable]
        public class Info
        {
            public Element element;
            public string englishName;
            public string spanishName;
            public Color color = Color.white;
            [Tooltip("Letra o símbolo corto para las insignias del juego")] public string badge = "?";
            [Tooltip("Icono del elemento. Si se deja vacío se usa Resources/ElementIcons/element_<nombre>.png")] public Texture2D icon;
        }

        [Header("Ventaja / desventaja (0.20 = +20% / -20% de potencia)")]
        [Range(0f, 0.9f)] public float advantageBonus = 0.20f;

        [Header("Ciclo: cada elemento tiene ventaja sobre el SIGUIENTE de la lista (y el último sobre el primero)")]
        public List<Element> cycle = new List<Element>
        {
            Element.Fire, Element.Ice, Element.Earth, Element.Water, Element.Lightning, Element.Dark
        };

        [Header("Nombres y colores")]
        public List<Info> infos = DefaultInfos();

        public static List<Info> DefaultInfos()
        {
            return new List<Info>
            {
                new Info { element = Element.Fire,      englishName = "Blaze",   spanishName = "Fuego",       color = new Color(1f, 0.42f, 0.2f),   badge = "B" },
                new Info { element = Element.Ice,       englishName = "Frost",   spanishName = "Hielo",       color = new Color(0.6f, 0.9f, 1f),    badge = "F" },
                new Info { element = Element.Lightning, englishName = "Volt",    spanishName = "Rayo",        color = new Color(1f, 0.88f, 0.25f),  badge = "V" },
                new Info { element = Element.Dark,      englishName = "Eclipse", spanishName = "Oscuridad",   color = new Color(0.62f, 0.4f, 0.9f), badge = "E" },
                new Info { element = Element.Water,     englishName = "Tide",    spanishName = "Agua",        color = new Color(0.3f, 0.65f, 1f),   badge = "T" },
                new Info { element = Element.Earth,     englishName = "Gaia",    spanishName = "Naturaleza",  color = new Color(0.45f, 0.85f, 0.4f), badge = "G" },
            };
        }
    }
}
