using System;
using System.Runtime.CompilerServices;
#if ENABLE_SFLOAT
using SoftFloat;
using TFloat = SoftFloat.sfloat;
using TFloat2 = SoftFloat.sfloat;
#else
using TFloat = System.Single;
using TFloat2 = System.Double;
#endif

namespace Net
{
    // [Serializable]
    public partial struct Vector4 : IEquatable<Vector4>
    {
        // public TFloat x;
        // public TFloat y;
        // public TFloat z;
        // public TFloat w;

        // public static readonly TFloat kEpsilon = 1E-05f;

        // private static readonly Vector4 zeroVector = new Vector4(0f, 0f, 0f, 0f);
        // private static readonly Vector4 oneVector = new Vector4(1f, 1f, 1f, 1f);
        // private static readonly Vector4 positiveInfinityVector = new Vector4(TFloat.PositiveInfinity, TFloat.PositiveInfinity, TFloat.PositiveInfinity, TFloat.PositiveInfinity);
        // private static readonly Vector4 negativeInfinityVector = new Vector4(TFloat.NegativeInfinity, TFloat.NegativeInfinity, TFloat.NegativeInfinity, TFloat.NegativeInfinity);

        // [Newtonsoft_X.Json.JsonIgnore]
        // public Vector4 normalized => Normalize(this);

        // public readonly TFloat magnitude => (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z + w * (TFloat2)w);
        // public readonly TFloat sqrMagnitude => Dot(this, this);

        // public TFloat this[int index]
        // {
        //     get
        //     {
        //         switch (index)
        //         {
        //             case 0: return x;
        //             case 1: return y;
        //             case 2: return z;
        //             case 3: return w;
        //             default: throw new IndexOutOfRangeException("Invalid Vector4 index!");
        //         }
        //     }
        //     set
        //     {
        //         switch (index)
        //         {
        //             case 0: x = value; break;
        //             case 1: y = value; break;
        //             case 2: z = value; break;
        //             case 3: w = value; break;
        //             default: throw new IndexOutOfRangeException("Invalid Vector4 index!");
        //         }
        //     }
        // }

        // public static Vector4 zero => zeroVector;
        // public static Vector4 one => oneVector;
        // public static Vector4 positiveInfinity => positiveInfinityVector;
        // public static Vector4 negativeInfinity => negativeInfinityVector;

        // public Vector4(TFloat x, TFloat y, TFloat z, TFloat w)
        // {
        //     this.x = x;
        //     this.y = y;
        //     this.z = z;
        //     this.w = w;
        // }

        // public Vector4(TFloat x, TFloat y, TFloat z)
        // {
        //     this.x = x;
        //     this.y = y;
        //     this.z = z;
        //     w = 0f;
        // }

        // public Vector4(TFloat x, TFloat y)
        // {
        //     this.x = x;
        //     this.y = y;
        //     z = 0f;
        //     w = 0f;
        // }

        // public void Set(TFloat newX, TFloat newY, TFloat newZ, TFloat newW)
        // {
        //     x = newX;
        //     y = newY;
        //     z = newZ;
        //     w = newW;
        // }

        // public void Scale(Vector4 scale)
        // {
        //     x *= scale.x;
        //     y *= scale.y;
        //     z *= scale.z;
        //     w *= scale.w;
        // }

        // public void Normalize()
        // {
        //     TFloat num = Magnitude(this);
        //     if (num > 1E-05f)
        //         this /= num;
        //     else
        //         this = zero;
        // }

        // public bool Equals(Vector4 other) => this == other;

        // public readonly TFloat SqrMagnitude() => Dot(this, this);

        // public string ToString(string format) => $"({x.ToString(format)}, {y.ToString(format)}, {z.ToString(format)}, {w.ToString(format)})";

        // public readonly TFloat Length()
        // {
        //     return (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z + w * (TFloat2)w);
        // }
        // public readonly TFloat LengthSquared() => (TFloat)(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z + w * (TFloat2)w);

        // public static Vector4 Lerp(Vector4 a, Vector4 b, TFloat t)
        // {
        //     t = Mathf.Clamp01(t);
        //     return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t);
        // }

        // public static Vector4 LerpUnclamped(Vector4 a, Vector4 b, TFloat t)
        // {
        //     return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t);
        // }

        // public static Vector4 MoveTowards(Vector4 current, Vector4 target, TFloat maxDistanceDelta)
        // {
        //     Vector4 a = target - current;
        //     TFloat magnitude = a.magnitude;
        //     if (magnitude <= maxDistanceDelta || magnitude == 0f)
        //         return target;
        //     return current + a / magnitude * maxDistanceDelta;
        // }

        // public static Vector4 Scale(Vector4 a, Vector4 b) => new Vector4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);

        // public static Vector4 Normalize(Vector4 a)
        // {
        //     TFloat num = Magnitude(a);
        //     return num > 1E-05f ? a / num : zero;
        // }

        // public static TFloat Dot(Vector4 a, Vector4 b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;

        // public static Vector4 Project(Vector4 a, Vector4 b) => b * Dot(a, b) / Dot(b, b);

        // public static TFloat Distance(Vector4 a, Vector4 b) => Magnitude(a - b);

        // public static TFloat Magnitude(Vector4 a) => Mathf.Sqrt(Dot(a, a));

        // public static TFloat SqrMagnitude(Vector4 a) => Dot(a, a);

        // public static Vector4 Min(Vector4 lhs, Vector4 rhs) => new Vector4(Mathf.Min(lhs.x, rhs.x), Mathf.Min(lhs.y, rhs.y), Mathf.Min(lhs.z, rhs.z), Mathf.Min(lhs.w, rhs.w));

        // public static Vector4 Max(Vector4 lhs, Vector4 rhs) => new Vector4(Mathf.Max(lhs.x, rhs.x), Mathf.Max(lhs.y, rhs.y), Mathf.Max(lhs.z, rhs.z), Mathf.Max(lhs.w, rhs.w));

        // public static void Distance(ref Vector4 value1, ref Vector4 value2, out TFloat result)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     TFloat num3 = value1.z - value2.z;
        //     TFloat num4 = value1.w - value2.w;
        //     result = Mathf.Sqrt(num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4);
        // }

        // public static TFloat DistanceSquared(Vector4 value1, Vector4 value2)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     TFloat num3 = value1.z - value2.z;
        //     TFloat num4 = value1.w - value2.w;
        //     return num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4;
        // }

        // public static void DistanceSquared(ref Vector4 value1, ref Vector4 value2, out TFloat result)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     TFloat num3 = value1.z - value2.z;
        //     TFloat num4 = value1.w - value2.w;
        //     result = num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4;
        // }

        // public static void Dot(ref Vector4 vector1, ref Vector4 vector2, out TFloat result)
        // {
        //     result = vector1.x * vector2.x + vector1.y * vector2.y + vector1.z * vector2.z + vector1.w * vector2.w;
        // }

        // public static void Normalize(ref Vector4 vector, out Vector4 result)
        // {
        //     TFloat num1 = vector.x * vector.x + vector.y * vector.y + vector.z * vector.z + vector.w * vector.w;
        //     if (num1 < Mathf.Epsilon)
        //     {
        //         result = vector;
        //     }
        //     else
        //     {
        //         TFloat num2 = 1f / Mathf.Sqrt(num1);
        //         result = new Vector4(vector.x * num2, vector.y * num2, vector.z * num2, vector.w * num2);
        //     }
        // }

        // public static void Min(ref Vector4 value1, ref Vector4 value2, out Vector4 result)
        // {
        //     result = new Vector4(
        //         Mathf.Min(value1.x, value2.x),
        //         Mathf.Min(value1.y, value2.y),
        //         Mathf.Min(value1.z, value2.z),
        //         Mathf.Min(value1.w, value2.w));
        // }

        // public static void Max(ref Vector4 value1, ref Vector4 value2, out Vector4 result)
        // {
        //     result = new Vector4(
        //         Mathf.Max(value1.x, value2.x),
        //         Mathf.Max(value1.y, value2.y),
        //         Mathf.Max(value1.z, value2.z),
        //         Mathf.Max(value1.w, value2.w));
        // }

        // public static Vector4 Clamp(Vector4 value1, Vector4 min, Vector4 max)
        // {
        //     return new Vector4(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y),
        //         Mathf.Clamp(value1.z, min.z, max.z),
        //         Mathf.Clamp(value1.w, min.w, max.w));
        // }

        // public static void Clamp(ref Vector4 value1, ref Vector4 min, ref Vector4 max, out Vector4 result)
        // {
        //     result = new Vector4(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y),
        //         Mathf.Clamp(value1.z, min.z, max.z),
        //         Mathf.Clamp(value1.w, min.w, max.w));
        // }

        // public static void Lerp(ref Vector4 value1, ref Vector4 value2, TFloat amount, out Vector4 result)
        // {
        //     result = new Vector4(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount,
        //         value1.w + (value2.w - value1.w) * amount
        //     );
        // }

        // public static Vector4 SmoothStep(Vector4 value1, Vector4 value2, TFloat amount)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     return new Vector4(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount,
        //         value1.w + (value2.w - value1.w) * amount
        //     );
        // }

        // public static void SmoothStep(ref Vector4 value1, ref Vector4 value2, TFloat amount, out Vector4 result)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     result = new Vector4(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount,
        //         value1.w + (value2.w - value1.w) * amount
        //     );
        // }

        // public static Vector4 Hermite(Vector4 value1, Vector4 tangent1, Vector4 value2, Vector4 tangent2, TFloat amount)
        // {
        //     TFloat num1 = amount * amount;
        //     TFloat num2 = amount * num1;
        //     TFloat num3 = 2f * num2 - 3f * num1 + 1f;
        //     TFloat num4 = -2f * num2 + 3f * num1;
        //     TFloat num5 = num2 - 2f * num1 + amount;
        //     TFloat num6 = num2 - num1;
        //     return new Vector4(
        //         value1.x * num3 + value2.x * num4 + tangent1.x * num5 + tangent2.x * num6,
        //         value1.y * num3 + value2.y * num4 + tangent1.y * num5 + tangent2.y * num6,
        //         value1.z * num3 + value2.z * num4 + tangent1.z * num5 + tangent2.z * num6,
        //         value1.w * num3 + value2.w * num4 + tangent1.w * num5 + tangent2.w * num6
        //     );
        // }

        // public static void Hermite(ref Vector4 value1, ref Vector4 tangent1, ref Vector4 value2, ref Vector4 tangent2, TFloat amount, out Vector4 result)
        // {
        //     TFloat num1 = amount * amount;
        //     TFloat num2 = amount * num1;
        //     TFloat num3 = 2f * num2 - 3f * num1 + 1f;
        //     TFloat num4 = -2f * num2 + 3f * num1;
        //     TFloat num5 = num2 - 2f * num1 + amount;
        //     TFloat num6 = num2 - num1;
        //     result = new Vector4(
        //         value1.x * num3 + value2.x * num4 + tangent1.x * num5 + tangent2.x * num6,
        //         value1.y * num3 + value2.y * num4 + tangent1.y * num5 + tangent2.y * num6,
        //         value1.z * num3 + value2.z * num4 + tangent1.z * num5 + tangent2.z * num6,
        //         value1.w * num3 + value2.w * num4 + tangent1.w * num5 + tangent2.w * num6
        //     );
        // }

        // public static void Project(ref Vector4 vector, ref Vector4 onNormal, out Vector4 result) => result = onNormal * Dot(vector, onNormal) / Dot(onNormal, onNormal);

        // public static Vector4 Negate(Vector4 value) => new Vector4(-value.x, -value.y, -value.z, -value.w);
        // public static void Negate(ref Vector4 value, out Vector4 result) => result = new Vector4(-value.x, -value.y, -value.z, -value.w);

        // public static Vector4 Add(Vector4 value1, Vector4 value2) => new Vector4(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z, value1.w + value2.w);
        // public static void Add(ref Vector4 value1, ref Vector4 value2, out Vector4 result) => result = new Vector4(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z, value1.w + value2.w);

        // public static Vector4 Sub(Vector4 value1, Vector4 value2) => new Vector4(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z, value1.w - value2.w);
        // public static void Sub(ref Vector4 value1, ref Vector4 value2, out Vector4 result) => result = new Vector4(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z, value1.w - value2.w);
        // public static void Subtract(ref Vector4 value1, ref Vector4 value2, out Vector4 result) => result = new Vector4(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z, value1.w - value2.w);

        // public static Vector4 Multiply(Vector4 value1, Vector4 value2) => new Vector4(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);
        // public static void Multiply(ref Vector4 value1, ref Vector4 value2, out Vector4 result) => result = new Vector4(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);

        // public static Vector4 Multiply(Vector4 value1, TFloat scaleFactor) => new Vector4(value1.x * scaleFactor, value1.y * scaleFactor, value1.z * scaleFactor, value1.w * scaleFactor);
        // public static void Multiply(ref Vector4 value1, TFloat scaleFactor, out Vector4 result) => result = new Vector4(value1.x * scaleFactor, value1.y * scaleFactor, value1.z * scaleFactor, value1.w * scaleFactor);

        // public static Vector4 Divide(Vector4 value1, Vector4 value2) => new Vector4(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z, value1.w / value2.w);
        // public static void Divide(ref Vector4 value1, ref Vector4 value2, out Vector4 result) => result = new Vector4(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z, value1.w / value2.w);

        // public static Vector4 Divide(Vector4 value1, TFloat divider)
        // {
        //     TFloat num = 1f / divider;
        //     return new Vector4(value1.x * num, value1.y * num, value1.z * num, value1.w * num);
        // }

        // public static void Divide(ref Vector4 value1, TFloat divider, out Vector4 result)
        // {
        //     TFloat num = 1f / divider;
        //     result = new Vector4(value1.x * num, value1.y * num, value1.z * num, value1.w * num);
        // }

        // public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() << 2 ^ z.GetHashCode() >> 2 ^ w.GetHashCode() >> 1;
        // public override bool Equals(object other) => other is Vector4 other2 && Equals(other2);

        // public override string ToString() => $"({x:F1}, {y:F1}, {z:F1}, {w:F1})";

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator -(Vector4 a) => new Vector4(-a.x, -a.y, -a.z, -a.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator *(Vector4 a, TFloat d) => new Vector4(a.x * d, a.y * d, a.z * d, a.w * d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator *(TFloat d, Vector4 a) => new Vector4(a.x * d, a.y * d, a.z * d, a.w * d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator /(Vector4 a, TFloat d) => new Vector4(a.x / d, a.y / d, a.z / d, a.w / d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(Vector4 lhs, Vector4 rhs) => SqrMagnitude(lhs - rhs) < 9.9999994E-11f;

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(Vector4 lhs, Vector4 rhs) => !(lhs == rhs);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator *(Vector4 value1, Vector4 value2) => new Vector4(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator /(Vector4 value1, Vector4 value2) => new Vector4(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z, value1.w / value2.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0f);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0f, 0f);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector2(Vector4 v) => new Vector2(v.x, v.y);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector4 operator +(UnityEngine.Vector4 a, Vector4 b) => new UnityEngine.Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector4 operator -(UnityEngine.Vector4 a, Vector4 b) => new UnityEngine.Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector4 operator *(UnityEngine.Vector4 a, Vector4 b) => new UnityEngine.Vector4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector4 operator /(UnityEngine.Vector4 a, Vector4 b) => new UnityEngine.Vector4(a.x / b.x, a.y / b.y, a.z / b.z, a.w / b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator +(Vector4 a, UnityEngine.Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator -(Vector4 a, UnityEngine.Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator *(Vector4 a, UnityEngine.Vector4 b) => new Vector4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector4 operator /(Vector4 a, UnityEngine.Vector4 b) => new Vector4(a.x / b.x, a.y / b.y, a.z / b.z, a.w / b.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(UnityEngine.Vector4 lhs, Vector4 rhs) => SqrMagnitude(lhs - rhs) < 9.9999994E-11f;

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(UnityEngine.Vector4 lhs, Vector4 rhs) => !(lhs == rhs);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Vector4(Vector4 v) => new UnityEngine.Vector4(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(UnityEngine.Vector4 v) => new Vector4(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Vector3(Vector4 v) => new UnityEngine.Vector3(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(UnityEngine.Vector3 v) => new Vector4(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Quaternion(Vector4 v) => new UnityEngine.Quaternion(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(UnityEngine.Quaternion v) => new Vector4(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Quaternion(Vector4 v) => new Quaternion(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(Quaternion v) => new Vector4(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Color(Vector4 v) => new UnityEngine.Color(v.x, v.y, v.z, v.w);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector4(UnityEngine.Color v) => new Vector4(v.r, v.g, v.b, v.a);

        // public static void Abs(ref Vector4 v, out Vector4 result)
        // {
        //     result.x = v.x < 0 ? -v.x : v.x;
        //     result.y = v.y < 0 ? -v.y : v.y;
        //     result.z = v.z < 0 ? -v.z : v.z;
        //     result.w = v.w < 0 ? -v.w : v.w;
        // }

        // public static Vector4 Abs(Vector4 v)
        // {
        //     Abs(ref v, out Vector4 result);
        //     return result;
        // }

        // public static Vector4 Zero => zero;
        // public static Vector4 UnitX => new Vector4(1, 0, 0, 0);
        // public static Vector4 UnitY => new Vector4(0, 1, 0, 0);
        // public static Vector4 UnitZ => new Vector4(0, 0, 1, 0);
        // public static Vector4 UnitW => new Vector4(0, 0, 0, 1);
    }
}