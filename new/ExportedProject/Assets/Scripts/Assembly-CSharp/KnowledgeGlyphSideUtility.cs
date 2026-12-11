using UnityEngine;

public static class KnowledgeGlyphSideUtility
{
	public static Vector3 LocalDirectionGet(KnowledgeGlyphSide _side)
	{
		return _side switch
		{
			KnowledgeGlyphSide.Front => Vector3.forward, 
			KnowledgeGlyphSide.Right => Vector3.right, 
			KnowledgeGlyphSide.Back => Vector3.back, 
			KnowledgeGlyphSide.Left => Vector3.left, 
			KnowledgeGlyphSide.Top => Vector3.up, 
			KnowledgeGlyphSide.Bottom => Vector3.down, 
			_ => Vector3.forward, 
		};
	}

	public static Rect GlyphUvRectGet(KnowledgeGlyphSide _side)
	{
		return _side switch
		{
			KnowledgeGlyphSide.Front => new Rect(102f / 1024f, 87f / 1024f, 213f / 256f, 53f / 64f), 
			KnowledgeGlyphSide.Right => new Rect(13f / 128f, 69f / 1024f, 0.8173828f, 863f / 1024f), 
			KnowledgeGlyphSide.Back => new Rect(9f / 128f, 85f / 1024f, 0.8339844f, 0.8466797f), 
			KnowledgeGlyphSide.Left => new Rect(79f / 1024f, 98f / 1024f, 0.8310547f, 0.8261719f), 
			KnowledgeGlyphSide.Top => new Rect(111f / 1024f, 103f / 1024f, 51f / 64f, 791f / 1024f), 
			KnowledgeGlyphSide.Bottom => new Rect(125f / 1024f, 98f / 1024f, 203f / 256f, 0.8027344f), 
			_ => new Rect(0f, 0f, 1f, 1f), 
		};
	}
}
