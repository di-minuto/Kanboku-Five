#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;
using System.Collections.Generic;

namespace HoopQuest.EditorTools
{
    public static class ElementRulesMenu
    {
        [MenuItem("Kanboku Five/Crear reglas de elementos (Resources/ElementRules)")]
        public static void Create()
        {
            const string dir = "Assets/Resources";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Resources");
            const string path = dir + "/ElementRules.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ElementRules>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<ElementRules>();
                AssetDatabase.CreateAsset(existing, path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
        }

        [MenuItem("Kanboku Five/Repartir elementos (añade Frost y Eclipse a los datos existentes)")]
        public static void Redistribute()
        {
            int changed = 0;
            changed += Redistribute<PlayerData>(d => d.element, (d, e) => d.element = e);
            changed += Redistribute<TechniqueData>(d => d.element, (d, e) => d.element = e);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Elementos] Reasignados {changed} assets (la mitad de Volt -> Frost y la mitad de Gaia -> Eclipse).");
        }

        private static int Redistribute<T>(System.Func<T, Element> get, System.Action<T, Element> set) where T : ScriptableObject
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            var paths = new List<string>();
            foreach (var g in guids) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            paths.Sort();
            int volt = 0, gaia = 0, n = 0;
            foreach (var path in paths)
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(path);
                if (a == null) continue;
                var e = get(a);
                if (e == Element.Lightning && (volt++ % 2 == 1)) { set(a, Element.Ice); EditorUtility.SetDirty(a); n++; }
                else if (e == Element.Earth && (gaia++ % 2 == 1)) { set(a, Element.Dark); EditorUtility.SetDirty(a); n++; }
            }
            return n;
        }
    }
}
#endif