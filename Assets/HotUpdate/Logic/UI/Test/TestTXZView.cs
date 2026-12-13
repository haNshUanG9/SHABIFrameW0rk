// 早期动态列表示例。View 管理格子的创建和显示，行复用避免刷新时重复绑定整个列表。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public abstract class TestTXZViewBase : UIView
{
    public UnityEvent RefreshClicked { get; } = new();
    public abstract void RefreshPanel(IReadOnlyList<TXZItemData> data);
}

public sealed class TestTXZView : TestTXZViewBase
{
    [SerializeField] private Button btnB1;
    [SerializeField] private GameObject panel;
    [SerializeField] private TxzItem itemPrefab;
    private readonly List<TxzItem> rows = new();

    protected override void OnBind()
    {
        Listen(btnB1.onClick, RefreshClicked.Invoke);
        if (itemPrefab.transform.IsChildOf(panel.transform)) itemPrefab.gameObject.SetActive(false);
    }

    public override void RefreshPanel(IReadOnlyList<TXZItemData> data)
    {
        while (rows.Count < data.Count) rows.Add(Instantiate(itemPrefab, panel.transform, false));
        for (int i = 0; i < rows.Count; ++i)
        {
            if (i < data.Count) rows[i].Render(data[i]);
            rows[i].gameObject.SetActive(i < data.Count);
        }
    }
}
