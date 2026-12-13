using UnityEngine;

public class Manager<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T instance;

    internal static T Shared
    {
        get
        {
            if (!instance)
            {
                var root = new GameObject(typeof(T).Name);
                DontDestroyOnLoad(root);
                instance = root.AddComponent<T>();
            }
            return instance;
        }
    }
}
