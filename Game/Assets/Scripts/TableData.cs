using System;
using UnityEngine;

[Serializable]
public sealed class PuzzleCell
{
    public int x, y, z;
    public int[] Array() => new[] { x, y, z };
    public Vector3 Vector => new Vector3(x, y, z);
}

[Serializable]
public sealed class PuzzlePart
{
    public string name, color;
    public bool anchor;
    public PuzzleCell axis, axis2;
    public PuzzleCell[] cells;
    public bool HasSecondAxis => axis2 != null && (axis2.x != 0 || axis2.y != 0 || axis2.z != 0);
    public Vector3 AxisVector(int slot) => slot == 0 ? axis.Vector : (HasSecondAxis ? axis2.Vector : Vector3.zero);
}

[Serializable]
public sealed class TableData
{
    public string id, title, lesson, collection;
    public int order;
    public float yaw, pitch;
    public PuzzlePart[] pieces;
    public Motion StartMotion()
    {
        var axes = Array.ConvertAll(pieces, p => p.axis.Array());
        var axes2 = Array.ConvertAll(pieces, p => p.HasSecondAxis ? p.axis2.Array() : null);
        var cells = Array.ConvertAll(pieces, p => Array.ConvertAll(p.cells, c => c.Array()));
        var anchors = Array.ConvertAll(pieces, p => p.anchor);
        return new Motion(cells, axes, anchors, axes2);
    }
}

[Serializable]
public sealed class SolidData
{
    public float[] positions, normals;
    public int[] indices;

    static Vector3[] Vectors(float[] values)
    {
        var vectors = new Vector3[values.Length / 3];
        for (int i = 0; i < vectors.Length; i++)
            vectors[i] = new Vector3(values[3*i], values[3*i+1], values[3*i+2]);
        return vectors;
    }

    public Mesh MakeMesh(string name)
    {
        var verts = Vectors(positions);
        var norms = Vectors(normals);
        var uvs = new Vector2[verts.Length];
        const float uvScale = 0.55f;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            Vector3 n = i < norms.Length ? norms[i] : Vector3.up;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ax >= ay && ax >= az) uvs[i] = new Vector2(v.z, v.y) * uvScale;
            else if (ay >= ax && ay >= az) uvs[i] = new Vector2(v.x, v.z) * uvScale;
            else uvs[i] = new Vector2(v.x, v.y) * uvScale;
        }
        var mesh = new Mesh { name = name, vertices = verts, triangles = indices, normals = norms, uv = uvs };
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }
}
