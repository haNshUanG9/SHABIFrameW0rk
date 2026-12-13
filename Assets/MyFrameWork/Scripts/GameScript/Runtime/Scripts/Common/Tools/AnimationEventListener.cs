using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Common
{
    /// <summary>
    /// 监听动画事件
    /// </summary>
    public class AnimationEventListener : MonoBehaviour
    {
        /// <summary>
        /// 开始播放时调用
        /// </summary>
        public event Action<string> onStart;
        /// <summary>
        /// 完成播放时调用
        /// </summary>
        public event Action<string> onFinish;

        /// <summary>
        /// 由动画关键帧调用
        /// </summary>
        public void OnStart(string animationName)
        {
            onStart?.Invoke(animationName);
        }

        /// <summary>
        /// 由动画关键帧调用
        /// </summary>
        public void OnFinish(string animationName)
        {
            onFinish?.Invoke(animationName);
        }
    }
}
