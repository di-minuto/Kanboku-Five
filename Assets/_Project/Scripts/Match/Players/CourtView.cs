using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Va en Court/Court_Sprite. Si el SpriteRenderer no tiene sprite, dibuja la cancha provisional.
    /// Cuando tengas la cancha real, asígnala al SpriteRenderer y listo.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CourtView : MonoBehaviour
    {
        private void Awake()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr.sprite == null) sr.sprite = PlaceholderArt.Court();
            SortingUtil.Apply(sr, "Court", 0);
            transform.position = Vector3.zero;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(CourtGeometry.HalfWidth * 2f, CourtGeometry.HalfLength * 2f, 0f));
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(CourtGeometry.AttackHoop(TeamSide.Home), 0.5f);
            Gizmos.DrawWireSphere(CourtGeometry.AttackHoop(TeamSide.Away), 0.5f);
        }
    }
}
