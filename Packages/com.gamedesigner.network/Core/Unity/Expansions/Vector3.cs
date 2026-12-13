using System;
using Newtonsoft_X.Json;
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
    public partial struct Vector3 : IEquatable<Vector3>
    {
        // public TFloat x;
        // public TFloat y;
        // public TFloat z;

        // public static readonly TFloat kEpsilon = 1E-05f;
        // public static readonly TFloat kEpsilonNormalSqrt = 1E-15f;

        // private static readonly Vector3 zeroVector = new Vector3(0f, 0f, 0f);
        // private static readonly Vector3 oneVector = new Vector3(1f, 1f, 1f);
        // private static readonly Vector3 upVector = new Vector3(0f, 1f, 0f);
        // private static readonly Vector3 downVector = new Vector3(0f, -1f, 0f);
        // private static readonly Vector3 leftVector = new Vector3(-1f, 0f, 0f);
        // private static readonly Vector3 rightVector = new Vector3(1f, 0f, 0f);
        // private static readonly Vector3 forwardVector = new Vector3(0f, 0f, 1f);
        // private static readonly Vector3 backVector = new Vector3(0f, 0f, -1f);
        // private static readonly Vector3 positiveInfinityVector = new Vector3(TFloat.PositiveInfinity, TFloat.PositiveInfinity, TFloat.PositiveInfinity);
        // private static readonly Vector3 negativeInfinityVector = new Vector3(TFloat.NegativeInfinity, TFloat.NegativeInfinity, TFloat.NegativeInfinity);

        // [JsonIgnore]
        // public Vector3 normalized => Normalize(this);

        // public readonly TFloat magnitude => (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z);

        // public readonly TFloat sqrMagnitude => x * x + y * y + z * z;

        // public readonly TFloat Sum => x + y + z;

        // public TFloat this[int index]
        // {
        //     get
        //     {
        //         switch (index)
        //         {
        //             case 0: return x;
        //             case 1: return y;
        //             case 2: return z;
        //             default: throw new IndexOutOfRangeException("Invalid Vector3 index!");
        //         }
        //     }
        //     set
        //     {
        //         switch (index)
        //         {
        //             case 0: x = value; break;
        //             case 1: y = value; break;
        //             case 2: z = value; break;
        //             default: throw new IndexOutOfRangeException("Invalid Vector3 index!");
        //         }
        //     }
        // }

        // public static Vector3 zero => zeroVector;
        // public static Vector3 one => oneVector;
        // public static Vector3 forward => forwardVector;
        // public static Vector3 back => backVector;
        // public static Vector3 up => upVector;
        // public static Vector3 down => downVector;
        // public static Vector3 left => leftVector;
        // public static Vector3 right => rightVector;
        // public static Vector3 positiveInfinity => positiveInfinityVector;
        // public static Vector3 negativeInfinity => negativeInfinityVector;

        // public Vector3(TFloat x, TFloat y, TFloat z)
        // {
        //     this.x = x;
        //     this.y = y;
        //     this.z = z;
        // }

        // public Vector3(TFloat x, TFloat y)
        // {
        //     this.x = x;
        //     this.y = y;
        //     z = 0f;
        // }

        // public Vector3(TFloat value)
        // {
        //     x = y = z = value;
        // }

        // public Vector3(Vector2 value, TFloat z)
        // {
        //     x = value.x;
        //     y = value.y;
        //     this.z = z;
        // }

        // public void Set(TFloat newX, TFloat newY, TFloat newZ)
        // {
        //     x = newX;
        //     y = newY;
        //     z = newZ;
        // }

        // public void Scale(Vector3 scale)
        // {
        //     x *= scale.x;
        //     y *= scale.y;
        //     z *= scale.z;
        // }

        // public void Normalize()
        // {
        //     TFloat num = Magnitude(this);
        //     if (num > 1E-05f)
        //         this /= num;
        //     else
        //         this = zero;
        // }

        // public bool Equals(Vector3 other)
        // {
        //     return this == other;
        // }

        // public string ToString(string format)
        // {
        //     return $"({x.ToString(format)}, {y.ToString(format)}, {z.ToString(format)})";
        // }

        // public readonly TFloat Length()
        // {
        //     return (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z);
        // }
        // public readonly TFloat LengthSquared() => (TFloat)(x * (TFloat2)x + y * (TFloat2)y + z * (TFloat2)z);

        // public static Vector3 Lerp(Vector3 a, Vector3 b, TFloat t)
        // {
        //     t = Mathf.Clamp01(t);
        //     return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        // }

        // public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, TFloat t)
        // {
        //     return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        // }

        // public static Vector3 MoveTowards(Vector3 current, Vector3 target, TFloat maxDistanceDelta)
        // {
        //     Vector3 a = target - current;
        //     TFloat magnitude = a.magnitude;
        //     if (magnitude <= maxDistanceDelta || magnitude < 1E-45f)
        //         return target;
        //     return current + a / magnitude * maxDistanceDelta;
        // }

        // public static bool MoveTowards(ref Vector3 current, Vector3 target, TFloat maxDistanceDelta)
        // {
        //     var a = target - current;
        //     var magnitude = a.magnitude;
        //     if (magnitude <= maxDistanceDelta || magnitude < 1E-45f)
        //     {
        //         current = target;
        //         return true;
        //     }
        //     current += a / magnitude * maxDistanceDelta;
        //     return false;
        // }

        // public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, TFloat smoothTime, TFloat maxSpeed)
        // {
        //     return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, UnityEngine.Time.deltaTime);
        // }

        // public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, TFloat smoothTime)
        // {
        //     return SmoothDamp(current, target, ref currentVelocity, smoothTime, TFloat.PositiveInfinity, UnityEngine.Time.deltaTime);
        // }

        // public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, TFloat smoothTime, TFloat maxSpeed, TFloat deltaTime)
        // {
        //     smoothTime = Mathf.Max(0.0001f, smoothTime);
        //     TFloat num = 2f / smoothTime;
        //     TFloat num2 = num * deltaTime;
        //     TFloat d = 1f / (1f + num2 + 0.48f * num2 * num2 + 0.235f * num2 * num2 * num2);
        //     Vector3 vector = current - target;
        //     Vector3 vector2 = target;
        //     TFloat maxLength = maxSpeed * smoothTime;
        //     vector = ClampMagnitude(vector, maxLength);
        //     target = current - vector;
        //     Vector3 vector3 = (currentVelocity + num * vector) * deltaTime;
        //     currentVelocity = (currentVelocity - num * vector3) * d;
        //     Vector3 vector4 = target + (vector + vector3) * d;
        //     if (Dot(vector2 - current, vector4 - vector2) > 0f)
        //     {
        //         vector4 = vector2;
        //         currentVelocity = (vector4 - vector2) / deltaTime;
        //     }
        //     return vector4;
        // }

        // public static Vector3 Scale(Vector3 a, Vector3 b)
        // {
        //     return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        // }

        // public static Vector3 Cross(Vector3 lhs, Vector3 rhs)
        // {
        //     return new Vector3(
        //         lhs.y * rhs.z - lhs.z * rhs.y,
        //         lhs.z * rhs.x - lhs.x * rhs.z,
        //         lhs.x * rhs.y - lhs.y * rhs.x);
        // }

        // public static Vector3 Reflect(Vector3 inDirection, Vector3 inNormal)
        // {
        //     return -2f * Dot(inNormal, inDirection) * inNormal + inDirection;
        // }

        // public static Vector3 Normalize(Vector3 value)
        // {
        //     TFloat num = Magnitude(value);
        //     return num > 1E-05f ? value / num : zero;
        // }

        // public static TFloat Dot(Vector3 lhs, Vector3 rhs)
        // {
        //     return lhs.x * rhs.x + lhs.y * rhs.y + lhs.z * rhs.z;
        // }

        // public static Vector3 Project(Vector3 vector, Vector3 onNormal)
        // {
        //     TFloat num = Dot(onNormal, onNormal);
        //     return num < Mathf.Epsilon ? zero : onNormal * Dot(vector, onNormal) / num;
        // }

        // public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal)
        // {
        //     return vector - Project(vector, planeNormal);
        // }

        // public static TFloat Angle(Vector3 from, Vector3 to)
        // {
        //     TFloat num = Mathf.Sqrt(from.sqrMagnitude * to.sqrMagnitude);
        //     if (num < 1E-15f)
        //         return 0f;
        //     TFloat f = Mathf.Clamp(Dot(from, to) / num, -1f, 1f);
        //     return Mathf.Acos(f) * 57.29578f;
        // }

        // public static TFloat SignedAngle(Vector3 from, Vector3 to, Vector3 axis)
        // {
        //     TFloat num = Angle(from, to);
        //     TFloat num2 = Mathf.Sign(Dot(axis, Cross(from, to)));
        //     return num * num2;
        // }

        // public static TFloat Distance(Vector3 a, Vector3 b)
        // {
        //     Vector3 vector = a - b;
        //     return Mathf.Sqrt(vector.x * vector.x + vector.y * vector.y + vector.z * vector.z);
        // }

        // public static Vector3 ClampMagnitude(Vector3 vector, TFloat maxLength)
        // {
        //     return vector.sqrMagnitude > maxLength * maxLength ? vector.normalized * maxLength : vector;
        // }

        // public static TFloat Magnitude(Vector3 vector)
        // {
        //     return Mathf.Sqrt(vector.x * vector.x + vector.y * vector.y + vector.z * vector.z);
        // }

        // public static TFloat SqrMagnitude(Vector3 vector)
        // {
        //     return vector.x * vector.x + vector.y * vector.y + vector.z * vector.z;
        // }

        // public static Vector3 Min(Vector3 lhs, Vector3 rhs)
        // {
        //     return new Vector3(Mathf.Min(lhs.x, rhs.x), Mathf.Min(lhs.y, rhs.y), Mathf.Min(lhs.z, rhs.z));
        // }

        // public static Vector3 Max(Vector3 lhs, Vector3 rhs)
        // {
        //     return new Vector3(Mathf.Max(lhs.x, rhs.x), Mathf.Max(lhs.y, rhs.y), Mathf.Max(lhs.z, rhs.z));
        // }

        // public static void Distance(ref Vector3 value1, ref Vector3 value2, out TFloat result)
        // {
        //     TFloat x = value1.x - value2.x;
        //     TFloat y = value1.y - value2.y;
        //     TFloat z = value1.z - value2.z;
        //     result = Mathf.Sqrt(x * x + y * y + z * z);
        // }

        // public static TFloat DistanceSquared(Vector3 value1, Vector3 value2)
        // {
        //     TFloat x = value1.x - value2.x;
        //     TFloat y = value1.y - value2.y;
        //     TFloat z = value1.z - value2.z;
        //     return x * x + y * y + z * z;
        // }

        // public static void DistanceSquared(ref Vector3 value1, ref Vector3 value2, out TFloat result)
        // {
        //     TFloat x = value1.x - value2.x;
        //     TFloat y = value1.y - value2.y;
        //     TFloat z = value1.z - value2.z;
        //     result = x * x + y * y + z * z;
        // }

        // public static void Dot(ref Vector3 vector1, ref Vector3 vector2, out TFloat result)
        // {
        //     result = vector1.x * vector2.x + vector1.y * vector2.y + vector1.z * vector2.z;
        // }

        // public static void Normalize(ref Vector3 value, out Vector3 result)
        // {
        //     TFloat num1 = value.x * value.x + value.y * value.y + value.z * value.z;
        //     if (num1 < Mathf.Epsilon)
        //     {
        //         result = value;
        //     }
        //     else
        //     {
        //         TFloat num2 = 1f / Mathf.Sqrt(num1);
        //         result = new Vector3(value.x * num2, value.y * num2, value.z * num2);
        //     }
        // }

        // public static void Cross(ref Vector3 vector1, ref Vector3 vector2, out Vector3 result)
        // {
        //     result = new Vector3(
        //         vector1.y * vector2.z - vector1.z * vector2.y,
        //         vector1.z * vector2.x - vector1.x * vector2.z,
        //         vector1.x * vector2.y - vector1.y * vector2.x);
        // }

        // public static void Reflect(ref Vector3 vector, ref Vector3 normal, out Vector3 result)
        // {
        //     TFloat num = vector.x * normal.x + vector.y * normal.y + vector.z * normal.z;
        //     result = new Vector3(
        //         vector.x - 2f * num * normal.x,
        //         vector.y - 2f * num * normal.y,
        //         vector.z - 2f * num * normal.z);
        // }

        // public static void Min(ref Vector3 value1, ref Vector3 value2, out Vector3 result)
        // {
        //     result = new Vector3(
        //         Mathf.Min(value1.x, value2.x),
        //         Mathf.Min(value1.y, value2.y),
        //         Mathf.Min(value1.z, value2.z));
        // }

        // public static void Max(ref Vector3 value1, ref Vector3 value2, out Vector3 result)
        // {
        //     result = new Vector3(
        //         Mathf.Max(value1.x, value2.x),
        //         Mathf.Max(value1.y, value2.y),
        //         Mathf.Max(value1.z, value2.z));
        // }

        // public static Vector3 Clamp(Vector3 value1, Vector3 min, Vector3 max)
        // {
        //     return new Vector3(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y),
        //         Mathf.Clamp(value1.z, min.z, max.z));
        // }

        // public static void Clamp(ref Vector3 value1, ref Vector3 min, ref Vector3 max, out Vector3 result)
        // {
        //     result = new Vector3(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y),
        //         Mathf.Clamp(value1.z, min.z, max.z));
        // }

        // public static void Lerp(ref Vector3 value1, ref Vector3 value2, TFloat amount, out Vector3 result)
        // {
        //     result = new Vector3(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount);
        // }

        // public static Vector3 SmoothStep(Vector3 value1, Vector3 value2, TFloat amount)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     return new Vector3(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount);
        // }

        // public static void SmoothStep(ref Vector3 value1, ref Vector3 value2, TFloat amount, out Vector3 result)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     result = new Vector3(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount,
        //         value1.z + (value2.z - value1.z) * amount);
        // }

        // public static Vector3 Negate(Vector3 value) => new Vector3(-value.x, -value.y, -value.z);
        // public static void Negate(ref Vector3 value, out Vector3 result) => result = new Vector3(-value.x, -value.y, -value.z);
        // public static Vector3 Add(Vector3 value1, Vector3 value2) => new Vector3(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z);
        // public static void Add(ref Vector3 value1, ref Vector3 value2, out Vector3 result) => result = new Vector3(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z);
        // public static Vector3 Sub(Vector3 value1, Vector3 value2) => new Vector3(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z);
        // public static void Sub(ref Vector3 value1, ref Vector3 value2, out Vector3 result) => result = new Vector3(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z);
        // public static void Subtract(ref Vector3 value1, ref Vector3 value2, out Vector3 result) => result = new Vector3(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z);
        // public static Vector3 Multiply(Vector3 value1, Vector3 value2) => new Vector3(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z);
        // public static void Multiply(ref Vector3 value1, ref Vector3 value2, out Vector3 result) => result = new Vector3(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z);
        // public static Vector3 Multiply(Vector3 value1, TFloat scaleFactor) => new Vector3(value1.x * scaleFactor, value1.y * scaleFactor, value1.z * scaleFactor);
        // public static void Multiply(ref Vector3 value1, TFloat scaleFactor, out Vector3 result) => result = new Vector3(value1.x * scaleFactor, value1.y * scaleFactor, value1.z * scaleFactor);
        // public static Vector3 Divide(Vector3 value1, Vector3 value2) => new Vector3(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z);
        // public static void Divide(ref Vector3 value1, ref Vector3 value2, out Vector3 result) => result = new Vector3(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z);
        // public static Vector3 Divide(Vector3 value1, TFloat divider) => new Vector3(value1.x / divider, value1.y / divider, value1.z / divider);
        // public static void Divide(ref Vector3 value1, TFloat divider, out Vector3 result) => result = new Vector3(value1.x / divider, value1.y / divider, value1.z / divider);

        // public override int GetHashCode()
        // {
        //     return x.GetHashCode() ^ y.GetHashCode() << 2 ^ z.GetHashCode() >> 2;
        // }

        // public override bool Equals(object other)
        // {
        //     return other is Vector3 other2 && Equals(other2);
        // }

        // public override string ToString()
        // {
        //     return $"({x:F1}, {y:F1}, {z:F1})";
        // }

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator *(Vector3 a, TFloat d) => new Vector3(a.x * d, a.y * d, a.z * d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator *(TFloat d, Vector3 a) => new Vector3(a.x * d, a.y * d, a.z * d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator /(Vector3 a, TFloat d) => new Vector3(a.x / d, a.y / d, a.z / d);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(Vector3 lhs, Vector3 rhs) => SqrMagnitude(lhs - rhs) < 9.9999994E-11f;

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(Vector3 lhs, Vector3 rhs) => !(lhs == rhs);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator *(Vector3 value1, Vector3 value2) => new Vector3(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator /(Vector3 value1, Vector3 value2) => new Vector3(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector3 operator +(UnityEngine.Vector3 a, Vector3 b) => new UnityEngine.Vector3(a.x + b.x, a.y + b.y, a.z + b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector3 operator -(UnityEngine.Vector3 a, Vector3 b) => new UnityEngine.Vector3(a.x - b.x, a.y - b.y, a.z - b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector3 operator *(UnityEngine.Vector3 a, Vector3 b) => new UnityEngine.Vector3(a.x * b.x, a.y * b.y, a.z * b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector3 operator /(UnityEngine.Vector3 a, Vector3 b) => new UnityEngine.Vector3(a.x / b.x, a.y / b.y, a.z / b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator +(Vector3 a, UnityEngine.Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator -(Vector3 a, UnityEngine.Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator *(Vector3 a, UnityEngine.Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector3 operator /(Vector3 a, UnityEngine.Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(UnityEngine.Vector3 lhs, Vector3 rhs) => (lhs - rhs).sqrMagnitude < 9.9999994E-11f;

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(UnityEngine.Vector3 lhs, Vector3 rhs) => !(lhs == rhs);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Vector3(Vector3 v) => new UnityEngine.Vector3(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector3(UnityEngine.Vector3 v) => new Vector3(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Vector4(Vector3 v) => new UnityEngine.Vector4(v.x, v.y, v.z);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector3(UnityEngine.Vector4 v) => new Vector3(v.x, v.y, v.z);

        // public Vector3(TFloat x, Vector2 yz)
        // {
        //     this.x = x;
        //     this.y = yz.x;
        //     this.z = yz.y;
        // }

        // public static void Abs(ref Vector3 v, out Vector3 result)
        // {
        //     result.x = v.x < 0 ? -v.x : v.x;
        //     result.y = v.y < 0 ? -v.y : v.y;
        //     result.z = v.z < 0 ? -v.z : v.z;
        // }

        // public static Vector3 Abs(Vector3 v)
        // {
        //     Abs(ref v, out Vector3 result);
        //     return result;
        // }

        // public static void Hermite(ref Vector3 value1, ref Vector3 tangent1, ref Vector3 value2, ref Vector3 tangent2, TFloat interpolationAmount, out Vector3 result)
        // {
        //     TFloat weightSquared = interpolationAmount * interpolationAmount;
        //     TFloat weightCubed = interpolationAmount * weightSquared;
        //     TFloat value1Blend = 2 * weightCubed - 3 * weightSquared + 1;
        //     TFloat tangent1Blend = weightCubed - 2 * weightSquared + interpolationAmount;
        //     TFloat value2Blend = -2 * weightCubed + 3 * weightSquared;
        //     TFloat tangent2Blend = weightCubed - weightSquared;
        //     result.x = value1.x * value1Blend + value2.x * value2Blend + tangent1.x * tangent1Blend + tangent2.x * tangent2Blend;
        //     result.y = value1.y * value1Blend + value2.y * value2Blend + tangent1.y * tangent1Blend + tangent2.y * tangent2Blend;
        //     result.z = value1.z * value1Blend + value2.z * value2Blend + tangent1.z * tangent1Blend + tangent2.z * tangent2Blend;
        // }

        // public static Vector3 Hermite(Vector3 value1, Vector3 tangent1, Vector3 value2, Vector3 tangent2, TFloat interpolationAmount)
        // {
        //     Hermite(ref value1, ref tangent1, ref value2, ref tangent2, interpolationAmount, out Vector3 result);
        //     return result;
        // }

        // public static Vector3 Zero => zero;
        // public static Vector3 Up => up;
        // public static Vector3 Down => down;
        // public static Vector3 Right => right;
        // public static Vector3 Left => left;
        // public static Vector3 Forward => back;
        // public static Vector3 Backward => forward;
        // public static Vector3 UnitX => right;
        // public static Vector3 UnitY => up;
        // public static Vector3 UnitZ => forward;
    }
}
