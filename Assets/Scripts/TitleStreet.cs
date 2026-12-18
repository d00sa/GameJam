using UnityEngine;
using UnityEngine.UI;

// Keep the skyline on one UI mesh so the window pixels scale without texture filtering.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TitleStreet : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color32 wall = new(88, 125, 158, 255);
        Color32 side = new(65, 98, 139, 255);
        Color32 lit = new(255, 211, 104, 255);
        Color32 glass = new(153, 198, 211, 255);
        for (int i = 0; i < 40; i++)
        {
            int x = -1600 + i * 80;
            int height = 64 + (i * 7 % 5) * 26;
            int roof = -260 + height;
            Box(mesh, x, -260, 72, height, wall);
            Box(mesh, x + 60, -260, 12, height, side);
            Box(mesh, x, roof - 5, 72, 5, side);
            if (i % 3 == 0)
                Box(mesh, x + 12, roof, 26, 10, wall);

            for (int row = 0; row * 22 < height - 22; row++)
                for (int col = 0; col < 3; col++)
                    Box(mesh, x + 8 + col * 18, roof - 22 - row * 22, 10, 10,
                        (i + row + col * 2) % 4 == 0 ? lit : glass);
        }

        Box(mesh, -3000, -2000, 6000, 1700, new Color32(22, 32, 57, 255));
        Box(mesh, -3000, -308, 6000, 56, new Color32(255, 246, 216, 255));
        Box(mesh, -3000, -308, 6000, 10, new Color32(187, 172, 158, 255));
        for (int x = -1600; x < 1600; x += 160)
            Box(mesh, x - 46, -337, 92, 8, lit);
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
