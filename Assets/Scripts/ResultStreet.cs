using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ResultStreet : MaskableGraphic
{
    [SerializeField] private bool night;

    internal void SetNight(bool value)
    {
        if (night == value)
            return;

        night = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color32 sky = night ? new(23, 30, 57, 255) : new(72, 58, 104, 255);
        Color32 horizon = night ? new(54, 62, 100, 255) : new(190, 109, 105, 255);
        Color32 distant = night ? new(40, 48, 79, 255) : new(111, 76, 110, 255);
        Color32 building = night ? new(27, 36, 62, 255) : new(69, 56, 88, 255);
        Color32 road = night ? new(41, 47, 73, 255) : new(81, 65, 88, 255);
        Color32 light = night ? new(122, 167, 213, 255) : new(242, 178, 116, 255);

        Box(mesh, -3000, -2000, 6000, 4000, sky);
        for (int row = 0; row < 8; row++)
            Box(mesh, -3000, -160 + row * 56, 6000, 56, Color.Lerp(horizon, sky, row / 8f));

        Box(mesh, 335, 132, 124, 91, light);
        Box(mesh, 352, 114, 90, 127, light);
        Box(mesh, 344, 124, 106, 108, light);

        for (int i = 0; i < 60; i++)
        {
            int x = -3000 + i * 100;
            int farHeight = 95 + (i * 13 % 7) * 24;
            int nearHeight = 52 + (i * 7 % 6) * 18;
            Box(mesh, x, -250, 96, farHeight, distant);
            Box(mesh, x + 43, -250, 48, nearHeight, building);

            for (int row = 0; row < nearHeight / 24; row++)
                if ((i + row * 3) % 4 != 0)
                    Box(mesh, x + 50 + row % 2 * 18, -225 + row * 19, 8, 8, light);
        }

        Box(mesh, -3000, -2000, 6000, 1750, road);
        Box(mesh, -3000, -255, 6000, 5, light);
        Box(mesh, -3000, -285, 6000, 3, building);
        for (int x = -3000; x < 3000; x += 120)
            Box(mesh, x, -285, 3, 30, building);

        // Keep the score and controls readable over both palettes.
        Box(mesh, -3000, -2000, 2960, 4000, new Color32(14, 16, 34, 128));
    }

    private static void Box(VertexHelper mesh, int x, int y, int width, int height, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x + width, y + height), tint, Vector2.zero);
        mesh.AddVert(new Vector3(x + width, y), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
