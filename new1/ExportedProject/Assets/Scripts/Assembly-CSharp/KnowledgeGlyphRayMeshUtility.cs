using UnityEngine;

public static class KnowledgeGlyphRayMeshUtility
{
	public static Mesh Create(float _spread)
	{
		float num = 0.5f * (1f + Mathf.Max(0f, _spread));
		Mesh mesh = new Mesh();
		mesh.name = "Knowledge Glyph Ray Volume";
		mesh.vertices = new Vector3[8]
		{
			new Vector3(-0.5f, -0.5f, 0f),
			new Vector3(0.5f, -0.5f, 0f),
			new Vector3(0.5f, 0.5f, 0f),
			new Vector3(-0.5f, 0.5f, 0f),
			new Vector3(0f - num, 0f - num, 1f),
			new Vector3(num, 0f - num, 1f),
			new Vector3(num, num, 1f),
			new Vector3(0f - num, num, 1f)
		};
		mesh.triangles = new int[36]
		{
			0, 2, 1, 0, 3, 2, 4, 5, 6, 4,
			6, 7, 0, 1, 5, 0, 5, 4, 3, 7,
			6, 3, 6, 2, 0, 4, 7, 0, 7, 3,
			1, 2, 6, 1, 6, 5
		};
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}
}
