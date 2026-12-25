using Game.Sounds;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>A real chain: it shoots out with a hook on the end, pulls tight, and rattles while it drags you.</summary>
    public class ChainLinks : MonoBehaviour
    {
        const float Spacing = 0.17f;

        [Tooltip("One link, about Spacing long. Copied as often as needed.")]
        [SerializeField] GameObject link;
        [SerializeField] Transform hook;
        [SerializeField, Min(1)] int most = 160;
        [Tooltip("Metres per second when it shoots out.")]
        [SerializeField, Min(1f)] float shootSpeed = 90f;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] SoundCue shootSound;
        [Tooltip("Heard while it drags you.")]
        [SerializeField] SoundCue pullSound;

        Transform[] links;
        Transform target;
        SoundVoice pulling;
        float reach;

        void Awake()
        {
            links = new Transform[most];
            for (int i = 0; i < most; i++)
            {
                links[i] = Instantiate(link, transform).transform;
                links[i].gameObject.SetActive(false);
            }
            link.SetActive(false);
            hook.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (pulling != null) pulling.Stop();
        }

        /// <summary>Null puts it away.</summary>
        public void Show(Transform pulledTo)
        {
            if (pulledTo == target) return;
            target = pulledTo;
            reach = 0f;
            hook.gameObject.SetActive(target != null);
            if (pulling != null) pulling.Stop();
            pulling = target != null ? pullSound.Hold(transform) : null;
            if (target != null)
            {
                sparks.Play();
                shootSound.PlayOn(transform);
            }
            else
            {
                sparks.Stop();
                foreach (Transform part in links) part.gameObject.SetActive(false);
            }
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 start = transform.position;
            Vector3 toEnd = target.position + Vector3.up * 1.25f - start;
            float length = toEnd.magnitude;
            Vector3 direction = toEnd / Mathf.Max(length, 0.01f);
            reach = Mathf.Min(reach + shootSpeed * Time.deltaTime, length);
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;

            int count = Mathf.Min(most, Mathf.CeilToInt(reach / Spacing));
            Vector3 previous = Point(0f);
            for (int i = 0; i < most; i++)
            {
                bool used = i < count;
                if (links[i].gameObject.activeSelf != used) links[i].gameObject.SetActive(used);
                if (!used) continue;
                Vector3 next = Point((i + 1) * Spacing);
                // Every other link is turned a quarter, as in a real chain.
                links[i].SetPositionAndRotation((previous + next) * 0.5f, Quaternion.LookRotation(next - previous, Vector3.up)
                                                                         * Quaternion.Euler(0f, 0f, i % 2 * 90f));
                previous = next;
            }
            hook.SetPositionAndRotation(previous, Quaternion.LookRotation(direction, Vector3.up));

            Vector3 Point(float along)
            {
                float middle = Mathf.Sin(Mathf.Clamp01(along / Mathf.Max(length, 0.01f)) * Mathf.PI);
                float rattle = Mathf.Sin(along * 5f - Time.time * 42f) * 0.045f;
                return start + direction * along + (side * rattle + Vector3.down * 0.05f) * middle;
            }
        }
    }
}
