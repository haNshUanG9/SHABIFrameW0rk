using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public sealed class UISprite : MonoBehaviour
{
    private AssetRef<Sprite> current;
    private int revision;

    public async UniTask SetAsync(string address)
    {
        int request = ++revision;
        var next = await Game.Res.LoadAsync<Sprite>(address);
        if (!this || request != revision) { next.Dispose(); return; }
        GetComponent<Image>().sprite = next.Asset;
        current?.Dispose();
        current = next;
    }

    public void Clear()
    {
        revision++;
        if (TryGetComponent<Image>(out var image)) image.sprite = null;
        current?.Dispose();
        current = null;
    }

    private void OnDestroy() => Clear();
}
