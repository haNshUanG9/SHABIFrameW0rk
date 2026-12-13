using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct NetVector4Bind : ISerialize<Net.Vector4>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Vector4>.Serialize = this;
        }

        public unsafe void Write(Net.Vector4 value, ISegment stream)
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

            if (value.w != 0)
            {
                ByteHelper.SetBit(ref bits[0], 4, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.w);
#else
                stream.Write(value.w);
#endif
            }

        }

        public Net.Vector4 Read(ISegment stream)
        {
            var value = new Net.Vector4();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref Net.Vector4 value, ISegment stream)
        {
            var bits = stream.ReadPtr(1);

            if (ByteHelper.GetBit(bits[0], 1))
                value.x = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 2))
                value.y = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 3))
                value.z = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 4))
                value.w = stream.ReadSingle();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Vector4)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct NetVector4ArrayBind : ISerialize<Net.Vector4[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Vector4[]>.Serialize = this;
        }

        public void Write(Net.Vector4[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetVector4Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public Net.Vector4[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new Net.Vector4[count];
            if (count == 0) return value;
            var bind = new NetVector4Bind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Vector4[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListNetVector4Bind : ISerialize<System.Collections.Generic.List<Net.Vector4>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<Net.Vector4>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<Net.Vector4> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetVector4Bind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<Net.Vector4> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<Net.Vector4>(count);
            if (count == 0) return value;
            var bind = new NetVector4Bind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<Net.Vector4>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
