using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TitleClouds : MaskableGraphic
{
    // Pixel rows from the shadowed base to the sunlit crest.
    private static readonly int[] Left = { 6, 2, 8, 12, 14, 19, 21, 23, 24, 27, 29 };
    private static readonly int[] Right = { 52, 58, 53, 48, 46, 44, 38, 36, 35, 34, 32 };
    private double lastDraw;

#if UNITY_EDITOR
    protected override void OnEnable()
    {
        base.OnEnable();
        UnityEditor.EditorApplication.update += Preview;
    }

    protected override void OnDisable()
    {
        UnityEditor.EditorApplication.update -= Preview;
        base.OnDisable();
    }

    private void Preview()
    {
        if (!Application.isPlaying && Tick())
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
    }
#endif

    private void Update()
    {
        if (Application.isPlaying)
            Tick();
    }

    private bool Tick()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (now - lastDraw < 1d / 24d)
            return false;

        lastDraw = now;
        SetVerticesDirty();
        return true;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        DrawCloud(mesh, 80, 100, 4.6f, 12, 1f);
        DrawCloud(mesh, 930, 72, 3.4f, 12, .93f);
        DrawCloud(mesh, 265, 172, 2.6f, 6, .72f);
        DrawCloud(mesh, 1160, 146, 2f, 6, .63f);
    }

    private void DrawCloud(VertexHelper mesh, float offset, float depth, float pixel, float speed, float opacity)
    {
        Rect bounds = rectTransform.rect;
        float scale = bounds.width / 1280f;
        float x = (float)((lastDraw * speed + offset + 400) % 1800) - 400;
        float fade = Mathf.Clamp01(Mathf.Min(1400 - x, x + 400) / 100);
        if (fade <= 0) return;

        for (int row = 0; row < Left.Length; row++)
        {
            Color tint = row < 2 ? new Color32(192, 236, 255, 255) :
                row < 5 ? new Color32(233, 252, 255, 255) : new Color32(255, 254, 239, 255);
            tint.a = opacity * fade;
            float y = bounds.yMax - (depth - row * pixel) * scale;
            float left = bounds.xMin + (x + Left[row] * pixel) * scale;
            float right = bounds.xMin + (x + Right[row] * pixel) * scale;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, y + pixel * scale), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, y + pixel * scale), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, y), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
