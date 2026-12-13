using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Common
{
    /// <summary>
    /// 碰撞事件监听者，用于任意层级碰撞的监听
    /// </summary>
    public class CollisionListener : MonoBehaviour
    {
        public event Action<Collision> onCollisionEnter;
        public event Action<Collision> onCollisionStay;
        public event Action<Collision> onCollisionExit;
        public event Action<Collider> onTriggerEnter;
        public event Action<Collider> onTriggerStay;
        public event Action<Collider> onTriggerExit;

        public static CollisionListener Register(GameObject go)
        {
            CollisionListener listener = go.GetComponent<CollisionListener>();
            if (listener == null)
            {
                listener = go.AddComponent<CollisionListener>();
            }
            return listener;
        }

        private void OnCollisionEnter(Collision collision)
        {
            onCollisionEnter?.Invoke(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            onCollisionStay?.Invoke(collision);
        }

        private void OnCollisionExit(Collision collision)
        {
            onCollisionExit?.Invoke(collision);
        }

        private void OnTriggerEnter(Collider other)
        {
            onTriggerEnter?.Invoke(other);
        }

        private void OnTriggerStay(Collider other)
        {
            onTriggerStay?.Invoke(other);
        }

        private void OnTriggerExit(Collider other)
        {
            onTriggerExit?.Invoke(other);
        }

    }

}
