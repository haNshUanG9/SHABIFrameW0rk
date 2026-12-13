using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GL工具类
/// </summary>
public class GLTool
{/// <summary>
    /// <para>画矩形框</para>
    /// <para>需设置材质，建议默认            
    /// mat = new Material(Shader.Find("Hidden/Internal-Colored")); hideFlags = HideFlags.HideAndDontSave</para>
    /// 参数为屏幕坐标两点
    /// </summary>
    /// <param name="x1">第一个点x坐标</param>
    /// <param name="y1">第一个点xy坐标</param>
    /// <param name="x2">第二个点x坐标</param>
    /// <param name="y2">第二个点y坐标</param>
    /// <param name="color">颜色</param>
    static public void DrawLine(float x1, float y1, float x2, float y2, Color color)
    {
        #region Ortho水平视角。GL.Vertex3()取值范围从左下角的(0,0,0)到右上角的(1,1,0）即需要除上Screen.width和Screen.height
        //GL.LoadOrtho();
        //GL.Begin(GL.LINES);
        //GL.Color(color);
        //GL.Vertex(new Vector3(x1 / Screen.width, y1 / Screen.height, 0));
        //GL.Vertex(new Vector3(x2 / Screen.width, y1 / Screen.height, 0));
        //GL.Vertex(new Vector3(x2 / Screen.width, y1 / Screen.height, 0));
        //GL.Vertex(new Vector3(x2 / Screen.width, y2 / Screen.height, 0));
        //GL.Vertex(new Vector3(x2 / Screen.width, y2 / Screen.height, 0));
        //GL.Vertex(new Vector3(x1 / Screen.width, y2 / Screen.height, 0));
        //GL.Vertex(new Vector3(x1 / Screen.width, y2 / Screen.height, 0));
        //GL.Vertex(new Vector3(x1 / Screen.width, y1 / Screen.height, 0));
        //GL.End();
        #endregion

        //PixelMatrix像素矩阵。改变MVP矩阵，使得transform里的xy直接对应像素，（0，0）表示屏幕ViewPort的左下角，z的范围是（-1，1），该函数改变camera的参数，需要GL.PushMatrix()保存和GL.PopMatrix()读取。
        GL.PushMatrix();
        GL.LoadPixelMatrix();
        GL.Begin(GL.LINES);
        GL.Color(color);
        GL.Vertex(new Vector3(x1, y1, 0));
        GL.Vertex(new Vector3(x2, y1, 0));
        GL.Vertex(new Vector3(x2, y1, 0));
        GL.Vertex(new Vector3(x2, y2, 0));
        GL.Vertex(new Vector3(x2, y2, 0));
        GL.Vertex(new Vector3(x1, y2, 0));
        GL.Vertex(new Vector3(x1, y2, 0));
        GL.Vertex(new Vector3(x1, y1, 0));
        GL.End();
        GL.PopMatrix();
    }

/// <summary>
    /// 画矩形填充
    /// <para>需设置材质，建议默认            
    /// mat = new Material(Shader.Find("Hidden/Internal-Colored")); hideFlags = HideFlags.HideAndDontSave</para>
    /// 参数为屏幕坐标两点
    /// </summary>
    /// <param name="x1">第一个点x坐标</param>
    /// <param name="y1">第一个点xy坐标</param>
    /// <param name="x2">第二个点x坐标</param>
    /// <param name="y2">第二个点y坐标</param>
    /// <param name="color">颜色</param>
    static public void DrawRect(float x1, float y1, float x2, float y2, Color color)
    {
        //GL.LoadOrtho();
        //GL.Begin(GL.QUADS);
        //GL.Color(color);
        //GL.Vertex3(x1 / Screen.width, y1 / Screen.height, 0);
        //GL.Vertex3(x2 / Screen.width, y1 / Screen.height, 0);
        //GL.Vertex3(x2 / Screen.width, y2 / Screen.height, 0);
        //GL.Vertex3(x1 / Screen.width, y2 / Screen.height, 0);
        //GL.End();

        GL.PushMatrix();
        GL.LoadPixelMatrix();
        GL.Begin(GL.QUADS);
        GL.Color(color);
        GL.Vertex3(x1, y1, 0);
        GL.Vertex3(x2, y1, 0);
        GL.Vertex3(x2, y2, 0);
        GL.Vertex3(x1, y2, 0);
        GL.End();
        GL.PopMatrix();
    }
}
