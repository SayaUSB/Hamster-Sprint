using System.Collections.Generic;
using UnityEngine;

public sealed class TrialTerrain : MonoBehaviour
{
    private Mesh geometry;

    public static Vector3 Add(Transform parent, int layer, Vector3 center, float height,
        float radius, int sides, float phase, float aspect, Material slope, Material summit)
    {
        var platform = new GameObject("Raised platform", typeof(TrialTerrain), typeof(MeshFilter),
            typeof(MeshRenderer), typeof(MeshCollider));
        platform.layer = layer;
        platform.transform.SetParent(parent, false);
        platform.transform.position = center;
        var vertices = new Vector3[sides * 2 + 1];
        vertices[sides * 2] = Vector3.up * height;
        var top = new List<int>(sides * 3);
        var ramps = new List<int>(sides * 6);
        for (int i = 0; i < sides; i++)
        {
            float angle = phase + i * (2 * Mathf.PI / sides);
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle) * aspect);
            vertices[i] = radial * (radius - 1.70f) + Vector3.up * height;
            vertices[i + sides] = radial * radius - Vector3.up * .035f;
            int next = (i + 1) % sides;
            top.AddRange(new[] { sides * 2, next, i });
            ramps.AddRange(new[] { i, next, i + sides, next, next + sides, i + sides });
        }

        var mesh = new Mesh { name = "Raised platform mesh", vertices = vertices, subMeshCount = 2 };
        mesh.SetTriangles(ramps, 0);
        mesh.SetTriangles(top, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        platform.GetComponent<TrialTerrain>().geometry = mesh;
        platform.GetComponent<MeshFilter>().sharedMesh = mesh;
        platform.GetComponent<MeshRenderer>().sharedMaterials = new[] { slope, summit };
        platform.GetComponent<MeshCollider>().sharedMesh = mesh;
        return center + Vector3.up * height;
    }

    private void OnDestroy()
    {
        if (geometry != null)
            Destroy(geometry);
    }
}
