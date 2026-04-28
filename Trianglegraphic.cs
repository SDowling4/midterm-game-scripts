using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Custom UI Graphic that draws a filled equilateral triangle.
/// Attach to any RectTransform — the triangle fills the rect.
/// Used by AbilityHUD to render the rotating selector triangle.
/// </summary>
public class TriangleGraphic : Graphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = rectTransform.rect;
        Vector2 center = r.center;
        float radius = Mathf.Min(r.width, r.height) * 0.5f;

        // Three vertices of an equilateral triangle (top, bottom-right, bottom-left)
        Vector2 v0 = center + new Vector2(0,                   radius);          // Top
        Vector2 v1 = center + new Vector2( radius * 0.866f,   -radius * 0.5f);  // Bottom-right
        Vector2 v2 = center + new Vector2(-radius * 0.866f,   -radius * 0.5f);  // Bottom-left

        AddVertex(vh, v0, color);
        AddVertex(vh, v1, color);
        AddVertex(vh, v2, color);

        vh.AddTriangle(0, 1, 2);
    }

    private void AddVertex(VertexHelper vh, Vector2 pos, Color32 col)
    {
        UIVertex vert = UIVertex.simpleVert;
        vert.position = pos;
        vert.color    = col;
        vh.AddVert(vert);
    }
}