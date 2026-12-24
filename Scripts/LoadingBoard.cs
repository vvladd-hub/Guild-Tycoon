using UnityEngine;
using UnityEngine.UI;

// Дополнительную ширину получают только свободные участки древесины между листовками.
public sealed class LoadingBoard : RawImage
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float width = r.height * texture.width / texture.height;
        float extra = Mathf.Max(0, r.width - width);
        float left = r.center.x - (width + extra) * .5f;
        Row(mesh, r.yMin, left, width, extra, 0, .557f, .648f);
        Row(mesh, r.yMin + r.height * .36f, left, width, extra, .36f, .557f, .648f);
        Row(mesh, r.yMin + r.height * .74f, left, width, extra, .74f, .448f, .516f);
        Row(mesh, r.yMax, left, width, extra, 1, .448f, .516f);
    }

    private void Row(VertexHelper mesh, float y, float x, float w, float extra, float v, float a, float b)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x,y), color, new Vector2(0,v));
        mesh.AddVert(new Vector3(x+w*a,y), color, new Vector2(a,v));
        mesh.AddVert(new Vector3(x+w*b+extra,y), color, new Vector2(b,v));
        mesh.AddVert(new Vector3(x+w+extra,y), color, new Vector2(1,v));
        if (start == 0) return;
        for (int i = start; i < start+3; i++)
        {
            mesh.AddTriangle(i-4, i, i+1);
            mesh.AddTriangle(i-4, i+1, i-3);
        }
    }
}
