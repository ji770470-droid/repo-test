using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class ExpressionWheelPortrait : RawImage
{
	public enum Shape
	{
		Portrait = 0,
		PiePiece = 1,
		Cursor = 2
	}

	[Range(0f, 1f)]
	public float fadeStart = 0.6f;

	private Shape shape;

	private UISoftCircle portraitFade;

	private float pieceAngle;

	private float pieceSize;

	private float innerRadius;

	private float outerRadius;

	private Color pieceFill;

	private Color pieceEdge;

	private float pieceOutlineScale = 1f;

	public void PortraitSet(Texture portrait)
	{
		base.texture = portrait;
		if (!portraitFade)
		{
			portraitFade = base.gameObject.AddComponent<UISoftCircle>();
		}
		Rect rect = base.rectTransform.rect;
		float num = Mathf.Min(rect.width, rect.height) * 0.5f;
		float feather = num * (1f - fadeStart);
		portraitFade.CircleSet(rect.center, num, feather, 1f);
	}

	public void CursorSet()
	{
		shape = Shape.Cursor;
		SetVerticesDirty();
	}

	public void PiePieceSet(float angle, float size, float inside, float outside)
	{
		shape = Shape.PiePiece;
		pieceAngle = angle;
		pieceSize = size;
		innerRadius = inside;
		outerRadius = outside;
		raycastTarget = false;
		SetVerticesDirty();
	}

	public void PiePieceVisualsSet(Color fill, Color edge, float outlineScale)
	{
		if (!(pieceFill == fill) || !(pieceEdge == edge) || !Mathf.Approximately(pieceOutlineScale, outlineScale))
		{
			pieceFill = fill;
			pieceEdge = edge;
			pieceOutlineScale = outlineScale;
			SetVerticesDirty();
		}
	}

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		switch (shape)
		{
		case Shape.Portrait:
			base.OnPopulateMesh(mesh);
			break;
		case Shape.PiePiece:
			PieMeshBuild(mesh);
			break;
		case Shape.Cursor:
			CursorMeshBuild(mesh);
			break;
		}
	}

	private void PieMeshBuild(VertexHelper mesh)
	{
		PieLayerAdd(mesh, innerRadius, outerRadius, pieceSize, new Vector2(1.5f, -2f), new Color(0f, 0f, 0f, 0.75f));
		PieLayerAdd(mesh, innerRadius, outerRadius, pieceSize, Vector2.zero, pieceEdge);
		float num = 1.5f * pieceOutlineScale;
		float num2 = 1.3f * pieceOutlineScale;
		float inside = innerRadius + num;
		float outside = outerRadius - num;
		float size = pieceSize - num2;
		PieLayerAdd(mesh, inside, outside, size, Vector2.zero, pieceFill);
	}

	private void PieLayerAdd(VertexHelper mesh, float inside, float outside, float size, Vector2 offset, Color tint)
	{
		if (inside >= outside || size <= 0f)
		{
			return;
		}
		int currentVertCount = mesh.currentVertCount;
		for (int i = 0; i <= 20; i++)
		{
			float f = (pieceAngle - size * 0.5f + size * (float)i / 20f) * (MathF.PI / 180f);
			Vector2 vector = new Vector2(Mathf.Sin(f), Mathf.Cos(f));
			mesh.AddVert(offset + vector * inside, tint, Vector2.zero);
			mesh.AddVert(offset + vector * outside, tint, Vector2.zero);
			if (i != 20)
			{
				int num = currentVertCount + i * 2;
				mesh.AddTriangle(num, num + 1, num + 2);
				mesh.AddTriangle(num + 2, num + 1, num + 3);
			}
		}
	}

	private void CursorMeshBuild(VertexHelper mesh)
	{
		float num = Mathf.Min(base.rectTransform.rect.width, base.rectTransform.rect.height) * 0.5f;
		CursorLayerAdd(mesh, num + 1.5f, new Vector2(0.7f, -1f), new Color(0f, 0f, 0f, color.a * 0.95f));
		CursorLayerAdd(mesh, num, Vector2.zero, color);
	}

	private void CursorLayerAdd(VertexHelper mesh, float radius, Vector2 offset, Color tint)
	{
		int currentVertCount = mesh.currentVertCount;
		mesh.AddVert(offset, tint, Vector2.zero);
		for (int i = 0; i <= 32; i++)
		{
			float f = (float)i * MathF.PI * 2f / 32f;
			Vector2 vector = new Vector2(Mathf.Sin(f), Mathf.Cos(f));
			mesh.AddVert(offset + vector * radius, tint, Vector2.zero);
			if (i < 32)
			{
				mesh.AddTriangle(currentVertCount, currentVertCount + i + 1, currentVertCount + i + 2);
			}
		}
	}
}
