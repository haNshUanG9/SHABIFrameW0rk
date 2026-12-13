using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class AudioManager : Manager<AudioManager>
{
    private AudioSource source;
    private AssetRef<AudioClip> current;
    private int revision;

    public async UniTask PlayBGMAsync(string address, bool loop = true)
    {
        int request = ++revision;
        var next = await Game.Res.LoadAsync<AudioClip>(address);
        if (!this || request != revision) { next.Dispose(); return; }
        if (!source) source = gameObject.AddComponent<AudioSource>();
        source.Stop();
        source.clip = next.Asset;
        current?.Dispose();
        current = next;
        source.loop = loop;
        source.Play();
    }

    public void StopBGM()
    {
        revision++;
        if (source) { source.Stop(); source.clip = null; }
        current?.Dispose();
        current = null;
    }

    private void OnDestroy() => StopBGM();
}
