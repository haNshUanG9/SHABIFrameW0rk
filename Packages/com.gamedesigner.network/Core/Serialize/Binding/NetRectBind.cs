using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct NetRectBind : ISerialize<Net.Rect>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Rect>.Serialize = this;
        }

        public unsafe void Write(Net.Rect value, ISegment stream)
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

            if (value.width != 0)
            {
                ByteHelper.SetBit(ref bits[0], 3, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.width);
#else
                stream.Write(value.width);
#endif
            }

            if (value.height != 0)
            {
                ByteHelper.SetBit(ref bits[0], 4, true);
#if ENABLE_SFLOAT
                stream.Write((float)value.height);
#else
                stream.Write(value.height);
#endif
            }

        }

        public Net.Rect Read(ISegment stream)
        {
            var value = new Net.Rect();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref Net.Rect value, ISegment stream)
        {
            var bits = stream.ReadPtr(1);

            if (ByteHelper.GetBit(bits[0], 1))
                value.x = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 2))
                value.y = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 3))
                value.width = stream.ReadSingle();

            if (ByteHelper.GetBit(bits[0], 4))
                value.height = stream.ReadSingle();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Rect)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct NetRectArrayBind : ISerialize<Net.Rect[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Rect[]>.Serialize = this;
        }

        public void Write(Net.Rect[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetRectBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public Net.Rect[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new Net.Rect[count];
            if (count == 0) return value;
            var bind = new NetRectBind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Rect[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListNetRectBind : ISerialize<System.Collections.Generic.List<Net.Rect>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<Net.Rect>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<Net.Rect> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetRectBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<Net.Rect> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<Net.Rect>(count);
            if (count == 0) return value;
            var bind = new NetRectBind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<Net.Rect>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
