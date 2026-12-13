using System;
using UnityEngine;

namespace Common
{
    public interface IParticleCollision
    {
        void OnCollision(GameObject obj);
    }

    public interface IParticleTrigger
    {
        void OnTrigger(GameObject obj);
    }

    public class ParticleCollisionListener : MonoBehaviour, IParticleCollision, IParticleTrigger
    {
        public event Action<GameObject> onCollision;
        public event Action<GameObject> onTrigger;

        public static ParticleCollisionListener Register(GameObject go)
        {
            ParticleCollisionListener listener = go.GetComponent<ParticleCollisionListener>();
            if (listener == null)
            {
                listener = go.AddComponent<ParticleCollisionListener>();
            }
            return listener;
        }

        public void OnCollision(GameObject obj)
        {
            if (onCollision != null){
                onCollision.Invoke(obj);
            }
        }

        public void OnTrigger(GameObject obj)
        {
            if (onTrigger != null)
            {
                onTrigger.Invoke(obj);
            }
        }
    }
}

