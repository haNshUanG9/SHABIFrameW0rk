using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct UnityEngineColor32Bind : ISerialize<UnityEngine.Color32>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<UnityEngine.Color32>.Serialize = this;
        }

        public unsafe void Write(UnityEngine.Color32 value, ISegment stream)
        {
            var bits = stream.Alloc(1);

            if (value.r != 0)
            {
                ByteHelper.SetBit(ref bits[0], 1, true);
                stream.Write(value.r);
            }

            if (value.g != 0)
            {
                ByteHelper.SetBit(ref bits[0], 2, true);
                stream.Write(value.g);
            }

            if (value.b != 0)
            {
                ByteHelper.SetBit(ref bits[0], 3, true);
                stream.Write(value.b);
            }

            if (value.a != 0)
            {
                ByteHelper.SetBit(ref bits[0], 4, true);
                stream.Write(value.a);
            }

        }

        public UnityEngine.Color32 Read(ISegment stream)
        {
            var value = new UnityEngine.Color32();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref UnityEngine.Color32 value, ISegment stream)
        {
            var bits = stream.ReadPtr(1);

            if (ByteHelper.GetBit(bits[0], 1))
                value.r = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 2))
                value.g = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 3))
                value.b = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 4))
                value.a = stream.ReadByte();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((UnityEngine.Color32)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct UnityEngineColor32ArrayBind : ISerialize<UnityEngine.Color32[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<UnityEngine.Color32[]>.Serialize = this;
        }

        public void Write(UnityEngine.Color32[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new UnityEngineColor32Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public UnityEngine.Color32[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new UnityEngine.Color32[count];
            if (count == 0) return value;
            var bind = new UnityEngineColor32Bind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((UnityEngine.Color32[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListUnityEngineColor32Bind : ISerialize<System.Collections.Generic.List<UnityEngine.Color32>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<UnityEngine.Color32>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<UnityEngine.Color32> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new UnityEngineColor32Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<UnityEngine.Color32> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<UnityEngine.Color32>(count);
            if (count == 0) return value;
            var bind = new UnityEngineColor32Bind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<UnityEngine.Color32>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
