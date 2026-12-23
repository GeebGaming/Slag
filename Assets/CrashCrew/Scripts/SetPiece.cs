using UnityEngine;

namespace CrashCrew
{
    /// <summary>Put this on the root of a hand-made set piece prefab and save the prefab in Assets/CrashCrew/Resources/SetPieces.
    /// Generated arenas then drop it onto the board in place of a built-in module, flatten the hills under it and blend the edges.
    /// Build it around the root's position (that's the centre of the footprint, at ground level). Any child whose name starts with
    /// "Pickup" becomes a pickup spot ("PickupHealth", "PickupTurbo", anything else = a weapon).</summary>
    public class SetPiece : MonoBehaviour
    {
        [Header("Which map types it shows up in")]
        public bool salvageYard = true; public bool pier13 = true; public bool downtown = true;
        [Tooltip("How often it's picked compared to the other set pieces. 0 = never.")] [Range(0, 10)] public float weight = 1;
        [Header("Footprint")]
        [Tooltip("Radius in metres of the ground flattened under it (yellow circle).")] public float radius = 14;
        [Tooltip("Metres over which the flat pad blends back into the hills (cyan circle).")] public float blend = 10;
        [Tooltip("Turn it to a random 90 degree angle each time.")] public bool spin = true;

        public bool ForMap(int id) { return id == 0 ? salvageYard : id == 1 ? pier13 : id == 2 && downtown; }

        void OnDrawGizmos()
        {
            void Ring(float r, Color c) { Gizmos.color = c; Vector3 last = transform.position + new Vector3(r, .1f, 0); for (int i = 1; i <= 48; i++) { float a = i / 48f * Mathf.PI * 2; var p = transform.position + new Vector3(Mathf.Cos(a) * r, .1f, Mathf.Sin(a) * r); Gizmos.DrawLine(last, p); last = p; } }
            Ring(radius, new Color(1, .85f, .2f)); Ring(radius + blend, new Color(.3f, .9f, 1, .6f));
        }
    }
}
