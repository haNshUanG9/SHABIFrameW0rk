using System;
using System.Collections.Generic;
using Net.Helper;
using Net.Share;
using Net.System;

namespace Net.Serialize
{
    /// <summary>
    /// 快速序列化2接口--动态匹配
    /// </summary>
    public interface ISerialize
    {
        /// <summary>
        /// 绑定静态序列化缓存
        /// </summary>
        void Bind();
        /// <summary>
        /// 序列化写入
        /// </summary>
        /// <param name="value"></param>
        /// <param name="stream"></param>
        void WriteValue(object value, ISegment stream);
        /// <summary>
        /// 反序列化读取
        /// </summary>
        /// <param name="stream"></param>
        object ReadValue(ISegment stream);
    }

    /// <summary>
    /// 快速序列化2接口---类型匹配
    /// </summary>
    public interface ISerialize<T> : ISerialize
    {
        /// <summary>
        /// 序列化写入
        /// </summary>
        /// <param name="value"></param>
        /// <param name="stream"></param>
        void Write(T value, ISegment stream);
        /// <summary>
        /// 反序列化读取
        /// </summary>
        /// <param name="stream"></param>
        T Read(ISegment stream);
    }

    /// <summary>
    /// 类型绑定查找收集接口
    /// </summary>
    public interface IBindingType
    {
        /// <summary>
        /// 收集的绑定类型列表
        /// </summary>
        Dictionary<Type, Type> BindTypes { get; }
    }

    /// <summary>
    /// 绑定入口类型，Unity编辑器工具使用
    /// </summary>
    public interface IBindingEntryType
    {
        /// <summary>
        /// 要绑定的类型列表
        /// </summary>
        List<Type> BindTypes { get; }
    }

    /// <summary>
    /// 序列化缓存
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public static class SerializeCache<T>
    {
        /// <summary>
        /// 序列化绑定实例
        /// </summary>
        public static ISerialize<T> Serialize;
    }

    /// <summary>
    /// 类型绑定序列化器 —— 类型ID按类型全名算的 CRCU32, 双端自洽, 与生成绑定类的顺序无关。
    /// 注册表(类型↔ID↔序列化实例)与序列化/反序列化的读写逻辑都在此类。
    /// </summary>
    public class BindingSerializer : StringValueParser
    {
        private static readonly FastDictionary<uint, Type> HashToTypeDict = new();
        private static readonly FastDictionary<Type, uint> TypeToHashDict = new();
        private static readonly FastDictionary<Type, ISerialize> TypeToSerializeDict = new();
        private static readonly FastDictionary<Type, Type> BindTypes = new();

        static BindingSerializer()
        {
            Init();
        }

        /// <summary>
        /// 初始化类型绑定注册表: 清空后先注册基础类型, 再注册各程序集的绑定接口
        /// </summary>
        public static bool Init()
        {
            HashToTypeDict.Clear();
            TypeToHashDict.Clear();
            TypeToSerializeDict.Clear();
            BindTypes.Clear();
            RegisterBaseTypes();
            RegisterBindInterfaces();
            return true;
        }

        /// <summary>
        /// 注册网络基本类型， int，float，bool，string......
        /// </summary>
        public static void RegisterBaseTypes()
        {
            RegisterBaseType<byte>();
            RegisterBaseType<sbyte>();
            RegisterBaseType<bool>();
            RegisterBaseType<short>();
            RegisterBaseType<ushort>();
            RegisterBaseType<char>();
            RegisterBaseType<int>();
            RegisterBaseType<uint>();
            RegisterBaseType<float>();
            RegisterBaseType<long>();
            RegisterBaseType<ulong>();
            RegisterBaseType<double>();
            RegisterBaseType<string>();
            RegisterBaseType<decimal>();
            RegisterBaseType<DateTime>();
            RegisterBaseType<TimeSpan>();
            RegisterBaseType<DateTimeOffset>();
            RegisterBaseType<DBNull>();
        }

        /// <summary>
        /// 添加可序列化的参数类型, 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <typeparam name="T">要添加的网络类型</typeparam>
        public static void AddSerializeType<T>()
        {
            AddSerializeType(typeof(T));
        }

        /// <summary>
        /// 添加所有可序列化的类型, 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <param name="types"></param>
        public static void AddSerializeType3s(Type[] types)
        {
            foreach (var type in types)
            {
                if (type.IsGenericType)
                    AddSerializeType(type);
                else
                    AddSerializeType3(type);
            }
        }

        /// <summary>
        /// 添加可序列化的3个参数类型(T类,T类数组,T类List泛型), 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <typeparam name="T">要添加的网络类型</typeparam>
        public static void AddSerializeType3<T>() => AddSerializeType3(typeof(T));

        /// <summary>
        /// 添加可序列化的3个参数类型(T类,T类数组,T类List泛型), 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        public static void AddSerializeType3(Type type)
        {
            AddSerializeType(type);
            AddSerializeType(Array.CreateInstance(type, 0).GetType());
            AddSerializeType(typeof(List<>).MakeGenericType(type));
        }

        /// <summary>
        /// 添加可序列化的参数类型, 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <param name="type">要添加的网络类型</param>
        public static void AddSerializeType(Type type)
        {
            if (TypeToSerializeDict.ContainsKey(type))
                throw new Exception($"已经添加{type}键，不需要添加了!");
            if (type.IsArray)
            {
                var itemType = type.GetArrayItemType();
                if (itemType.IsEnum)
                {
                    RegisterBaseArrayType(type, itemType);
                    return;
                }
            }
            else if (type.IsGenericType)
            {
                var arguments = type.GenericTypeArguments;
                if (arguments.Length == 1)
                {
                    var itemType = arguments[0];
                    if (itemType.IsEnum)
                    {
                        RegisterBaseListType(type, itemType);
                        return;
                    }
                }
            }
            else if (type.IsEnum)
            {
                RegisterBaseType(type);
                return;
            }
            if (!BindTypes.TryGetValue(type, out Type bindType))
                throw new Exception($"类型{type}尚未实现绑定类型,请使用工具生成绑定类型!");
            var serialize = Activator.CreateInstance(bindType) as ISerialize;
            serialize.Bind();
            var hashType = type.ToString().CRCU32();//类型ID改成按类型全名算的CRCU32: 双端自洽, 与两端生成绑定类的顺序无关(原来取bind的顺序号, 谁多绑一个类型后面全体错位)
            HashToTypeDict.Add(hashType, type);
            TypeToHashDict.Add(type, hashType);
            TypeToSerializeDict.Add(type, serialize);
        }

        private static void RegisterBaseType<T>()
        {
            RegisterBaseType(typeof(T));
            RegisterBaseArrayType(typeof(T[]), typeof(T));
            RegisterBaseListType(typeof(List<T>), typeof(T));
        }

        private static void RegisterBaseType(Type type)
        {
            if (TypeToSerializeDict.ContainsKey(type))
                return;
            Type bindType;
            if (type.IsEnum)
            {
                bindType = typeof(Binding.SystemEnumBind<>).MakeGenericType(type);
            }
            else
            {
                var typeName = "Binding." + type.ToString().Replace(".", "") + "Bind";
                bindType = AssemblyHelper.GetTypeNotOptimized(typeName);
            }
            var serialize = Activator.CreateInstance(bindType) as ISerialize;
            serialize.Bind();
            var hashType = type.ToString().CRCU32();//类型ID改成按类型全名算的CRCU32: 双端自洽, 与两端生成绑定类的顺序无关(原来取bind的顺序号, 谁多绑一个类型后面全体错位)
            HashToTypeDict.Add(hashType, type);
            TypeToHashDict.Add(type, hashType);
            TypeToSerializeDict.Add(type, serialize);
        }

        private static void RegisterBaseArrayType(Type type, Type itemType)
        {
            if (TypeToSerializeDict.ContainsKey(type))
                return;
            Type bindType;
            if (itemType.IsEnum)
            {
                bindType = typeof(Binding.SystemEnumArrayBind<>).MakeGenericType(itemType);
            }
            else
            {
                var typeName = "Binding." + type.ToString().Replace(".", "").Replace("[]", "") + "ArrayBind";
                bindType = AssemblyHelper.GetTypeNotOptimized(typeName);
            }
            var serialize = Activator.CreateInstance(bindType) as ISerialize;
            serialize.Bind();
            var hashType = type.ToString().CRCU32();//类型ID改成按类型全名算的CRCU32: 双端自洽, 与两端生成绑定类的顺序无关(原来取bind的顺序号, 谁多绑一个类型后面全体错位)
            HashToTypeDict.Add(hashType, type);
            TypeToHashDict.Add(type, hashType);
            TypeToSerializeDict.Add(type, serialize);
        }

        private static void RegisterBaseListType(Type type, Type itemType)
        {
            if (TypeToSerializeDict.ContainsKey(type))
                return;
            Type bindType;
            if (itemType.IsEnum)
            {
                bindType = typeof(Binding.SystemCollectionsGenericListSystemEnumBind<>).MakeGenericType(itemType);
            }
            else
            {
                var typeName = AssemblyHelper.GetCodeTypeName(type.ToString());
                typeName = typeName.Replace(".", "").Replace("+", "").Replace("<", "").Replace(">", "");
                typeName = "Binding." + typeName + "Bind";
                bindType = AssemblyHelper.GetTypeNotOptimized(typeName);
            }
            var serialize = Activator.CreateInstance(bindType) as ISerialize;
            serialize.Bind();
            var hashType = type.ToString().CRCU32();//类型ID改成按类型全名算的CRCU32: 双端自洽, 与两端生成绑定类的顺序无关(原来取bind的顺序号, 谁多绑一个类型后面全体错位)
            HashToTypeDict.Add(hashType, type);
            TypeToHashDict.Add(type, hashType);
            TypeToSerializeDict.Add(type, serialize);
        }

        public static void RegisterBindInterfaces()
        {
            var bindTypes = new List<IBindingType>();
            AssemblyHelper.GetAssemblies(assembly => 
            {
                var type = assembly.GetType("Binding.BindingType");
                if (type != null)
                {
                    var bindObj = (IBindingType)Activator.CreateInstance(type);
                    bindTypes.Add(bindObj);
                }
            });
            foreach (var bindObj in bindTypes)
            {
                foreach (var bindType in bindObj.BindTypes)
                {
                    BindTypes.Add(bindType.Key, bindType.Value);
                    AddSerializeType(bindType.Key);
                }
            }
        }

        /// <summary>
        /// 添加可序列化的参数类型, 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <param name="types"></param>
        public static void AddSerializeType(params Type[] types)
        {
            foreach (Type type in types)
            {
                AddSerializeType(type);
            }
        }

        public static ISegment SerializeObject<T>(in T value)
        {
            var stream = BufferPool.Take();
            SerializeObject(value, stream);
            stream.Flush();
            return stream;
        }

        public static void SerializeObject<T>(in T value, ISegment stream)
        {
            try
            {
                var serialize = SerializeCache<T>.Serialize;
                if (serialize == null)
                    throw new Exception($"请注册或绑定:{typeof(T)}类型后才能序列化!");
                serialize.Write(value, stream);
            }
            catch (Exception ex)
            {
                stream.Position = 0;
                NDebug.LogError("序列化:" + value + "出错 详细信息:" + ex);
            }
        }

        public static ISegment SerializeObject(object value)
        {
            var stream = BufferPool.Take();
            SerializeObject(value, stream);
            stream.Count = stream.Position;
            return stream;
        }

        public static void SerializeObject(object value, ISegment stream)
        {
            try
            {
                var type = value.GetType();
                if (TypeToSerializeDict.TryGetValue(type, out ISerialize bind))
                    bind.WriteValue(value, stream);
                else throw new Exception($"请注册或绑定:{type}类型后才能序列化!");
            }
            catch (Exception ex)
            {
                stream.Position = 0;
                NDebug.LogError("序列化:" + value + "出错 详细信息:" + ex);
            }
        }

        public static T DeserializeObject<T>(ISegment segment, bool isPush = true)
        {
            var serialize = SerializeCache<T>.Serialize;
            if (serialize == null)
                throw new Exception($"请注册或绑定:{typeof(T)}类型后才能序列化!");
            T value = serialize.Read(segment);
            if (isPush) BufferPool.Push(segment);
            return value;
        }

        public static object DeserializeObject(Type type, ISegment segment, bool isPush = true)
        {
            if (TypeToSerializeDict.TryGetValue(type, out ISerialize bind))
            {
                object value = bind.ReadValue(segment);
                if (isPush) BufferPool.Push(segment);
                return value;
            }
            throw new Exception($"请注册或绑定:{type}类型后才能反序列化!");
        }

        /// <summary>
        /// 索引取类型
        /// </summary>
        /// <param name="typeIndex"></param>
        /// <returns></returns>
        private static Type GetTypeByIndex(uint typeIndex)
        {
            if (HashToTypeDict.TryGetValue(typeIndex, out Type type))
                return type;
            return null;
        }

        /// <summary>
        /// 类型取索引
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        private static uint GetTypeIndex(Type type)
        {
            if (TypeToHashDict.TryGetValue(type, out uint typeHash))
                return typeHash;
            throw new KeyNotFoundException($"没有注册[{type}]类为序列化对象, 请使用序列化生成工具生成{type}绑定类! (如果是基类,请联系作者修复!谢谢)");
        }

        public static byte[] SerializeModel(IRpcModel model)
        {
            var segment = BufferPool.Take();
            SerializeModel(segment, model);
            return segment.ToArray(true);
        }

        public static bool SerializeModel(ISegment segment, IRpcModel model)
        {
            try
            {
                segment.Write(model.Protocol);
                segment.Write(model.Pars.Length);
                foreach (var obj in model.Pars)
                {
                    Type type;
                    if (obj == null)
                    {
                        type = typeof(DBNull);
                        segment.Write(GetTypeIndex(type));
                        continue;
                    }
                    type = obj.GetType();
                    segment.Write(GetTypeIndex(type));
                    if (TypeToSerializeDict.TryGetValue(type, out ISerialize bind))
                        bind.WriteValue(obj, segment);
                    else throw new Exception($"请注册或绑定:{type}类型后才能序列化!");
                }
                return true;
            }
            catch (Exception ex)
            {
                var func = RPCExtensions.GetFunc(model.Protocol);
                NDebug.LogError($"序列化:{func}出错,如果提示为索引溢出,你可以在Call或者Response方法直接设置serialize参数为true 详情:{ex}");
                return false;
            }
        }

        public static bool DeserializeModel(ISegment segment, IRpcModel model, bool isPush = true)
        {
            try
            {
                model.Protocol = segment.ReadUInt32();
                var count = segment.ReadInt32();
                model.Pars = new object[count];
                for (int i = 0; i < count; i++)
                {
                    var typeIndex = segment.ReadUInt32();
                    var type = GetTypeByIndex(typeIndex);
                    if (type == null)
                        return false;
                    if (type == typeof(DBNull))
                        continue;
                    model.Pars[i] = DeserializeObject(type, segment, false);
                }
                if (isPush)
                    BufferPool.Push(segment);
                return true;
            }
            catch (Exception ex)
            {
                var func = RPCExtensions.GetFunc(model.Protocol);
                NDebug.LogError($"反序列化:{func}出错:{ex}");
                return false;
            }
        }
    }
}