using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>
    /// Acción encadenada a un duelo: se prepara ANTES de saber el resultado.
    /// Si el atacante gana el duelo se llama a Execute (sin más clics); si pierde o empata, a Cancel.
    /// Para añadir otras acciones (tiro, desmarque, técnica...) basta con implementar esta interfaz y registrarla con DuelSystem.Prepare.
    /// </summary>
    public interface IPostDuelAction
    {
        string Label { get; }
        /// <summary>Texto del aviso si la acción se cancela (perdiste o empataste el duelo).</summary>
        string CancelText { get; }
        /// <summary>Punto del campo que representa la acción (para dibujar la línea / marca), si lo tiene.</summary>
        bool TryGetDestination(out Vector2 position);
        /// <summary>Ejecuta la acción con el jugador que ganó el duelo. Devuelve true si se pudo hacer.</summary>
        bool Execute(PlayerController actor);
        /// <summary>Descarta la acción (limpia marcas, etc.).</summary>
        void Cancel();
    }

    /// <summary>Pase preparado: a un compañero concreto o a un punto del campo (pase al espacio). Muestra la marca en el suelo.</summary>
    public class PostDuelPass : IPostDuelAction
    {
        private readonly PassSystem pass;
        private readonly PlayerController mate;
        private readonly Vector2 point;
        private PassMarker marker;

        public PlayerController Mate => mate;
        public Vector2 Point => point;

        public PostDuelPass(PassSystem pass, PlayerController mate, Vector2 point)
        {
            this.pass = pass; this.mate = mate; this.point = point;
            marker = PassMarker.Create(mate != null ? mate.Position : point, mate != null ? mate.transform : null, 600f);
        }

        public string CancelText => "Pase cancelado";
        public string Label => mate != null ? $"PASE PREPARADO  →  {mate.Data.displayName}" : "PASE PREPARADO  →  al espacio";

        public bool TryGetDestination(out Vector2 position)
        {
            position = mate != null ? mate.Position : point;
            return true;
        }

        public bool Execute(PlayerController actor)
        {
            Cancel();
            if (pass == null || actor == null) return false;
            return mate != null ? pass.TryPass(actor, mate) : pass.TryPassToPoint(actor, point);
        }

        public void Cancel()
        {
            if (marker != null) { marker.Remove(); marker = null; }
        }
    }
}
