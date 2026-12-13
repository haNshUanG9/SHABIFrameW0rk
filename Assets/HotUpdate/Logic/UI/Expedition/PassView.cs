// 战令格由 Content 下的模板生成。翻页改格子绑定的奖励索引，重绘保持已激活的监听和布局，领奖仍由业务层结算。
using System.Collections.Generic;
using MyFrameWork.Shared;
using UnityEngine;
using UnityEngine.UI;
using Rules = MyFrameWork.Shared.ExpeditionRules;

public class PassView : ExpeditionPage
{
    public LootCell template;
    public RectTransform content;
    public Text[] levels, taskLabels, taskButtons;
    public Button[] tasks;
    public Text level, progress, pageLabel, upgradeLabel;
    public RectTransform fill;
    public Button prev, next, collect, upgrade, confirm, cancel;
    public GameObject dialog;
    private readonly List<LootCell> cells = new();
    private static readonly string[] Missions = { "装备一件信物", "使用三件消耗品", "战令达到 6 级" };
    private ExpeditionState state;
    private int page;
    protected override void OnBind()
    {
        base.OnBind();
        pass.interactable = false;
        Listen(prev.onClick, () => { page--; Redraw(state); });
        Listen(next.onClick, () => { page++; Redraw(state); });
        Listen(collect.onClick, () => Request(ExpeditionAction.ClaimAll));
        Listen(upgrade.onClick, () => dialog.SetActive(true));
        Listen(cancel.onClick, () => dialog.SetActive(false));
        Listen(confirm.onClick, () => { dialog.SetActive(false); Request(ExpeditionAction.Upgrade); });
        for (int i = 0; i < tasks.Length; i++)
        {
            int id = i;
            Listen(tasks[i].onClick, () => Request(ExpeditionAction.Mission, id));
        }
        for (int i = 0; i < levels.Length * 2; i++)
        {
            var cell = Instantiate(template, content, false);
            cell.gameObject.SetActive(true);
            cell.name = "Reward" + i;
            Listen(cell.button.onClick, () => Select(cell.Index));
            cells.Add(cell);
        }
    }
    private void Select(int slot)
    {
        if (state.Available(slot)) Request(ExpeditionAction.Claim, slot);
        else Notice(Rules.Names[Rules.Rewards[slot]] + "  × " + Rules.Amounts[slot] + "     " + Status(slot));
    }
    private string Status(int slot) => state.Claimed(slot) ? "已领取" : state.Available(slot) ? "领取" :
        slot % 2 == 1 && !state.premium ? "需进阶" : $"{slot/2 + 1} 级解锁";
    protected override void Redraw(ExpeditionState value)
    {
        state = value;
        int columns = levels.Length;
        int pages = (Rules.Levels + columns - 1) / columns;
        page = Mathf.Clamp(page, 0, pages - 1);
        pageLabel.text = $"{page + 1}  /  {pages}";
        prev.interactable = page > 0;
        next.interactable = page < pages - 1;
        level.text = $"战令等级   {state.Level:D2}";
        bool full = state.Level == Rules.Levels;
        progress.text = full ? "已满级" : $"{state.xp % 100} / 100 XP";
        fill.anchorMax = new Vector2(full ? 1 : (state.xp % 100) / 100f, 1);
        upgradeLabel.text = state.premium ? "已解锁进阶" : $"解锁进阶  ·  {Rules.UpgradePrice} 星晶";
        upgrade.interactable = !state.premium;
        bool available = false;
        for (int i = 0; i < Rules.Rewards.Length; i++) available |= state.Available(i);
        collect.interactable = available;
        for (int i = 0; i < columns; i++)
        {
            int n = page * columns + i + 1;
            levels[i].text = n <= Rules.Levels ? $"LV. {n:D2}" : "";
            levels[i].color = n <= state.Level ? new Color32(255,209,128,255) : new Color32(158,175,201,255);
        }
        for (int i = 0; i < cells.Count; i++)
        {
            int slot = (page * columns + i % columns) * 2 + i / columns;
            var cell = cells[i];
            cell.gameObject.SetActive(slot < Rules.Rewards.Length);
            if (slot >= Rules.Rewards.Length) continue;
            int item = Rules.Rewards[slot];
            cell.Draw(slot,item,icons[item],Rules.Amounts[slot],state.Available(slot),Status(slot));
            cell.icon.color = state.Available(slot) ? Color.white : new Color(1,1,1,.56f);
        }
        for (int i = 0; i < tasks.Length; i++)
        {
            bool taken = (state.missions & (1 << i)) != 0;
            int goal = Rules.Goal(i);
            int current = taken ? goal : Mathf.Min(goal, Rules.Progress(state,i));
            taskLabels[i].text = $"{Missions[i]}   {current}/{goal}";
            tasks[i].interactable = !taken && current == goal;
            taskButtons[i].text = taken ? "已领取" : current == goal ? "领取" : "进行中";
        }
    }
}
