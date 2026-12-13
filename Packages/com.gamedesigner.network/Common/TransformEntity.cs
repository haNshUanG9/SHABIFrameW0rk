using System;

namespace Net.Common
{
    public enum Space
    {
        World,
        Self
    }

    /// <summary>
    /// 新的Trasnform实体类, 性能可能要好点
    /// </summary>
    [Serializable]
    public class TransformEntity : EntityTransform
    {
    }

    /// <summary>
    /// 新的Trasnform实体类, 性能可能要好点
    /// </summary>
    [Serializable]
    public class EntityTransform
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;

        public EntityTransform() : this(Vector3.zero, Quaternion.identity)
        {
        }

        public EntityTransform(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;
            this.scale = Vector3.one;
        }

        public Vector3 Position
        {
            get => position;
            set => position = value;
        }

        public Quaternion Rotation
        {
            get => rotation;
            set => rotation = value;
        }

        public Vector3 Scale
        {
            get => scale;
            set => scale = value;
        }

        public Vector3 LocalScale
        {
            get => scale;
            set => scale = value;
        }

        public Quaternion LocalRotation
        {
            get => rotation;
            set => rotation = value;
        }

        public Vector3 EulerAngles
        {
            get => rotation.eulerAngles;
            set => rotation = Quaternion.Euler(value);
        }

        public Vector3 Left => -rotation * Vector3.right;

        public Vector3 Right => rotation * Vector3.right;

        public Vector3 Up => rotation * Vector3.up;

        public Vector3 Down => -rotation * Vector3.up;

        public Vector3 Forward => rotation * Vector3.forward;

        public Vector3 Back => -rotation * Vector3.forward;

        public void Translate(float x, float y, float z, Space relativeTo = Space.Self)
        {
            Translate(new Vector3(x, y, z), relativeTo);
        }

        public void Translate(Vector3 translation, Space relativeTo = Space.Self)
        {
            if (relativeTo == Space.Self)
            {
                position += rotation * translation;
            }
            else
            {
                position += translation;
            }
        }

        public void Rotate(float x, float y, float z)
        {
            Rotate(new Vector3(x, y, z));
        }

        public void Rotate(Vector3 eulerRotation)
        {
            rotation *= Quaternion.Euler(eulerRotation);
        }

        public void ScaleBy(Vector3 scaleFactor)
        {
            scale *= scaleFactor;
        }

        public void LookAt(Vector3 targetPosition)
        {
            LookAt(targetPosition, Vector3.up);
        }

        public void LookAt(Vector3 targetPosition, Vector3 worldUp)
        {
            var direction = targetPosition - position;
            if (direction.sqrMagnitude <= 0.001f)
                return;
            rotation = Quaternion.LookRotation(direction, worldUp);
        }

        public void SetPositionAndRotation(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }
    }
}