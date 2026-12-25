using Game.UI;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>A jagged bolt with branches. It jumps to a new shape a few times, then fades.</summary>
    public class Lightning : MonoBehaviour
    {
        const int Points = 14;

        [Tooltip("The first is the bolt, the rest are its branches.")]
        [SerializeField] LineRenderer[] lines;
        [SerializeField] Light flash;
        [SerializeField, Min(0.05f)] float duration = 0.28f;
        [Tooltip("How far it strays sideways, as a part of its length.")]
        [SerializeField, Range(0f, 0.5f)] float jaggedness = 0.09f;

        readonly Vector3[] path = new Vector3[Points];
        Vector3 from, to;
        float[] widths;
        float age = float.PositiveInfinity, nextShape, brightness;

        void Awake()
        {
            widths = new float[lines.Length];
            for (int i = 0; i < lines.Length; i++) widths[i] = lines[i].widthMultiplier;
            brightness = flash.intensity;
            Fade(0f);
        }

        public void Strike(Vector3 start, Vector3 end)
        {
            from = start;
            to = end;
            age = nextShape = 0f;
            flash.transform.position = Vector3.Lerp(end, start, 0.35f);
        }

        void Update()
        {
            if (age > duration) return;
            age += Time.deltaTime;
            if (age >= nextShape)
            {
                nextShape += 0.06f;
                Reshape();
            }
            Fade(Mathf.Clamp01(1f - age / duration));
        }

        void Reshape()
        {
            Draw(lines[0], from, to, jaggedness);
            for (int i = 1; i < lines.Length; i++)
            {
                Vector3 start = lines[0].GetPosition(Random.Range(3, Points - 4));
                Vector3 end = Vector3.Lerp(start, to, Random.Range(0.3f, 0.7f)) + Random.insideUnitSphere * 0.9f;
                Draw(lines[i], start, end, jaggedness * 1.6f);
            }
        }

        void Draw(LineRenderer line, Vector3 start, Vector3 end, float stray)
        {
            float size = Vector3.Distance(start, end) * stray;
            for (int i = 0; i < Points; i++)
            {
                float along = i / (Points - 1f);
                float loose = i == 0 || i == Points - 1 ? 0f : 1f;
                path[i] = Vector3.Lerp(start, end, along) + Random.insideUnitSphere * (size * loose);
            }
            line.positionCount = Points;
            line.SetPositions(path);
        }

        void Fade(float amount)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].enabled = amount > 0f;
                lines[i].widthMultiplier = widths[i] * amount;
            }
            flash.enabled = amount > 0f;
            flash.intensity = brightness * amount * ComfortSettings.FlashStrength;
        }
    }
}
