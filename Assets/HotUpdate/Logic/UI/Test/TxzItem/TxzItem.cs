// 早期战令的单行渲染示例。行组件接收由列表传入的数据，便于在刷新时复用。
using UnityEngine;
using UnityEngine.UI;

public sealed class TxzItem : MonoBehaviour
{
    [SerializeField] private Text title;
    [SerializeField] private GameObject finished;
    public void Render(TXZItemData data)
    {
        title.text = $"Lv.{data.level}  {data.name}";
        finished.SetActive(data.iFinish);
    }
}
