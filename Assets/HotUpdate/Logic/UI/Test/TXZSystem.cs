// 早期战令示例的展示数据和 QFramework 注册入口。真实领取、存档和进度以 ExpeditionSystem 为准。
using System.Collections.Generic;
using QFramework;

public sealed class TXZItemData
{
    public string name;
    public int level;
    public bool iFinish;
}

public interface ITXZSystem : ISystem
{
    IReadOnlyList<TXZItemData> Items { get; }
    void Replace(IEnumerable<TXZItemData> items);
}

public sealed class TXZSystem : AbstractSystem, ITXZSystem
{
    private TXZModel model;
    protected override void OnInit() => model = this.GetModel<TXZModel>();
    public IReadOnlyList<TXZItemData> Items => model.Items;
    public void Replace(IEnumerable<TXZItemData> items) => model.Items = new List<TXZItemData>(items);
}

public sealed class TXZModel : AbstractModel
{
    public IReadOnlyList<TXZItemData> Items { get; internal set; } = new List<TXZItemData>();
    protected override void OnInit() { }
}

public sealed class TXZAPP : Architecture<TXZAPP>
{
    protected override void Init()
    {
        RegisterModel(new TXZModel());
        RegisterSystem<ITXZSystem>(new TXZSystem());
    }
}
