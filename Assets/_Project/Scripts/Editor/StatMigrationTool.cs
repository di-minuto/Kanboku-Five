using UnityEditor;
using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.EditorTools
{
    /// <summary>
    /// Convierte los PlayerData antiguos (12 estadísticas) a las 8 estadísticas nuevas y guarda los assets.
    /// No es obligatorio: mientras un asset no esté migrado, PlayerData lo convierte al vuelo con la misma fórmula.
    /// </summary>
    public static class StatMigrationTool
    {
        [MenuItem("Kanboku Five/Estadísticas/Migrar jugadores a 8 estadísticas")]
        public static void MigrateAll()
        {
            int done = 0, total = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:PlayerData"))
            {
                var p = AssetDatabase.LoadAssetAtPath<PlayerData>(AssetDatabase.GUIDToAssetPath(guid));
                if (p == null) continue;
                total++;
                if (p.MigrateToEightStats()) { EditorUtility.SetDirty(p); done++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Estadísticas] {done} de {total} jugadores migrados a las 8 estadísticas (Tiro, Control, Defensa, Rapidez, Físico, Aguante, Valor, Suerte).");
        }

        [MenuItem("Kanboku Five/Estadísticas/Mostrar fórmulas en la consola")]
        public static void DumpFormulas()
        {
            var s = PlayerStats.Uniform(50f);
            Debug.Log($"[Estadísticas] Con todas las stats a 50: Dribble {StatFormulas.DribblePower(s)}, Robo {StatFormulas.StealPower(s)}, Tapón {StatFormulas.BlockPower(s)}, Duelo físico {StatFormulas.PhysicalDuel(s)}, Balón suelto {StatFormulas.LooseBallRace(s)}, Rebote {StatFormulas.ReboundPower(s)}. Pesos en StatFormulas.cs.");
        }
    }
}
