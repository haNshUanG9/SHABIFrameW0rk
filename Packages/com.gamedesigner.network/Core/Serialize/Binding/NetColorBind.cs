using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct NetColorBind : ISerialize<Net.Color>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Color>.Serialize = this;
        }

        public unsafe void Write(Net.Color value, ISegment stream)
        {
            var bits = stream.Alloc(1);

            if (value.r != 0)
            {
                ByteHelper.SetBit(ref bits[0], 1, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.r);
#else
                stream.Write(value.r);
#endif
            }

            if (value.g != 0)
            {
                ByteHelper.SetBit(ref bits[0], 2, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.g);
#else
                stream.Write(value.g);
#endif
            }

            if (value.b != 0)
            {
                ByteHelper.SetBit(ref bits[0], 3, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.b);
#else
                stream.Write(value.b);
#endif
            }

            if (value.a != 0)
            {
                ByteHelper.SetBit(ref bits[0], 4, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.a);
#else
                stream.Write(value.a);
#endif
            }

        }

        public Net.Color Read(ISegment stream)
        {
            var value = new Net.Color();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref Net.Color value, ISegment stream)
        {
            var bits = stream.ReadPtr(1);

            if (ByteHelper.GetBit(bits[0], 1))
                value.r = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 2))
                value.g = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 3))
                value.b = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 4))
                value.a = stream.ReadSingle();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Color)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct NetColorArrayBind : ISerialize<Net.Color[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Color[]>.Serialize = this;
        }

        public void Write(Net.Color[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetColorBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public Net.Color[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new Net.Color[count];
            if (count == 0) return value;
            var bind = new NetColorBind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Color[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListNetColorBind : ISerialize<System.Collections.Generic.List<Net.Color>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<Net.Color>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<Net.Color> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetColorBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<Net.Color> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<Net.Color>(count);
            if (count == 0) return value;
            var bind = new NetColorBind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<Net.Color>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
