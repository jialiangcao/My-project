using Game.Sounds;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// An effect that lasts a while: it grows in, stays, then shrinks away instead of popping. Call
    /// Show. Particles inside it stop by themselves, and the last ones finish before it switches off.
    /// </summary>
    public class AppearingEffect : MonoBehaviour
    {
        static readonly int Grow = Shader.PropertyToID("_Grow");
        static readonly int Hit = Shader.PropertyToID("_Hit");

        [SerializeField, Min(0.01f)] float appearTime = 0.35f;
        [SerializeField, Min(0.01f)] float vanishTime = 0.3f;
        [Tooltip("Uses the Growing or Energy Shell shader.")]
        [SerializeField] Renderer[] growing;
        [Tooltip("Grow by getting bigger.")]
        [SerializeField] Transform[] scaled;
        [SerializeField] Light glow;
        [Tooltip("Degrees per second.")]
        [SerializeField] float spin;
        [Tooltip("Optional. Played once when it appears, or when it goes.")]
        [SerializeField] OneShotEffect appearBurst, vanishBurst;

        [Header("Sound (all optional)")]
        [SerializeField] SoundCue appearSound;
        [Tooltip("Heard for as long as it lasts.")]
        [SerializeField] SoundCue lastingSound;
        [Tooltip("Heard when Flash is called.")]
        [SerializeField] SoundCue hitSound;

        SoundVoice lasting;
        ParticleSystem[] particles;
        MaterialPropertyBlock block;
        Vector3[] fullSizes;
        float brightness, amount, hit;
        bool wanted, destroyWhenGone;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            particles = GetComponentsInChildren<ParticleSystem>(true);
            fullSizes = new Vector3[scaled.Length];
            for (int i = 0; i < scaled.Length; i++) fullSizes[i] = scaled[i].localScale;
            if (glow != null) brightness = glow.intensity;
        }

        public void Show(bool on)
        {
            if (on == wanted) return;
            wanted = on;
            if (on)
            {
                gameObject.SetActive(true);
                foreach (ParticleSystem system in particles) system.Play(false);
            }
            else
            {
                foreach (ParticleSystem system in particles) system.Stop(false);
            }
            if (on && appearSound != null) appearSound.PlayOn(transform);
            Sustain(on);
            OneShotEffect burst = on ? appearBurst : vanishBurst;
            if (burst != null) burst.Spawn(transform.position, transform.rotation);
            Refresh();
        }

        void Sustain(bool on)
        {
            if (lasting != null) lasting.Stop();
            lasting = on && lastingSound != null ? lastingSound.Hold(transform) : null;
        }

        void OnDestroy() => Sustain(false);

        /// <summary>For something whose owner is about to disappear.</summary>
        public void LetGo()
        {
            transform.SetParent(null, true);
            destroyWhenGone = true;
            Show(false);
        }

        /// <summary>Lights the whole thing up for a moment.</summary>
        public void Flash()
        {
            hit = 1f;
            if (wanted && hitSound != null) hitSound.PlayOn(transform);
        }

        void Update()
        {
            amount = Mathf.MoveTowards(amount, wanted ? 1f : 0f, Time.deltaTime / (wanted ? appearTime : vanishTime));
            hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 4f);
            transform.Rotate(0f, spin * Time.deltaTime, 0f);
            Refresh();

            if (wanted || amount > 0f || HasParticles()) return;
            if (destroyWhenGone) Destroy(gameObject);
            else gameObject.SetActive(false);
        }

        void Refresh()
        {
            float eased = amount * amount * (3f - 2f * amount);
            block.SetFloat(Grow, eased);
            block.SetFloat(Hit, hit);
            foreach (Renderer part in growing)
            {
                part.enabled = amount > 0f;
                part.SetPropertyBlock(block);
            }
            for (int i = 0; i < scaled.Length; i++) scaled[i].localScale = fullSizes[i] * eased;
            if (glow != null) glow.intensity = brightness * eased * (0.85f + 0.15f * Mathf.Sin(Time.time * 9f));
        }

        bool HasParticles()
        {
            foreach (ParticleSystem system in particles)
                if (system.particleCount > 0) return true;
            return false;
        }
    }
}
