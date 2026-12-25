using System.Collections.Generic;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>A flat picture on a wall or floor, such as a bullet hole. Fades away. The oldest go first.</summary>
    public class SurfaceMark : MonoBehaviour
    {
        const int Most = 80;
        const float FadeTime = 2f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly LinkedList<SurfaceMark> marks = new();
        static Mesh quad;

        MeshRenderer shown;
        MaterialPropertyBlock block;
        Color color;
        float secondsLeft;

        public static void Place(Material material, Vector3 position, Vector3 normal, float size, float seconds)
        {
            var mark = new GameObject("Mark").AddComponent<SurfaceMark>();
            mark.transform.position = position + normal * Random.Range(0.004f, 0.012f); // Overlapping ones don't flicker.
            mark.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.value * 360f);
            mark.transform.localScale = Vector3.one * (size * Random.Range(0.85f, 1.2f));
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad();
            mark.shown = mark.gameObject.AddComponent<MeshRenderer>();
            mark.shown.sharedMaterial = material;
            mark.shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mark.color = material.GetColor(BaseColor);
            mark.block = new MaterialPropertyBlock();
            mark.secondsLeft = seconds;

            marks.AddLast(mark);
            if (marks.Count > Most) Destroy(marks.First.Value.gameObject);
        }

        void OnDestroy() => marks.Remove(this);

        void Update()
        {
            secondsLeft -= Time.deltaTime;
            if (secondsLeft <= 0f) Destroy(gameObject);
            else if (secondsLeft < FadeTime)
            {
                Color faded = color;
                faded.a *= secondsLeft / FadeTime;
                block.SetColor(BaseColor, faded);
                shown.SetPropertyBlock(block);
            }
        }

        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh
            {
                name = "Mark",
                vertices = new Vector3[] { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) },
                uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            quad.RecalculateBounds();
            return quad;
        }
    }
}
