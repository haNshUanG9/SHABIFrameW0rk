using System;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#endif

public static class ObjectConverter
{
    public static bool AsBool(object self)
    {
        if (self == null)
            return default;
        return AsBool(self.ToString());
    }

    public static bool AsBool(this string self)
    {
        if (!bool.TryParse(self, out var value))
            return self != "0" && !string.IsNullOrEmpty(self);
        return value;
    }

    public static byte AsByte(object self)
    {
        if (self == null)
            return default;
        return AsByte(self.ToString());
    }

    public static byte AsByte(this string self)
    {
        byte.TryParse(self, out var value);
        return value;
    }

    public static sbyte AsSbyte(object self)
    {
        if (self == null)
            return default;
        return AsSbyte(self.ToString());
    }

    public static sbyte AsSbyte(this string self)
    {
        sbyte.TryParse(self, out var value);
        return value;
    }

    public static short AsShort(object self)
    {
        if (self == null)
            return default;
        return AsShort(self.ToString());
    }

    public static short AsShort(this string self)
    {
        short.TryParse(self, out var value);
        return value;
    }

    public static ushort AsUshort(object self)
    {
        if (self == null)
            return default;
        return AsUshort(self.ToString());
    }

    public static ushort AsUshort(this string self)
    {
        ushort.TryParse(self, out var value);
        return value;
    }

    public static char AsChar(object self)
    {
        if (self == null)
            return default;
        return AsChar(self.ToString());
    }

    public static char AsChar(this string self)
    {
        char.TryParse(self, out var value);
        return value;
    }

    public static int AsInt(object self)
    {
        if (self == null)
            return default;
        return AsInt(self.ToString());
    }

    public static int AsInt(this string self)
    {
        int.TryParse(self, out var value);
        return value;
    }

    public static uint AsUint(object self)
    {
        if (self == null)
            return default;
        return AsUint(self.ToString());
    }

    public static uint AsUint(this string self)
    {
        uint.TryParse(self, out var value);
        return value;
    }

    public static float AsFloat(object self)
    {
        if (self == null)
            return default;
        return AsFloat(self.ToString());
    }

    public static float AsFloat(this string self)
    {
        float.TryParse(self, out var value);
        return value;
    }

    public static long AsLong(object self)
    {
        if (self == null)
            return default;
        return AsLong(self.ToString());
    }

    public static long AsLong(this string self)
    {
        long.TryParse(self, out var value);
        return value;
    }

    public static ulong AsUlong(object self)
    {
        if (self == null)
            return default;
        return AsUlong(self.ToString());
    }

    public static ulong AsUlong(this string self)
    {
        ulong.TryParse(self, out var value);
        return value;
    }

    public static double AsDouble(object self)
    {
        if (self == null)
            return default;
        return AsDouble(self.ToString());
    }

    public static double AsDouble(this string self)
    {
        double.TryParse(self, out var value);
        return value;
    }

    public static decimal AsDecimal(object self)
    {
        if (self == null)
            return default;
        return AsDecimal(self.ToString());
    }

    public static decimal AsDecimal(this string self)
    {
        decimal.TryParse(self, out var value);
        return value;
    }

    public static DateTime AsDateTime(object self)
    {
        if (self == null)
            return default;
        return AsDateTime(self.ToString());
    }

    public static DateTime AsDateTime(this string self)
    {
        DateTime.TryParse(self, out var value);
        return value;
    }

    public static string AsString(object self)
    {
        if (self == null)
            return string.Empty;
        return self.ToString();
    }

    public static string AsString(this string self)
    {
        return self;
    }

    public static T AsEnum<T>(object self) where T : struct
    {
        if (self == null)
            return default;
        return AsEnum<T>(self.ToString());
    }

    public static T AsEnum<T>(this string self) where T : struct
    {
        Enum.TryParse<T>(self, out var value);
        return value;
    }

    public static object AsEnum(object self, Type type)
    {
        if (self == null)
            return default;
        return AsEnum(self.ToString(), type);
    }

    public static object AsEnum(this string self, Type type)
    {
        try
        {
            var value = Enum.Parse(type, self);
            return value;
        }
        catch { }
        return default;
    }

#if UNITY_5_3_OR_NEWER // Unity 类型解析，服务端不编译
    public static Vector2 AsVector2(object self)
    {
        if (self == null)
            return default;
        return AsVector2(self.ToString());
    }

    public static Vector2 AsVector2(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 2)
            return default;
        return new Vector2(float.Parse(datas[0]), float.Parse(datas[1]));
    }

    public static Vector3 AsVector3(object self)
    {
        if (self == null)
            return default;
        return AsVector3(self.ToString());
    }

    public static Vector3 AsVector3(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 3)
            return default;
        return new Vector3(float.Parse(datas[0]), float.Parse(datas[1]), float.Parse(datas[2]));
    }

    public static Vector4 AsVector4(object self)
    {
        if (self == null)
            return default;
        return AsVector4(self.ToString());
    }

    public static Vector4 AsVector4(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 4)
            return default;
        return new Vector4(float.Parse(datas[0]), float.Parse(datas[1]), float.Parse(datas[2]), float.Parse(datas[3]));
    }

    public static Quaternion AsQuaternion(object self)
    {
        if (self == null)
            return default;
        return AsQuaternion(self.ToString());
    }

    public static Quaternion AsQuaternion(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 4)
            return default;
        return new Quaternion(float.Parse(datas[0]), float.Parse(datas[1]), float.Parse(datas[2]), float.Parse(datas[3]));
    }

    public static Rect AsRect(object self)
    {
        if (self == null)
            return default;
        return AsRect(self.ToString());
    }

    public static Rect AsRect(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 4)
            return default;
        return new Rect(float.Parse(datas[0]), float.Parse(datas[1]), float.Parse(datas[2]), float.Parse(datas[3]));
    }

    public static Color AsColor(object self)
    {
        if (self == null)
            return default;
        return AsColor(self.ToString());
    }

    public static Color AsColor(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 4)
            return default;
        return new Color(float.Parse(datas[0]), float.Parse(datas[1]), float.Parse(datas[2]), float.Parse(datas[3]));
    }

    public static Color32 AsColor32(object self)
    {
        if (self == null)
            return default;
        return AsColor32(self.ToString());
    }

    public static Color32 AsColor32(this string self)
    {
        var datas = self.Split(',');
        if (datas.Length < 4)
            return default;
        return new Color32(byte.Parse(datas[0]), byte.Parse(datas[1]), byte.Parse(datas[2]), byte.Parse(datas[3]));
    }
#endif

    public static T[] AsArray<T>(object self)
    {
        if (self == null)
            return default;
        return AsArray<T>(self.ToString());
    }

    public static T[] AsArray<T>(this string self)
    {
        return Newtonsoft_X.Json.JsonConvert.DeserializeObject<T[]>(self);
    }

    public static List<T> AsList<T>(object self)
    {
        if (self == null)
            return default;
        return AsList<T>(self.ToString());
    }

    public static List<T> AsList<T>(this string self)
    {
        return Newtonsoft_X.Json.JsonConvert.DeserializeObject<List<T>>(self);
    }
}