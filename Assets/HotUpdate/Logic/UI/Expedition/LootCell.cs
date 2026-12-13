// 统一背包格与战令格的头像、品质和数量表现。Index 是当前格子的绑定对象，点击时读取它才能在列表复用后得到正确索引。
using MyFrameWork.Shared;
using UnityEngine;
using UnityEngine.UI;

public sealed class LootCell : MonoBehaviour
{
    public Button button;
    public Image plate, edge, icon, stripe;
    public Text amount, status;
    public int Index { get; private set; }
    public static readonly Color32[] Colors = { new(145,195,178,255), new(115,198,250,255), new(202,159,255,255), new(255,205,116,255) };
    public void Draw(int index, int item, Sprite sprite, int count, bool selected, string tag)
    {
        Index = index;
        Color rarity = Colors[ExpeditionRules.Rare[item]];
        Color dark = new Color32(24,34,53,255);
        edge.color = selected ? new Color32(255,226,148,255) : Color.Lerp(dark, rarity, .35f);
        plate.color = Color.Lerp(dark, rarity, selected ? .32f : .13f);
        icon.sprite = sprite;
        stripe.color = rarity;
        amount.text = count.ToString("N0");
        status.text = tag;
        status.color = selected ? new Color32(255,232,166,255) : new Color32(187,206,220,255);
    }
}
