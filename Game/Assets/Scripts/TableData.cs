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
    public PuzzleCell axis;
    public PuzzleCell[] cells;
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
        var cells = Array.ConvertAll(pieces, p => Array.ConvertAll(p.cells, c => c.Array()));
        var anchors = Array.ConvertAll(pieces, p => p.anchor);
        return new Motion(cells, axes, anchors);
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
