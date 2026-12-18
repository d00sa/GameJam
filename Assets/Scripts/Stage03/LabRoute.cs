using System.Collections.Generic;
using UnityEngine;

// The lab uses stationary, axis-aligned boxes on the XZ plane.
internal sealed class LabRoute
{
    private readonly Bounds[] walls;
    private readonly List<Vector3> corners = new List<Vector3>();
    private readonly float[,] edges;
    private readonly float[] distance;
    private readonly bool[] visited;

    public LabRoute(BoxCollider[] obstacles, float radius, float height)
    {
        walls = new Bounds[obstacles.Length];
        for (int i = 0; i < walls.Length; i++)
        {
            walls[i] = obstacles[i].bounds;
            walls[i].Expand(new Vector3(radius * 2, 0, radius * 2));
        }

        foreach (var wall in walls)
        {
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                const float margin = 0.04f;
                var point = new Vector3(wall.center.x + x * (wall.extents.x + margin),
                    height, wall.center.z + z * (wall.extents.z + margin));
                if (System.Array.TrueForAll(walls, box => !box.Contains(point)))
                    corners.Add(point);
            }
        }

        int count = corners.Count;
        distance = new float[count];
        visited = new bool[count];
        edges = new float[count, count];
        for (int i = 0; i < count; i++)
        for (int j = 0; j < i; j++)
            edges[i, j] = edges[j, i] = Clear(corners[i], corners[j])
                ? Vector3.Distance(corners[i], corners[j]) : float.PositiveInfinity;
    }

    public bool Clear(Vector3 from, Vector3 to)
    {
        var ray = new Ray(from, to - from);
        float length = Vector3.Distance(from, to);
        foreach (var wall in walls)
            if (wall.IntersectRay(ray, out float hit) && hit <= length)
                return false;
        return true;
    }

    // Dijkstra from the player. Choose the cheapest corner visible to the professor.
    public Vector3 Next(Vector3 from, Vector3 target)
    {
        if (Clear(from, target))
            return target;

        for (int i = 0; i < corners.Count; i++)
        {
            visited[i] = false;
            distance[i] = Clear(target, corners[i]) ? Vector3.Distance(target, corners[i]) : float.PositiveInfinity;
        }

        float best = float.PositiveInfinity;
        Vector3 next = from;
        while (true)
        {
            int current = -1;
            float cost = best;
            for (int i = 0; i < corners.Count; i++)
            {
                if (!visited[i] && distance[i] < cost)
                {
                    current = i;
                    cost = distance[i];
                }
            }

            if (current < 0)
                return next;

            visited[current] = true;
            float total = cost + Vector3.Distance(from, corners[current]);
            if (total < best && Clear(from, corners[current]))
            {
                best = total;
                next = corners[current];
            }

            for (int i = 0; i < corners.Count; i++)
                distance[i] = Mathf.Min(distance[i], cost + edges[current, i]);
        }
    }
}
