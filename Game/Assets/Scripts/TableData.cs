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
        var mesh = new Mesh { name = name, vertices = Vectors(positions), triangles = indices, normals = Vectors(normals) };
        mesh.RecalculateBounds();
        return mesh;
    }
}
