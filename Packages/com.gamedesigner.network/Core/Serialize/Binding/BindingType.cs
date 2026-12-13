using System;
using System.Collections.Generic;
using Net.Serialize;

namespace Binding
{
    public class BindingType : IBindingType
    {
        public Dictionary<Type, Type> BindTypes { get; private set; }
        public BindingType()
        {
            BindTypes = new Dictionary<Type, Type>
            {
                { typeof(Net.Vector2), typeof(NetVector2Bind) },
                { typeof(Net.Vector2[]), typeof(NetVector2ArrayBind) },
                { typeof(List<Net.Vector2>), typeof(SystemCollectionsGenericListNetVector2Bind) },
                { typeof(Net.Vector3), typeof(NetVector3Bind) },
                { typeof(Net.Vector3[]), typeof(NetVector3ArrayBind) },
                { typeof(List<Net.Vector3>), typeof(SystemCollectionsGenericListNetVector3Bind) },
                { typeof(Net.Vector4), typeof(NetVector4Bind) },
                { typeof(Net.Vector4[]), typeof(NetVector4ArrayBind) },
                { typeof(List<Net.Vector4>), typeof(SystemCollectionsGenericListNetVector4Bind) },
                { typeof(Net.Quaternion), typeof(NetQuaternionBind) },
                { typeof(Net.Quaternion[]), typeof(NetQuaternionArrayBind) },
                { typeof(List<Net.Quaternion>), typeof(SystemCollectionsGenericListNetQuaternionBind) },
                { typeof(Net.Rect), typeof(NetRectBind) },
                { typeof(Net.Rect[]), typeof(NetRectArrayBind) },
                { typeof(List<Net.Rect>), typeof(SystemCollectionsGenericListNetRectBind) },
                { typeof(Net.Color), typeof(NetColorBind) },
                { typeof(Net.Color[]), typeof(NetColorArrayBind) },
                { typeof(List<Net.Color>), typeof(SystemCollectionsGenericListNetColorBind) },
                { typeof(Net.Color32), typeof(NetColor32Bind) },
                { typeof(Net.Color32[]), typeof(NetColor32ArrayBind) },
                { typeof(List<Net.Color32>), typeof(SystemCollectionsGenericListNetColor32Bind) },
                { typeof(Net.Share.Operation), typeof(NetShareOperationBind) },
                { typeof(Net.Share.Operation[]), typeof(NetShareOperationArrayBind) },
                { typeof(List<Net.Share.Operation>), typeof(SystemCollectionsGenericListNetShareOperationBind) },
                { typeof(Net.Share.OperationList), typeof(NetShareOperationListBind) },
                { typeof(Net.Share.OperationList[]), typeof(NetShareOperationListArrayBind) },
                { typeof(List<Net.Share.OperationList>), typeof(SystemCollectionsGenericListNetShareOperationListBind) },
            };

#if UNITY_5_3_OR_NEWER // Unity 类型只存在于 Unity 运行时，服务端不注册
            BindTypes.Add(typeof(UnityEngine.Vector2), typeof(UnityEngineVector2Bind));
            BindTypes.Add(typeof(UnityEngine.Vector2[]), typeof(UnityEngineVector2ArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Vector2>), typeof(SystemCollectionsGenericListUnityEngineVector2Bind));
            BindTypes.Add(typeof(UnityEngine.Vector2Int), typeof(UnityEngineVector2IntBind));
            BindTypes.Add(typeof(UnityEngine.Vector2Int[]), typeof(UnityEngineVector2IntArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Vector2Int>), typeof(SystemCollectionsGenericListUnityEngineVector2IntBind));
            BindTypes.Add(typeof(UnityEngine.Vector3), typeof(UnityEngineVector3Bind));
            BindTypes.Add(typeof(UnityEngine.Vector3[]), typeof(UnityEngineVector3ArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Vector3>), typeof(SystemCollectionsGenericListUnityEngineVector3Bind));
            BindTypes.Add(typeof(UnityEngine.Vector3Int), typeof(UnityEngineVector3IntBind));
            BindTypes.Add(typeof(UnityEngine.Vector3Int[]), typeof(UnityEngineVector3IntArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Vector3Int>), typeof(SystemCollectionsGenericListUnityEngineVector3IntBind));
            BindTypes.Add(typeof(UnityEngine.Vector4), typeof(UnityEngineVector4Bind));
            BindTypes.Add(typeof(UnityEngine.Vector4[]), typeof(UnityEngineVector4ArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Vector4>), typeof(SystemCollectionsGenericListUnityEngineVector4Bind));
            BindTypes.Add(typeof(UnityEngine.Quaternion), typeof(UnityEngineQuaternionBind));
            BindTypes.Add(typeof(UnityEngine.Quaternion[]), typeof(UnityEngineQuaternionArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Quaternion>), typeof(SystemCollectionsGenericListUnityEngineQuaternionBind));
            BindTypes.Add(typeof(UnityEngine.Rect), typeof(UnityEngineRectBind));
            BindTypes.Add(typeof(UnityEngine.Rect[]), typeof(UnityEngineRectArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Rect>), typeof(SystemCollectionsGenericListUnityEngineRectBind));
            BindTypes.Add(typeof(UnityEngine.RectInt), typeof(UnityEngineRectIntBind));
            BindTypes.Add(typeof(UnityEngine.RectInt[]), typeof(UnityEngineRectIntArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.RectInt>), typeof(SystemCollectionsGenericListUnityEngineRectIntBind));
            BindTypes.Add(typeof(UnityEngine.Color), typeof(UnityEngineColorBind));
            BindTypes.Add(typeof(UnityEngine.Color[]), typeof(UnityEngineColorArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Color>), typeof(SystemCollectionsGenericListUnityEngineColorBind));
            BindTypes.Add(typeof(UnityEngine.Color32), typeof(UnityEngineColor32Bind));
            BindTypes.Add(typeof(UnityEngine.Color32[]), typeof(UnityEngineColor32ArrayBind));
            BindTypes.Add(typeof(List<UnityEngine.Color32>), typeof(SystemCollectionsGenericListUnityEngineColor32Bind));
#endif
        }
    }
}
