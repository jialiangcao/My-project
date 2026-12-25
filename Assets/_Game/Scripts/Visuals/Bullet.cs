using System;
using Game.Sounds;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// The bullet you see. What was hit was already decided when the trigger was pulled, so this only
    /// flies there and reports when it arrives.
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Metres per second. A real one does 715, which is too fast to see.")]
        [SerializeField, Min(10f)] float speed = 130f;
        [SerializeField] TrailRenderer trail;
        [Tooltip("Shown when an ability is loaded into the shot.")]
        [SerializeField] ParticleSystem magic;
        [SerializeField] Light magicLight;

        [Tooltip("Heard when one flies past your head.")]
        [SerializeField] SoundCue passSound;
        [Tooltip("Metres.")]
        [SerializeField, Min(0f)] float passDistance = 2.5f;

        Vector3 target;
        Action arrived;
        bool canPass;

        public void Fly(Vector3 end, Color? ability, Action onArrival)
        {
            target = end;
            arrived = onArrival;
            // Not for your own shots, which start right next to you.
            canPass = SoundVoice.Ears is Vector3 ears && Vector3.Distance(ears, transform.position) > passDistance * 1.5f;
            if ((end - transform.position).sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(end - transform.position);

            magic.gameObject.SetActive(ability != null);
            magicLight.enabled = ability != null;
            if (ability is not Color color) return;
            ParticleSystem.MainModule main = magic.main;
            main.startColor = color;
            magicLight.color = color;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color * 4f);
            trail.SetPropertyBlock(block);
            trail.widthMultiplier *= 4f;
            trail.time *= 4f;
        }

        void Update()
        {
            Vector3 before = transform.position;
            transform.position = Vector3.MoveTowards(before, target, speed * Time.deltaTime);
            if (canPass) ListenForPass(before);
            if (transform.position != target) return;

            arrived?.Invoke();
            // Let the trail and sparks finish.
            trail.transform.SetParent(null);
            trail.autodestruct = true;
            magic.transform.SetParent(null);
            magic.Stop();
            Destroy(magic.gameObject, 1f);
            Destroy(gameObject);
        }

        /// <summary>It covers metres in one frame, so look for the closest point along the way.</summary>
        void ListenForPass(Vector3 before)
        {
            if (SoundVoice.Ears is not Vector3 ears) return;
            Vector3 step = transform.position - before;
            float along = Vector3.Dot(ears - before, step) / Mathf.Max(step.sqrMagnitude, 0.0001f);
            if (along > 1f && transform.position != target) return; // Still coming closer.
            canPass = false;
            Vector3 closest = before + step * Mathf.Clamp01(along);
            if (Vector3.Distance(closest, ears) < passDistance) passSound.Play(closest);
        }
    }
}
