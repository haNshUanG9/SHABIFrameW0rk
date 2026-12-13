using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct NetVector3Bind : ISerialize<Net.Vector3>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Vector3>.Serialize = this;
        }

        public unsafe void Write(Net.Vector3 value, ISegment stream)
        {
            var bits = stream.Alloc(1);

            if (value.x != 0)
            {
                ByteHelper.SetBit(ref bits[0], 1, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.x);
#else
                stream.Write(value.x);
#endif
            }

            if (value.y != 0)
            {
                ByteHelper.SetBit(ref bits[0], 2, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.y);
#else
                stream.Write(value.y);
#endif
            }

            if (value.z != 0)
            {
                ByteHelper.SetBit(ref bits[0], 3, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.z);
#else
                stream.Write(value.z);
#endif
            }

        }

        public Net.Vector3 Read(ISegment stream)
        {
            var value = new Net.Vector3();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref Net.Vector3 value, ISegment stream)
        {
            var bits = stream.ReadPtr(1);

            if (ByteHelper.GetBit(bits[0], 1))
                value.x = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 2))
                value.y = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 3))
                value.z = stream.ReadSingle();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Vector3)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct NetVector3ArrayBind : ISerialize<Net.Vector3[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Vector3[]>.Serialize = this;
        }

        public void Write(Net.Vector3[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetVector3Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public Net.Vector3[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new Net.Vector3[count];
            if (count == 0) return value;
            var bind = new NetVector3Bind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Vector3[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListNetVector3Bind : ISerialize<System.Collections.Generic.List<Net.Vector3>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<Net.Vector3>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<Net.Vector3> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetVector3Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<Net.Vector3> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<Net.Vector3>(count);
            if (count == 0) return value;
            var bind = new NetVector3Bind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<Net.Vector3>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
