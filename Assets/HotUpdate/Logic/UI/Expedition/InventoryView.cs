// 筛选、排序和选中项只影响当前列表，可以留在 View。使用道具会改变存档，所以这里仅发出操作与物品索引。
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MyFrameWork.Shared;
using Rules = MyFrameWork.Shared.ExpeditionRules;

public class InventoryView : ExpeditionPage
{
    public LootCell template;
    public RectTransform content;
    public Button[] filters;
    public Button use, sort;
    public Image illustration, halo;
    public Text itemName, detail, type, quantity, action, capacity, sortLabel;
    private readonly List<LootCell> cells = new();
    private readonly List<int> items = new();
    private ExpeditionState state;
    private int category, selected = 2;
    private bool rarity;
    private static readonly string[] Kinds = { "货币", "消耗品", "装备", "材料" };
    private static readonly string[] Grades = { "普通", "精良", "史诗", "传说" };
    private static readonly string[] Descriptions = {
        "凝结着星光的晶石。消耗 300 枚可解锁本期进阶战令。", "远征队通用货币。开启远征补给箱可获得金币。",
        "沿途驿站准备的旅行物资。开启获得 200 金币和 1 瓶晨曦药剂。", "封存了黎明时的第一缕光。使用后增加 50 点战令经验。",
        "雪山营地的稀有收藏。开启获得 80 星晶和 1 本远征手记。", "记录着先行者的足迹。阅读后增加 100 点战令经验。",
        "永远指向北境的星盘。装备任意信物可完成战令任务。", "冻湖深处的蓝色结晶。可作为随身信物佩戴。",
        "黄铜与磨砂玻璃制成的镜筒。可替换当前随身信物。", "风中永不褪色的羽毛。可替换当前随身信物。",
        "从暮色松林收集的木材。可在战令奖励中收集。", "山脊矿脉中采集的晶簇。可在战令奖励中收集。" };
    protected override void OnBind()
    {
        base.OnBind();
        inventory.interactable = false;
        for (int i = 0; i < filters.Length; i++)
        {
            int filter = i;
            Listen(filters[i].onClick, () => { category = filter; Notice(""); Redraw(state); });
        }
        Listen(sort.onClick, () => { rarity = !rarity; Redraw(state); });
        Listen(use.onClick, () => Request(ExpeditionAction.Use, selected));
    }
    protected override void Redraw(ExpeditionState value)
    {
        state = value;
        items.Clear();
        for (int i = 0; i < state.bag.Length; i++)
            if (state.bag[i] > 0 && (category == 0 || Rules.Category(i) == category)) items.Add(i);
        if (rarity) items.Sort((a,b) => Rules.Rare[a] == Rules.Rare[b] ? a.CompareTo(b) : Rules.Rare[b].CompareTo(Rules.Rare[a]));
        if (!items.Contains(selected)) selected = items.Count > 0 ? items[0] : -1;
        for (int i = 0; i < filters.Length; i++)
            filters[i].image.color = category == i ? new Color32(121,91,60,255) : new Color32(39,53,75,255);
        sortLabel.text = rarity ? "品质排序" : "默认排序";
        capacity.text = $"{items.Count} 种物品";
        // 列表按需增加格子，已有格子在筛选和排序后继续使用。
        while (cells.Count < items.Count)
        {
            var cell = Instantiate(template, content, false);
            cell.name = "Item" + cells.Count;
            // 点击读取当前绑定的物品编号。列表位置会随排序变化。
            Listen(cell.button.onClick, () => { selected = cell.Index; Notice(""); Redraw(state); });
            cells.Add(cell);
        }
        for (int i = 0; i < cells.Count; i++)
        {
            cells[i].gameObject.SetActive(i < items.Count);
            if (i >= items.Count) continue;
            int id = items[i];
            cells[i].Draw(id, id, icons[id], state.bag[id], selected == id, state.equipped == id ? "已装备" : "");
        }
        bool any = selected >= 0;
        illustration.enabled = halo.enabled = any;
        use.gameObject.SetActive(any && Rules.Usable(selected));
        if (!any) { itemName.text = "暂无物品"; type.text = detail.text = quantity.text = ""; return; }
        int grade = Rules.Rare[selected];
        illustration.sprite = icons[selected];
        halo.color = new Color(LootCell.Colors[grade].r/255f, LootCell.Colors[grade].g/255f, LootCell.Colors[grade].b/255f, .11f);
        itemName.text = Rules.Names[selected];
        type.color = LootCell.Colors[grade];
        type.text = Grades[grade] + "   /   " + Kinds[Rules.Category(selected)];
        quantity.text = "持有  " + state.bag[selected].ToString("N0");
        detail.text = Descriptions[selected];
        action.text = Rules.Category(selected) == 2 ? (selected == state.equipped ? "卸下信物" : "装备信物") : selected == 2 || selected == 4 ? "开启一个" : "使用一个";
    }
}
