using System;
using System.Collections.Generic;
using Net.System;
using Net.Helper;
using Net.Serialize;

namespace Binding
{
    public readonly struct NetShareOperationBind : ISerialize<Net.Share.Operation>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Share.Operation>.Serialize = this;
        }

        public unsafe void Write(Net.Share.Operation value, ISegment stream)
        {
            var bits = stream.Alloc(2);

            if (value.cmd != 0)
            {
                ByteHelper.SetBit(ref bits[0], 1, true);
                stream.Write(value.cmd);
            }

            if (value.cmd1 != 0)
            {
                ByteHelper.SetBit(ref bits[0], 2, true);
                stream.Write(value.cmd1);
            }

            if (value.cmd2 != 0)
            {
                ByteHelper.SetBit(ref bits[0], 3, true);
                stream.Write(value.cmd2);
            }

            if (value.position != default(Net.Vector3))
            {
                ByteHelper.SetBit(ref bits[0], 4, true);
                SerializeCache<Net.Vector3>.Serialize.Write(value.position, stream);
            }

            if (value.rotation != default(Net.Quaternion))
            {
                ByteHelper.SetBit(ref bits[0], 5, true);
                SerializeCache<Net.Quaternion>.Serialize.Write(value.rotation, stream);
            }

            if (value.direction != default(Net.Vector3))
            {
                ByteHelper.SetBit(ref bits[0], 6, true);
                SerializeCache<Net.Vector3>.Serialize.Write(value.direction, stream);
            }

            if (value.identity != 0)
            {
                ByteHelper.SetBit(ref bits[0], 7, true);
                stream.Write(value.identity);
            }

            if (value.uid != 0)
            {
                ByteHelper.SetBit(ref bits[0], 8, true);
                stream.Write(value.uid);
            }

            if (value.index != 0)
            {
                ByteHelper.SetBit(ref bits[1], 1, true);
                stream.Write(value.index);
            }

            if (value.index1 != 0)
            {
                ByteHelper.SetBit(ref bits[1], 2, true);
                stream.Write(value.index1);
            }

            if (value.index2 != 0)
            {
                ByteHelper.SetBit(ref bits[1], 3, true);
                stream.Write(value.index2);
            }

            if (value.index3 != 0)
            {
                ByteHelper.SetBit(ref bits[1], 4, true);
                stream.Write(value.index3);
            }

            if (!string.IsNullOrEmpty(value.name))
            {
                ByteHelper.SetBit(ref bits[1], 5, true);
                stream.Write(value.name);
            }

            if (value.actorType != 0U)
            {
                ByteHelper.SetBit(ref bits[1], 6, true);
                stream.Write(value.actorType);
            }

            if (value.target != 0)
            {
                ByteHelper.SetBit(ref bits[1], 7, true);
                stream.Write(value.target);
            }

            if (value.buffer != null)
            {
                ByteHelper.SetBit(ref bits[1], 8, true);
                stream.Write(value.buffer);
            }

        }

        public Net.Share.Operation Read(ISegment stream)
        {
            var value = new Net.Share.Operation();
            Read(ref value, stream);
            return value;
        }

        public unsafe void Read(ref Net.Share.Operation value, ISegment stream)
        {
            var bits = stream.ReadPtr(2);

            if (ByteHelper.GetBit(bits[0], 1))
                value.cmd = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 2))
                value.cmd1 = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 3))
                value.cmd2 = stream.ReadByte();

            if (ByteHelper.GetBit(bits[0], 4))
                value.position = SerializeCache<Net.Vector3>.Serialize.Read(stream);

            if (ByteHelper.GetBit(bits[0], 5))
                value.rotation = SerializeCache<Net.Quaternion>.Serialize.Read(stream);

            if (ByteHelper.GetBit(bits[0], 6))
                value.direction = SerializeCache<Net.Vector3>.Serialize.Read(stream);

            if (ByteHelper.GetBit(bits[0], 7))
                value.identity = stream.ReadInt64();

            if (ByteHelper.GetBit(bits[0], 8))
                value.uid = stream.ReadInt64();

            if (ByteHelper.GetBit(bits[1], 1))
                value.index = stream.ReadInt32();

            if (ByteHelper.GetBit(bits[1], 2))
                value.index1 = stream.ReadInt32();

            if (ByteHelper.GetBit(bits[1], 3))
                value.index2 = stream.ReadInt32();

            if (ByteHelper.GetBit(bits[1], 4))
                value.index3 = stream.ReadInt32();

            if (ByteHelper.GetBit(bits[1], 5))
                value.name = stream.ReadString();

            if (ByteHelper.GetBit(bits[1], 6))
                value.actorType = stream.ReadUInt32();

            if (ByteHelper.GetBit(bits[1], 7))
                value.target = stream.ReadInt64();

            if (ByteHelper.GetBit(bits[1], 8))
                value.buffer = stream.ReadByteArray();

        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Share.Operation)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct NetShareOperationArrayBind : ISerialize<Net.Share.Operation[]>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<Net.Share.Operation[]>.Serialize = this;
        }

        public void Write(Net.Share.Operation[] value, ISegment stream)
        {
            int count = value.Length;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetShareOperationBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public Net.Share.Operation[] Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new Net.Share.Operation[count];
            if (count == 0) return value;
            var bind = new NetShareOperationBind();
            for (int i = 0; i < count; i++)
                value[i] = bind.Read(stream);
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((Net.Share.Operation[])value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}

namespace Binding
{
    public readonly struct SystemCollectionsGenericListNetShareOperationBind : ISerialize<System.Collections.Generic.List<Net.Share.Operation>>, ISerialize
    {
        public void Bind()
        {
            SerializeCache<System.Collections.Generic.List<Net.Share.Operation>>.Serialize = this;
        }

        public void Write(System.Collections.Generic.List<Net.Share.Operation> value, ISegment stream)
        {
            int count = value.Count;
            stream.Write(count);
            if (count == 0) return;
            var bind = new NetShareOperationBind();
            foreach (var value1 in value)
                bind.Write(value1, stream);
        }

        public System.Collections.Generic.List<Net.Share.Operation> Read(ISegment stream)
        {
            var count = stream.ReadInt32();
            var value = new System.Collections.Generic.List<Net.Share.Operation>(count);
            if (count == 0) return value;
            var bind = new NetShareOperationBind();
            for (int i = 0; i < count; i++)
                value.Add(bind.Read(stream));
            return value;
        }

        public void WriteValue(object value, ISegment stream)
        {
            Write((System.Collections.Generic.List<Net.Share.Operation>)value, stream);
        }

        public object ReadValue(ISegment stream)
        {
            return Read(stream);
        }
    }
}
