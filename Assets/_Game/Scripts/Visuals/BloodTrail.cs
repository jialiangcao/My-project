using UnityEngine;

namespace Game.Visuals
{
    /// <summary>Leaves drops on the floor for as long as it is switched on.</summary>
    public class BloodTrail : MonoBehaviour
    {
        [SerializeField] Material drop;
        [SerializeField, Min(0.05f)] float seconds = 0.3f;
        [SerializeField, Min(0.01f)] float size = 0.3f;

        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + seconds;
            Vector2 stray = Random.insideUnitCircle * 0.3f;
            var above = transform.position + new Vector3(stray.x, 0.3f, stray.y);
            if (Physics.Raycast(above, Vector3.down, out RaycastHit floor, 4f, 1, QueryTriggerInteraction.Ignore)) // Layer 0: the map.
                SurfaceMark.Place(drop, floor.point, floor.normal, size * Random.Range(0.4f, 1.3f), 8f);
        }
    }
}
