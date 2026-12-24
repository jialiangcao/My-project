using System.Collections;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>What a shot looks like: a muzzle flash, a streak to where it landed, and a spark there.</summary>
    public class ShotEffects : MonoBehaviour
    {
        [SerializeField] Transform muzzle;
        [SerializeField] GameObject flash;
        [SerializeField] LineRenderer tracer;
        [SerializeField] Transform spark;
        [SerializeField, Min(0.01f)] float duration = 0.05f;

        Coroutine playing;

        void Awake()
        {
            // Free these from the gun, so they stay put in the world while the player moves.
            tracer.transform.SetParent(null);
            spark.SetParent(null);
            Hide();
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (tracer != null) Destroy(tracer.gameObject);
            if (spark != null) Destroy(spark.gameObject);
        }

        public void Play(Vector3 end, bool hitSomething)
        {
            if (!isActiveAndEnabled) return;
            if (playing != null) StopCoroutine(playing);
            playing = StartCoroutine(Show(end, hitSomething));
        }

        IEnumerator Show(Vector3 end, bool hitSomething)
        {
            flash.SetActive(true);
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            spark.position = end;
            spark.gameObject.SetActive(hitSomething);
            yield return new WaitForSeconds(duration);
            Hide();
        }

        void Hide()
        {
            if (flash != null) flash.SetActive(false);
            if (tracer != null) tracer.enabled = false;
            if (spark != null) spark.gameObject.SetActive(false);
        }
    }
}
