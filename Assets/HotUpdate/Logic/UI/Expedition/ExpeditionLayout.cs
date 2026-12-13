// 分辨率适配跟随 RectTransform 的尺寸变化。独立组件便于不同页面共用布局策略，并在没有玩家状态时完成排版。
using UnityEngine;

// Preserve the illustrated skyline while fitting every control inside the canvas.
[ExecuteAlways]
public sealed class ExpeditionLayout : MonoBehaviour
{
    public RectTransform background, page;
    private void OnEnable() => OnRectTransformDimensionsChange();
    private void OnRectTransformDimensionsChange()
    {
        if (!page || !background) return;
        var rect = ((RectTransform)transform).rect;
        float x = rect.width / 1600, y = rect.height / 900;
        page.localScale = Vector3.one * Mathf.Min(x, y);
        background.localScale = Vector3.one * Mathf.Max(x, y);
    }
}
