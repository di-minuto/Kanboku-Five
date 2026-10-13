using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>Asigna Sorting Layers solo si existen (así nada falla si aún no has ejecutado el paso 3).</summary>
    public static class SortingUtil
    {
        public static void Apply(SpriteRenderer sr, string layerName, int order)
        {
            if (LayerExists(layerName)) sr.sortingLayerName = layerName;
            sr.sortingOrder = order;
        }

        public static void Apply(Renderer r, string layerName, int order)
        {
            if (LayerExists(layerName)) r.sortingLayerName = layerName;
            r.sortingOrder = order;
        }

        public static bool LayerExists(string layerName)
        {
            foreach (var l in SortingLayer.layers)
                if (l.name == layerName) return true;
            return false;
        }
    }
}
