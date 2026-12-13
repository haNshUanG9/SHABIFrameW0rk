using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using YooAsset;

public class PatchWindow : MonoBehaviour
{
    private GameObject _messageBox;
    private Text _message;
    private Slider _progress;
    private Text _status;

    private void Awake()
    {
        _progress = transform.Find("UIWindow/Slider").GetComponent<Slider>();
        _status = transform.Find("UIWindow/Slider/txt_tips").GetComponent<Text>();
        _messageBox = transform.Find("UIWindow/MessgeBox").gameObject;
        _message = _messageBox.transform.Find("txt_content").GetComponent<Text>();
        _messageBox.transform.Find("btn_ok").GetComponent<Button>().onClick.AddListener(CloseMessage);
        _messageBox.SetActive(false);
    }

    public void SetStatus(string status)
    {
        _status.text = status;
        _progress.value = 0;
    }

    public IEnumerator Confirm(string message)
    {
        _message.text = message;
        _messageBox.SetActive(true);
        yield return new WaitUntil(() => !_messageBox.activeSelf);
    }

    public void ShowDownloadProgress(DownloadProgressChangedEventArgs progress)
    {
        _progress.value = progress.Progress;
        _status.text = $"{progress.CurrentDownloadCount}/{progress.TotalDownloadCount}  " +
                       $"{progress.CurrentDownloadBytes / 1048576f:F1}/{progress.TotalDownloadBytes / 1048576f:F1} MB";
    }

    private void CloseMessage()
    {
        _messageBox.SetActive(false);
    }
}
