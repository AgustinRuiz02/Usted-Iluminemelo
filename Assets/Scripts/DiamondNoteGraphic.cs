
using UnityEngine;
using UnityEngine.UI;

public class DiamondNoteGraphic : MaskableGraphic
{
    [Header("Colores")]
    public Color inactiveColor = new Color(0.15f, 0.15f, 0.15f, 1f);

    private Color pulseColor = Color.cyan;
    private Color rayColor = Color.yellow;
    private Color nyxColor = Color.magenta;
    private Color auraColor = Color.green;

    private bool pulseActive;
    private bool rayActive;
    private bool nyxActive;
    private bool auraActive;

    public void Configure(
        Color pulse,
        Color ray,
        Color nyx,
        Color aura,
        bool showPulse,
        bool showRay,
        bool showNyx,
        bool showAura)
    {
        pulseColor = pulse;
        rayColor = ray;
        nyxColor = nyx;
        auraColor = aura;

        pulseActive = showPulse;
        rayActive = showRay;
        nyxActive = showNyx;
        auraActive = showAura;

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();

        Vector2 top = new Vector2(0, rect.height / 2);
        Vector2 right = new Vector2(rect.width / 2, 0);
        Vector2 bottom = new Vector2(0, -rect.height / 2);
        Vector2 left = new Vector2(-rect.width / 2, 0);
        Vector2 center = Vector2.zero;

        AddTriangle(vh, top, left, center,
            pulseActive ? pulseColor : inactiveColor);

        AddTriangle(vh, top, center, right,
            rayActive ? rayColor : inactiveColor);

        AddTriangle(vh, left, bottom, center,
            nyxActive ? nyxColor : inactiveColor);

        AddTriangle(vh, center, bottom, right,
            auraActive ? auraColor : inactiveColor);
    }

    private void AddTriangle(
        VertexHelper vh,
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Color triangleColor)
    {
        int startIndex = vh.currentVertCount;

        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = triangleColor;

        vertex.position = a;
        vh.AddVert(vertex);

        vertex.position = b;
        vh.AddVert(vertex);

        vertex.position = c;
        vh.AddVert(vertex);

        vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
    }
}
