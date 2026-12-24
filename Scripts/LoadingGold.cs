using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class LoadingGold : MaskableGraphic
{
    [SerializeField, Range(0,1)] private float progress;
    public float Progress
    {
        get => progress;
        set
        {
            float next = Mathf.Clamp01(value);
            if (next == progress) return;
            progress = next;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (progress <= 0) return;
        Rect r = rectTransform.rect;
        r.width *= progress;
        float radius = Mathf.Min(r.height * .24f, r.width * .5f);
        mesh.AddVert(r.center, color, Vector2.zero);
        for (int k = 0; k < 4; k++)
        {
            float x = k == 0 || k == 3 ? r.xMax-radius : r.xMin+radius;
            float y = k < 2 ? r.yMax-radius : r.yMin+radius;
            for (int i = 0; i <= 6; i++)
            {
                float angle = (6*k+i) * Mathf.PI / 12;
                mesh.AddVert(new Vector3(x+radius*Mathf.Cos(angle),y+radius*Mathf.Sin(angle)),color,Vector2.zero);
                int n = mesh.currentVertCount-1;
                if (n > 1) mesh.AddTriangle(0,n,n-1);
            }
        }
        mesh.AddTriangle(0,1,mesh.currentVertCount-1);
    }
}
