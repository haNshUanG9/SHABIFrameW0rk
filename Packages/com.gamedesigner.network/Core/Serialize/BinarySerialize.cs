using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
#if SERVICE
using Microsoft.CSharp.RuntimeBinder;
using Binder = Microsoft.CSharp.RuntimeBinder.Binder;
#endif
using Net.Share;
using Net.System;
using Net.Helper;

namespace Net.Serialize
{
    public class CollectionConvertBase
    {
        public virtual void Convert(object obj, IList array) { }
    }
    public class CollectionConvert<T> : CollectionConvertBase
    {
        public override void Convert(object obj, IList array)
        {
            if (obj is ICollection<T> collection)
                for (int i = 0; i < array.Count; i++)
                    collection.Add((T)array[i]);
        }
    }

    /// <summary>
    /// 二进制序列化类型
    /// </summary>
    public class BinarySerialize
    {
        private readonly FastDictionary<Type, string[]> serializeOnly = new();
        private readonly FastDictionary<Type, string[]> serializeIgnore = new();
        private readonly FastDictionary<Type, Member[]> serializeMap = new()
        {
            { typeof(byte), new Member[] { new() { Type = typeof(byte), IsPrimitive = true, TypeCode = TypeCode.Byte } } },
            { typeof(sbyte), new Member[] { new() { Type = typeof(sbyte), IsPrimitive = true, TypeCode = TypeCode.SByte } } },
            { typeof(bool), new Member[] { new() { Type = typeof(bool), IsPrimitive = true, TypeCode = TypeCode.Boolean } } },
            { typeof(short), new Member[] { new() { Type = typeof(short), IsPrimitive = true, TypeCode = TypeCode.Int16 } } },
            { typeof(ushort), new Member[] { new() { Type = typeof(ushort), IsPrimitive = true, TypeCode = TypeCode.UInt16 } } },
            { typeof(char), new Member[] { new() { Type = typeof(char), IsPrimitive = true, TypeCode = TypeCode.Char } } },
            { typeof(int), new Member[] { new() { Type = typeof(int), IsPrimitive = true, TypeCode = TypeCode.Int32 } } },
            { typeof(uint), new Member[] { new() { Type = typeof(uint), IsPrimitive = true, TypeCode = TypeCode.UInt32 } } },
            { typeof(long), new Member[] { new() { Type = typeof(long), IsPrimitive = true, TypeCode = TypeCode.Int64 } } },
            { typeof(ulong), new Member[] { new() { Type = typeof(ulong), IsPrimitive = true, TypeCode = TypeCode.UInt64 } } },
            { typeof(float), new Member[] { new() { Type = typeof(float), IsPrimitive = true, TypeCode = TypeCode.Single } } },
            { typeof(double), new Member[] { new() { Type = typeof(double), IsPrimitive = true, TypeCode = TypeCode.Double } } },
            { typeof(DateTime), new Member[] { new() { Type = typeof(DateTime), IsPrimitive = true, TypeCode = TypeCode.DateTime } } },
            { typeof(decimal), new Member[] { new() { Type = typeof(decimal), IsPrimitive = true, TypeCode = TypeCode.Decimal } } },
            { typeof(string), new Member[] { new() { Type = typeof(string), IsPrimitive = true, TypeCode = TypeCode.String } } },
        };
        private Type nonSerialized = typeof(NonSerialized);
        private Type serialized = typeof(Serialized);
        private bool recordFieldType;
        public bool RecordFieldType { get => recordFieldType; set => recordFieldType = value; }

        /// <summary>
        /// 初始化网络转换类型
        /// </summary>
        public bool Init()
        {
            serializeOnly.Clear();
            serializeIgnore.Clear();
            SpecialSerializeType();
            MakeNonSerializedAttribute<NonSerialized>();
            return true;
        }

        public void MakeSerializedAttribute<T>() where T : Attribute
        {
            serialized = typeof(T);
        }

        public void MakeNonSerializedAttribute<T>() where T : Attribute
        {
            nonSerialized = typeof(T);
        }

        public void SpecialSerializeType()
        {
            //特殊处理的类型
            AddSerializeType<Quaternion>(null, "eulerAngles");
            AddSerializeType<Rect>(new string[] { "x", "y", "width", "height" });
            AddSerializeType<Color>(null, "hex");
            AddSerializeType<Color32>(null, "hex");
#if UNITY_5_3_OR_NEWER // Unity 类型只存在于 Unity 运行时
            AddSerializeType<UnityEngine.Quaternion>(null, "eulerAngles");
            AddSerializeType<UnityEngine.Rect>(new string[] { "x", "y", "width", "height" });
            AddSerializeType<UnityEngine.Color>(null, "hex");
            AddSerializeType<UnityEngine.Color32>(null, "hex");
#endif
        }

        /// <summary>
        /// 添加可序列化的参数类型
        /// </summary>
        /// <typeparam name="T">序列化的类型</typeparam>
        /// <param name="onlyFields">只序列化的字段名称列表</param>
        /// <param name="ignoreFields">不序列化的字段名称列表</param>
        public void AddSerializeType<T>(string[] onlyFields = default, params string[] ignoreFields)
        {
            AddSerializeType(typeof(T), onlyFields, ignoreFields);
        }

        /// <summary>
        /// 添加可序列化的参数类型, 网络参数类型 如果不进行添加将不会被序列化,反序列化
        /// </summary>
        /// <param name="type">序列化的类型</param>
        /// <param name="onlyFields">只序列化的字段名称列表</param>
        /// <param name="ignoreFields">不序列化的字段名称列表</param>
        public void AddSerializeType(Type type, string[] onlyFields = default, params string[] ignoreFields)
        {
            serializeOnly[type] = onlyFields;
            serializeIgnore[type] = ignoreFields;
            GetMembers(type);
        }

        /// <summary>
        /// 读取索引取类型
        /// </summary>
        /// <param name="segment"></param>
        /// <returns></returns>
        public virtual Type ReadHashToType(ISegment segment)
        {
            var hash = segment.ReadUInt32();
            return AssemblyHelper.GetHashType(hash);
        }

        /// <summary>
        /// 写入类型取索引
        /// </summary>
        /// <param name="segment"></param>
        /// <param name="type"></param>
        /// <exception cref="KeyNotFoundException"></exception>
        public virtual void WriteTypeToHash(ISegment segment, Type type)
        {
            var hash = AssemblyHelper.GetHashType(type);
            if (hash > 0U)
                segment.Write(hash);
            else
                throw new KeyNotFoundException($"未计算[{type}]类的哈希值, 请在Main方法使用AssemblyHelper.AddHashType(typeof({type}))进行计算类型哈希值!");
        }

        /// <summary>
        /// 序列化数组实体
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="array"></param>
        /// <param name="itemType"></param>
        /// <param name="recordType"></param>
        private void WriteArray(ISegment stream, IList array, Type itemType, bool recordType)
        {
            int len = array.Count;
            stream.Write(len); //必须记录长度 因为它的值不是null 而是 XX[0] 或者 List<XX>()
            if (len == 0)
                return;
            var bitLen = ((len - 1) / 8) + 1;
            var bits = new byte[bitLen];
            int strPos = stream.Position;
            stream.Write(bits, 0, bitLen);
            for (int i = 0; i < len; i++)
            {
                var arr1 = array[i];
                int bitInx1 = i % 8;
                int bitPos = i / 8;
                if (arr1 == null)
                    continue;
                ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true);
                if (recordType)
                {
                    itemType = arr1.GetType();
                    WriteTypeToHash(stream, itemType);
                }
                WriteObject(stream, itemType, arr1, recordType);
            }
            int strLen = stream.Position;
            stream.Position = strPos;
            stream.Write(bits, 0, bitLen);
            stream.Position = strLen;
        }

        /// <summary>
        /// 反序列化数组
        /// </summary>
        /// <param name="segment"></param>
        /// <param name="array"></param>
        /// <param name="itemType"></param>
        /// <param name="recordType"></param>
        private void ReadArray(ISegment segment, ref IList array, Type itemType, bool recordType)
        {
            if (array.Count == 0) //如果长度是0就不需要读取字段位字节了
                return;
            var bitLen = ((array.Count - 1) / 8) + 1;
            byte[] bits = segment.Read(bitLen);
            for (int i = 0; i < array.Count; i++)
            {
                int bitInx1 = i % 8;
                int bitPos = i / 8;
                if (!ByteHelper.GetBit(bits[bitPos], (byte)(++bitInx1)))
                    continue;
                if (recordType)
                    itemType = ReadHashToType(segment);
                array[i] = ReadObject(segment, itemType, recordType);
            }
        }

        public bool SerializeModel(ISegment segment, IRpcModel model, bool recordType = false)
        {
            try
            {
                segment.Write(model.Protocol);
                SerializeParames(segment, model.Pars, recordType);
                return true;
            }
            catch (Exception ex)
            {
                var func = RPCExtensions.GetFunc(model.Protocol);
                NDebug.LogError($"序列化:{func}出错,如果提示为索引溢出,你可以在Call或者Response方法直接设置serialize参数为true 详情:{ex}");
                return false;
            }
        }

        public void SerializeParames(ISegment segment, object[] parames, bool recordType = false)
        {
            segment.Write(parames.Length);
            foreach (var value in parames)
            {
                Type type;
                if (value == null)
                {
                    type = typeof(DBNull);
                    WriteTypeToHash(segment, type);
                    continue;
                }
                type = value.GetType();
                WriteTypeToHash(segment, type);
                WriteObject(segment, type, value, recordType);
            }
        }

        /// <summary>
        /// 序列化
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="recordType">是否记录类型</param>
        /// <returns></returns>
        public ISegment Serialize(object obj, bool recordType = false)
        {
            var stream = BufferPool.Take();
            try
            {
                if (obj == null)
                    return default;
                var type = obj.GetType();
                WriteTypeToHash(stream, type);
                WriteObject(stream, type, obj, recordType);
            }
            catch (Exception ex)
            {
                NDebug.LogError("序列化:" + obj + "出错 详细信息:" + ex);
            }
            finally
            {
                stream.Count = stream.Position;
            }
            return stream;
        }

        /// <summary>
        /// 序列化对象, 不记录反序列化类型
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="recordType"></param>
        /// <returns></returns>
        public ISegment SerializeObject(object obj, bool recordType = false)
        {
            var stream = BufferPool.Take();
            SerializeObject(stream, obj, recordType);
            stream.Position = 0;
            return stream;
        }

        /// <summary>
        /// 序列化对象, 不记录反序列化类型
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="obj"></param>
        /// <param name="recordType"></param>
        /// <returns></returns>
        public bool SerializeObject(ISegment stream, object obj, bool recordType = false)
        {
            try
            {
                if (obj == null)
                    return false;
                var type = obj.GetType();
                if (recordType)
                    WriteTypeToHash(stream, type);
                WriteObject(stream, type, obj, recordType);
                return true;
            }
            catch (Exception ex)
            {
                NDebug.LogError("序列化:" + obj + "出错 详细信息:" + ex);
                return false;
            }
            finally
            {
                stream.Count = stream.Position;
            }
        }

        private class Member
        {
            internal string Name;
            internal bool IsPrimitive;
            internal bool IsEnum;
            internal bool IsArray;
            internal bool IsGenericType;
            internal Type Type;
            internal TypeCode TypeCode;
            internal Type ItemType;
            internal Type ItemType1;
            internal bool IsPrimitive1, IsPrimitive2;
            internal Type[] ItemTypes;
            internal object defaultV;
            internal bool Intricate;
#if !SERVICE
            internal Func<object, object> getValue;
            internal Action<object, object> setValue;
#endif
            internal CollectionConvertBase convertMethod;

            internal virtual object GetValue(object obj)
            {
                return obj;
            }

            internal virtual void SetValue(ref object obj, object value)
            {
                obj = value;
            }

            internal virtual void SetAction(object getter, object setter)
            {
            }

            public override string ToString()
            {
                return $"{Name} {Type}";
            }

            internal void ConvertValue(object array1, IList array)
            {
                if (convertMethod == null)
                    convertMethod = (CollectionConvertBase)Activator.CreateInstance(typeof(CollectionConvert<>).MakeGenericType(ItemType)); //如果在il2cpp报错,需要自己hook类型
                convertMethod.Convert(array1, array);
            }
        }
#if SERVICE
        private class FPMember<T> : Member
        {
            internal CallSite<Func<CallSite, object, object>> getValueCall;
            internal CallSite<Func<CallSite, object, T, object>> setValueCall;
            internal override object GetValue(object obj)
            {
                return getValueCall.Target(getValueCall, obj);
            }
            internal override void SetValue(ref object obj, object value)
            {
                setValueCall.Target(setValueCall, obj, (T)value);
            }
            internal override void SetAction(object getter, object setter)
            {
                getValueCall = getter as CallSite<Func<CallSite, object, object>>;
                setValueCall = setter as CallSite<Func<CallSite, object, T, object>>;
            }
        }
        private class FPArrayMember<T> : Member
        {
            internal CallSite<Func<CallSite, object, object>> getValueCall;
            internal CallSite<Func<CallSite, object, T[], object>> setValueCall;
            internal override object GetValue(object obj)
            {
                return getValueCall.Target(getValueCall, obj);
            }
            internal override void SetValue(ref object obj, object value)
            {
                setValueCall.Target(setValueCall, obj, (T[])value);
            }
            internal override void SetAction(object getter, object setter)
            {
                getValueCall = getter as CallSite<Func<CallSite, object, object>>;
                setValueCall = setter as CallSite<Func<CallSite, object, T[], object>>;
            }
        }
#else
        private class FPMember : Member
        {
            internal override object GetValue(object obj)
            {
                return getValue(obj);
            }
            internal override void SetValue(ref object obj, object value)
            {
                setValue(obj, value);
            }
        }
#endif
        private Member[] GetMembers(Type type)
        {
            if (!serializeMap.TryGetValue(type, out Member[] members2))
            {
                var members1 = new List<Member>();
                if (type.IsArray || type.IsGenericType)
                {
                    var member1 = GetFPMember(null, type, type.FullName, false);
                    members1.Add(member1);
                }
                else
                {
                    var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                    var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    var members = new List<MemberInfo>(fields);
                    members.AddRange(properties);
                    if (!serializeOnly.TryGetValue(type, out var onlys))
                        onlys = new string[0];
                    else if (onlys == null)
                        onlys = new string[0];
                    if (!serializeIgnore.TryGetValue(type, out var ignores))
                        ignores = new string[0];
                    foreach (var member in members)
                    {
                        if (member.GetCustomAttribute(nonSerialized) != null)
                            continue;
                        if (onlys.Length != 0 && !onlys.Contains(member.Name))
                            continue;
                        if (ignores.Contains(member.Name))
                            continue;
                        Member member1;
                        if (member.MemberType == MemberTypes.Field)
                        {
                            var field = member as FieldInfo;
                            if (field.IsInitOnly) //只读字段不进行序列化
                                continue;
                            var fType = field.FieldType;
                            if (member.GetCustomAttribute(serialized) != null)
                                goto J;
                            if (fType.IsArray)
                            {
                                var arrItemType = fType.GetArrayItemType();
                                if (arrItemType == null)
                                    continue;
                                if (!CanSerialized(arrItemType))
                                    continue;
                            }
                            else if (fType.IsGenericType)
                            {
                                if (fType.GenericTypeArguments.Length == 1)
                                {
                                    var listType = fType.GenericTypeArguments[0];
                                    if (!CanSerialized(listType))
                                        continue;
                                }
                                else if (fType.GenericTypeArguments.Length == 2)
                                {
                                    var keyType = fType.GenericTypeArguments[0];
                                    var valueType = fType.GenericTypeArguments[1];
                                    if (!CanSerialized(keyType))
                                        continue;
                                    if (!CanSerialized(valueType))
                                        continue;
                                }
                            }
                            else
                            {
                                if (!CanSerialized(fType))
                                    continue;
                            }
                        J:
                            member1 = GetFPMember(type, fType, field.Name, true);
#if !SERVICE
                            member1.getValue = field.GetValue;
                            member1.setValue = field.SetValue;
#endif
                            members1.Add(member1);
                        }
                        else if (member.MemberType == MemberTypes.Property)
                        {
                            var property = member as PropertyInfo;
                            if (!property.CanRead || !property.CanWrite)
                                continue;
                            if (property.GetIndexParameters().Length > 0)
                                continue;
                            var pType = property.PropertyType;
                            if (member.GetCustomAttribute(serialized) != null)
                                goto J;
                            if (pType.IsArray)
                            {
                                var arrItemType = pType.GetArrayItemType();
                                if (arrItemType == null)
                                    continue;
                                if (!CanSerialized(arrItemType))
                                    continue;
                            }
                            else if (pType.IsGenericType)
                            {
                                if (pType.GenericTypeArguments.Length == 1)
                                {
                                    var listType = pType.GenericTypeArguments[0];
                                    if (!CanSerialized(listType))
                                        continue;
                                }
                                else if (pType.GenericTypeArguments.Length == 2)
                                {
                                    var keyType = pType.GenericTypeArguments[0];
                                    var valueType = pType.GenericTypeArguments[1];
                                    if (!CanSerialized(keyType))
                                        continue;
                                    if (!CanSerialized(valueType))
                                        continue;
                                }
                            }
                            else
                            {
                                if (!CanSerialized(pType))
                                    continue;
                            }
                        J:
                            member1 = GetFPMember(type, pType, property.Name, true);
#if !SERVICE
                            member1.getValue = property.GetValue;
                            member1.setValue = property.SetValue;
#endif
                            members1.Add(member1);
                        }
                    }
                }
                members2 = members1.OrderBy(m => m.Name, StringComparer.Ordinal).ToArray(); //解决双端不一致问题 --解决web排序问题
                serializeMap.TryAdd(type, members2);
            }
            return members2;
        }

        private static bool CanSerialized(Type type)
        {
            if (type == typeof(Type) || type == typeof(object))
                return false;
            if (type.IsClass && type != typeof(string))
            {
                if (type.IsArray)
                {
                    var arrItemType = type.GetArrayItemType();
                    if (arrItemType == null)
                        return false;
                    return CanSerialized(arrItemType);
                }
                else if (type.IsGenericType)
                {
                    if (type.GenericTypeArguments.Length == 1)
                    {
                        var listType = type.GenericTypeArguments[0];
                        return CanSerialized(listType);
                    }
                    else if (type.GenericTypeArguments.Length == 2)
                    {
                        var keyType = type.GenericTypeArguments[0];
                        var valueType = type.GenericTypeArguments[1];
                        if (!CanSerialized(keyType))
                            return false;
                        if (!CanSerialized(valueType))
                            return false;
                    }
                }
                var constructors = type.GetConstructors();
                var hasConstructor = false;
                foreach (var constructor in constructors)
                {
                    if (constructor.GetParameters().Length == 0)
                    {
                        hasConstructor = true;
                        break;
                    }
                }
                if (!hasConstructor)
                    return false;
            }
#if !SERVICE
            if (type.IsSubclassOf(typeof(UnityEngine.Object)) || type == typeof(UnityEngine.Object))
                return false;
#endif
            return true;
        }

        private static Member GetFPMember(Type type, Type fpType, string Name, bool isClassField)
        {
            Member member;
#if SERVICE
            var getValueCall = CallSite<Func<CallSite, object, object>>.Create(Binder.GetMember(0, Name, type, new[]
                        {
                CSharpArgumentInfo.Create(0, null)
            }));
            var delegateType = typeof(Func<,,,>).MakeGenericType(typeof(CallSite), typeof(object), fpType, typeof(object));
            var setValueCall = CallSite.Create(delegateType, Binder.SetMember(0, Name, type, new[]
            {
                CSharpArgumentInfo.Create(0, null),
                CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
            }));
            var pm = typeof(FPMember<>).MakeGenericType(fpType);
            member = (Member)Activator.CreateInstance(pm);
#else
            if (!isClassField)
                member = new Member();
            else
                member = new FPMember();
#endif
            if (fpType.IsArray)
            {
                var itemType = fpType.GetArrayItemType();
#if SERVICE
                if (isClassField)
                {
                    pm = typeof(FPArrayMember<>).MakeGenericType(itemType);
                    member = (Member)Activator.CreateInstance(pm);
                    delegateType = typeof(Func<,,,>).MakeGenericType(typeof(CallSite), typeof(object), fpType, typeof(object));
                    setValueCall = CallSite.Create(delegateType, Binder.SetMember(0, Name, type, new[]
                    {
                        CSharpArgumentInfo.Create(0, null),
                        CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.UseCompileTimeType, null)
                    }));
                }
                else
                {
                    member = new Member();
                    getValueCall = null;
                    setValueCall = null;
                }
#endif
                member.ItemType = itemType;
                member.IsPrimitive1 = Type.GetTypeCode(itemType) != TypeCode.Object;
            }
            else if (fpType.IsGenericType)
            {
#if SERVICE
                if (!isClassField)
                {
                    member = new Member();
                    getValueCall = null;
                    setValueCall = null;
                }
#endif
                if (fpType.GenericTypeArguments.Length == 1)
                {
                    var itemType = fpType.GenericTypeArguments[0];
                    member.ItemType = itemType;
                    member.Intricate = !fpType.IsInterfaceType(typeof(IList));
                    member.IsPrimitive1 = Type.GetTypeCode(itemType) != TypeCode.Object;
                }
                else if (fpType.GenericTypeArguments.Length == 2)
                {
                    var keyType = fpType.GenericTypeArguments[0];
                    var valueType = fpType.GenericTypeArguments[1];
                    member.ItemType = keyType;
                    member.ItemType1 = valueType;
                    member.IsPrimitive1 = Type.GetTypeCode(keyType) != TypeCode.Object;
                    if (valueType.IsArray)
                    {
                        var arrItemType = valueType.GetArrayItemType();
                        member.IsPrimitive2 = Type.GetTypeCode(arrItemType) != TypeCode.Object;
                        member.ItemTypes = new[] { arrItemType };
                    }
                    else if (valueType.IsGenericType && valueType.GenericTypeArguments.Length == 1)
                    {
                        var arrItemType = valueType.GenericTypeArguments[0];
                        member.IsPrimitive2 = Type.GetTypeCode(arrItemType) != TypeCode.Object;
                        member.ItemTypes = new[] { arrItemType };
                    }
                    else
                    {
                        member.IsPrimitive2 = Type.GetTypeCode(valueType) != TypeCode.Object;
                        member.ItemTypes = new[] { valueType };
                    }
                }
            }
#if SERVICE
            if (setValueCall != null && getValueCall != null)
                member.SetAction(getValueCall, setValueCall);
#endif
            var typeCode = Type.GetTypeCode(fpType);
            member.Name = Name;
            member.IsPrimitive = typeCode != TypeCode.Object;
            member.IsEnum = fpType.IsEnum;
            member.IsArray = fpType.IsArray;
            member.IsGenericType = fpType.IsGenericType;
            member.Type = fpType;
            member.TypeCode = typeCode;
            if (member.IsPrimitive)
            {
                if (fpType == typeof(string))
                    member.defaultV = null;
                else
                    member.defaultV = Activator.CreateInstance(member.Type);
            }
            return member;
        }

        /// <summary>
        /// 序列化对象
        /// </summary>
        /// <param name="segment"></param>
        /// <param name="type"></param>
        /// <param name="target"></param>
        /// <param name="recordType"></param>
        public void WriteObject(ISegment segment, Type type, object target, bool recordType)
        {
            var members = GetMembers(type);
            var bitLen = ((members.Length - 1) / 8) + 1;
            var bits = new byte[bitLen];
            var strPos = segment.Position;
            segment.Position += bitLen;
            for (byte i = 0; i < members.Length; i++)
            {
                var member = members[i];
                if (recordFieldType)
                    segment.Write(AssemblyHelper.GetHashType(member.Type));
                var value = member.GetValue(target);
                if (value == null)
                    continue;
                var bitInx1 = i % 8;
                var bitPos = i / 8;
                if (member.IsPrimitive)
                {
                    if (!value.Equals(member.defaultV))
                    {
                        segment.WriteValue(value);
                        ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true);
                    }
                }
                else if (member.IsEnum)
                {
                    var enumValue = value.GetHashCode();
                    if (enumValue == 0)
                        continue;
                    segment.Write(enumValue);
                    ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true);
                }
                else if (member.IsArray || member.IsGenericType)
                {
                    if (member.ItemType1 == null)
                    {
                        if (value is not IList array)
                        {
                            array = Activator.CreateInstance(typeof(List<>).MakeGenericType(member.ItemType)) as IList;
                            var array1 = value as IEnumerable;
                            var enumerator = array1.GetEnumerator();
                            while (enumerator.MoveNext())
                            {
                                array.Add(enumerator.Current);
                            }
                        }
                        ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true); //Count = 0也得记录, 因为它不是null, 而是XX[0] 或者 List<XX>(0)
                        if (member.IsPrimitive1)
                        {
                            if (array.Count == 0) //如果长度是0, 写入会报错!
                                segment.Write(0);
                            else if (member.IsArray)
                                segment.WriteArray(array);
                            else
                                segment.WriteList(array);
                        }
                        else WriteArray(segment, array, member.ItemType, recordType);
                    }
                    else
                    {
                        ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true); //Count = 0也得记录, 因为它不是null, 而是XX[0] 或者 List<XX>(0)
                        if (!member.IsPrimitive1)
                            throw new Exception("字典Key必须是基础类型！");
                        var dict = (IDictionary)value;
                        segment.Write(dict.Count);
                        var enumerator = dict.GetEnumerator();
                        while (enumerator.MoveNext())
                        {
                            segment.WriteValue(enumerator.Key);
                            if (member.ItemType1.IsArray && member.IsPrimitive2)
                            {
                                segment.WriteArray(enumerator.Value);
                            }
                            else if (member.ItemType1.IsGenericType && member.IsPrimitive2)
                            {
                                segment.WriteList(enumerator.Value);
                            }
                            else if (member.IsPrimitive2)
                            {
                                segment.WriteValue(enumerator.Value);
                            }
                            else
                            {
                                Type memberType;
                                if (recordType)
                                {
                                    memberType = enumerator.Value.GetType();
                                    WriteTypeToHash(segment, memberType);
                                }
                                else memberType = member.ItemType1;
                                WriteObject(segment, memberType, enumerator.Value, recordType);
                            }
                        }
                    }
                }
                else if (AssemblyHelper.GetHashType(member.Type) > 0U)
                {
                    ByteHelper.SetBit(ref bits[bitPos], bitInx1 + 1, true);
                    Type memberType;
                    if (recordType)
                    {
                        memberType = value.GetType();
                        WriteTypeToHash(segment, memberType);
                    }
                    else memberType = member.Type;
                    WriteObject(segment, memberType, value, recordType);
                }
                else throw new KeyNotFoundException($"未计算[{member.Type}]类的哈希值, 请在Main方法使用AssemblyHelper.AddHashType(typeof({member.Type}))进行计算类型哈希值!");
            }
            var strLen = segment.Position;
            segment.Position = strPos;
            segment.Write(bits, 0, bitLen);
            segment.Position = strLen;
        }

        public bool DeserializeModel(ISegment segment, IRpcModel model, bool recordType = false)
        {
            try
            {
                model.Protocol = segment.ReadUInt32();
                model.Pars = DeserializeParames(segment, recordType);
                return true;
            }
            catch (Exception ex)
            {
                var func = RPCExtensions.GetFunc(model.Protocol);
                NDebug.LogError($"反序列化:{func}出错:{ex}");
                return false;
            }
        }

        public object[] DeserializeParames(ISegment segment, bool recordType = false)
        {
            var count = segment.ReadInt32();
            var parames = new object[count];
            for (int i = 0; i < count; i++)
            {
                var type = ReadHashToType(segment);
                if (type == null)
                    return null;
                if (type == typeof(DBNull))
                    continue;
                parames[i] = ReadObject(segment, type, recordType);
            }
            return parames;
        }

        /// <summary>
        /// 反序列化
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="buffer"></param>
        /// <param name="index"></param>
        /// <param name="count"></param>
        /// <param name="recordType">序列化的类型字段是 object[]字段时, 可以帮你记录object的绝对类型</param>
        /// <returns></returns>
        public T DeserializeObject<T>(byte[] buffer, int index, int count, bool recordType = false)
        {
            var segment = BufferPool.NewSegment(buffer, index, count, false);
            return DeserializeObject<T>(segment, default, recordType);
        }

        /// <summary>
        /// 反序列化
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="segment"></param>
        /// <param name="isPush"></param>
        /// <param name="recordType"></param>
        /// <returns></returns>
        public T DeserializeObject<T>(ISegment segment, bool isPush = true, bool recordType = false)
        {
            return (T)DeserializeObject(segment, typeof(T), isPush, recordType);
        }

        /// <summary>
        /// 反序列化
        /// </summary>
        /// <typeparam name="T">基类或真实类对象</typeparam>
        /// <param name="segment"></param>
        /// <param name="type">派生类型</param>
        /// <param name="isPush"></param>
        /// <param name="recordType">记录类型?</param>
        /// <returns></returns>
        public T DeserializeObject<T>(ISegment segment, Type type, bool isPush = true, bool recordType = false)
        {
            return (T)DeserializeObject(segment, type, isPush, recordType);
        }

        /// <summary>
        /// 反序列化
        /// </summary>
        /// <param name="segment"></param>
        /// <param name="type"></param>
        /// <param name="isPush"></param>
        /// <param name="recordType"></param>
        /// <returns></returns>
        public object DeserializeObject(ISegment segment, Type type, bool isPush = true, bool recordType = false)
        {
            if (recordType) type = ReadHashToType(segment);
            var obj = ReadObject(segment, type, recordType);
            if (isPush) BufferPool.Push(segment);
            return obj;
        }

        public object Deserialize(ISegment segment, bool isPush = true, bool recordType = false)
        {
            object obj = null;
            if (segment.Position < segment.Offset + segment.Count)
            {
                var type = ReadHashToType(segment);
                if (type == null)
                    return obj;
                obj = ReadObject(segment, type, recordType);
            }
            if (isPush) BufferPool.Push(segment);
            return obj;
        }

        /// <summary>
        /// 反序列化实体对象
        /// </summary>
        /// <param name="segment"></param>
        /// <param name="type"></param>
        /// <param name="recordType"></param>
        /// <returns></returns>
        public object ReadObject(ISegment segment, Type type, bool recordType)
        {
            object obj;
            if (type == typeof(string)) obj = string.Empty;
            else if (type.IsArray) obj = default;
            else obj = Activator.CreateInstance(type);
            var members = GetMembers(type);
            var bitLen = ((members.Length - 1) / 8) + 1;
            var bits = segment.Read(bitLen);
            for (int i = 0; i < members.Length; i++)
            {
                var member = members[i];
                if (recordFieldType)
                {
                    var typeHash1 = segment.ReadUInt32();
                    var typeHash2 = AssemblyHelper.GetHashType(member.Type);
                    if (typeHash1 != typeHash2)
                    {
                        NDebug.LogError($"不一致的字段:{member.Name} 类型:{type}");
                        var type1 = AssemblyHelper.GetHashType(typeHash1);
                        var type1Members = GetMembers(type1);
                        var type2Members = GetMembers(member.Type);
                        if (type1Members.Length == type2Members.Length)
                        {
                            for (int x = 0; x < type1Members.Length; x++)
                            {
                                if (type1Members[x].Type != type2Members[x].Type)
                                {
                                    NDebug.LogError($"反序列化:{type}类型, 字段:{member} 前端和后端字段不一致!");
                                    return null;
                                }
                            }
                        }
                    }
                }
                int bitInx1 = i % 8;
                int bitPos = i / 8;
                if (!ByteHelper.GetBit(bits[bitPos], (byte)(++bitInx1)))
                    continue;
                if (member.IsPrimitive)//如果是基础类型
                {
                    member.SetValue(ref obj, segment.ReadValue(member.TypeCode));
                }
                else if (member.IsEnum)//如果是枚举类型
                {
                    member.SetValue(ref obj, segment.ReadEnum(member.Type));
                }
                else if (member.IsArray || member.IsGenericType)
                {
                    if (member.ItemType1 == null)//如果itemType1是空的话，说明是List类型，否则是字典
                    {
                        IList array;
                        if (member.IsPrimitive1)
                        {
                            if (member.IsArray)
                                array = (IList)segment.ReadArray(member.ItemType);
                            else
                                array = (IList)segment.ReadList(member.ItemType);
                        }
                        else
                        {
                            if (member.IsArray)
                            {
                                int arrCount = segment.ReadInt32();
                                array = (IList)Activator.CreateInstance(member.Type, arrCount);
                                ReadArray(segment, ref array, member.ItemType, recordType);
                            }
                            else
                            {
                                int arrCount = segment.ReadInt32();
                                var array1 = Array.CreateInstance(member.ItemType, arrCount);
                                array = (IList)Activator.CreateInstance(member.Type, array1);
                                ReadArray(segment, ref array, member.ItemType, recordType);
                            }
                        }
                        if (!member.Intricate)
                        {
                            member.SetValue(ref obj, array);
                        }
                        else
                        {
                            var array1 = Activator.CreateInstance(member.Type);
                            member.ConvertValue(array1, array);
                            member.SetValue(ref obj, array1);
                        }
                    }
                    else
                    {
                        var dictCount = segment.ReadInt32();
                        var dict = (IDictionary)Activator.CreateInstance(member.Type);
                        for (int a = 0; a < dictCount; a++)
                        {
                            var key = segment.ReadValue(member.ItemType);
                            object value;
                            if (member.ItemType1.IsArray && member.IsPrimitive2)
                            {
                                value = segment.ReadArray(member.ItemTypes[0]);
                            }
                            else if (member.ItemType1.IsGenericType && member.IsPrimitive2)
                            {
                                value = segment.ReadList(member.ItemTypes[0]);
                            }
                            else if (member.IsPrimitive2)
                            {
                                value = segment.ReadValue(member.ItemType1);
                            }
                            else
                            {
                                Type memberType;
                                if (recordType)
                                    memberType = ReadHashToType(segment);
                                else
                                    memberType = member.ItemType1;
                                value = ReadObject(segment, memberType, recordType);
                            }
                            dict.Add(key, value);
                        }
                        member.SetValue(ref obj, dict);
                    }
                }
                else if (AssemblyHelper.GetHashType(member.Type) > 0U) //如果是序列化类型
                {
                    Type memberType;
                    if (recordType)
                        memberType = ReadHashToType(segment);
                    else
                        memberType = member.Type;
                    member.SetValue(ref obj, ReadObject(segment, memberType, recordType));
                }
                else throw new KeyNotFoundException($"未计算[{member.Type}]类的哈希值, 请在Main方法使用AssemblyHelper.AddHashType(typeof({member.Type}))进行计算类型哈希值!");
            }
            return obj;
        }
    }
}