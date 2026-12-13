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
    public partial struct Vector2 : IEquatable<Vector2>
    {
        // public TFloat x;
        // public TFloat y;

        // public static readonly TFloat kEpsilon = 1E-05f;
        // public static readonly TFloat kEpsilonNormalSqrt = 1E-15f;

        // private static readonly Vector2 zeroVector = new Vector2(0f, 0f);
        // private static readonly Vector2 oneVector = new Vector2(1f, 1f);
        // private static readonly Vector2 upVector = new Vector2(0f, 1f);
        // private static readonly Vector2 downVector = new Vector2(0f, -1f);
        // private static readonly Vector2 leftVector = new Vector2(-1f, 0f);
        // private static readonly Vector2 rightVector = new Vector2(1f, 0f);
        // private static readonly Vector2 positiveInfinityVector = new Vector2(TFloat.PositiveInfinity, TFloat.PositiveInfinity);
        // private static readonly Vector2 negativeInfinityVector = new Vector2(TFloat.NegativeInfinity, TFloat.NegativeInfinity);

        // [Newtonsoft_X.Json.JsonIgnore]
        // public Vector2 normalized
        // {
        //     get
        //     {
        //         Vector2 result = new Vector2(x, y);
        //         result.Normalize();
        //         return result;
        //     }
        // }

        // [Newtonsoft_X.Json.JsonIgnore]
        // public readonly Vector3 xz => new(x, 0, y);

        // public TFloat magnitude => (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y);
        // public TFloat sqrMagnitude => x * x + y * y;
        // public readonly TFloat Sum => x + y;

        // public TFloat this[int index]
        // {
        //     get
        //     {
        //         if (index == 0) return x;
        //         if (index == 1) return y;
        //         throw new IndexOutOfRangeException("Invalid Vector2 index!");
        //     }
        //     set
        //     {
        //         if (index == 0) x = value;
        //         else if (index == 1) y = value;
        //         else throw new IndexOutOfRangeException("Invalid Vector2 index!");
        //     }
        // }

        // public static Vector2 zero => zeroVector;
        // public static Vector2 one => oneVector;
        // public static Vector2 up => upVector;
        // public static Vector2 down => downVector;
        // public static Vector2 left => leftVector;
        // public static Vector2 right => rightVector;
        // public static Vector2 positiveInfinity => positiveInfinityVector;
        // public static Vector2 negativeInfinity => negativeInfinityVector;

        // public Vector2(TFloat x, TFloat y)
        // {
        //     this.x = x;
        //     this.y = y;
        // }

        // public void Set(TFloat newX, TFloat newY)
        // {
        //     x = newX;
        //     y = newY;
        // }

        // public void Scale(Vector2 scale)
        // {
        //     x *= scale.x;
        //     y *= scale.y;
        // }

        // public void Normalize()
        // {
        //     TFloat magnitude = this.magnitude;
        //     if (magnitude > 1E-05f)
        //         this /= magnitude;
        //     else
        //         this = zero;
        // }

        // public bool Equals(Vector2 other)
        // {
        //     return this == other;
        // }

        // public string ToString(string format)
        // {
        //     return $"({x.ToString(format)}, {y.ToString(format)})";
        // }

        // public TFloat SqrMagnitude()
        // {
        //     return x * x + y * y;
        // }

        // public TFloat Length()
        // {
        //     return (TFloat)Mathf.Sqrt(x * (TFloat2)x + y * (TFloat2)y);
        // }
        // public TFloat LengthSquared() => (TFloat)(x * (TFloat2)x + y * (TFloat2)y);

        // public static Vector2 Lerp(Vector2 a, Vector2 b, TFloat t)
        // {
        //     t = Mathf.Clamp01(t);
        //     return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        // }

        // public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, TFloat t)
        // {
        //     return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        // }

        // public static Vector2 MoveTowards(Vector2 current, Vector2 target, TFloat maxDistanceDelta)
        // {
        //     var a = target - current;
        //     var magnitude = a.magnitude;
        //     if (magnitude <= maxDistanceDelta || magnitude == 0f)
        //         return target;
        //     return current + a / magnitude * maxDistanceDelta;
        // }

        // public static bool MoveTowards(ref Vector2 current, Vector2 target, TFloat maxDistanceDelta)
        // {
        //     var a = target - current;
        //     var magnitude = a.magnitude;
        //     if (magnitude <= maxDistanceDelta || magnitude == 0f)
        //     {
        //         current = target;
        //         return true;
        //     }
        //     current += a / magnitude * maxDistanceDelta;
        //     return false;
        // }

        // public static Vector2 Scale(Vector2 a, Vector2 b)
        // {
        //     return new Vector2(a.x * b.x, a.y * b.y);
        // }

        // public static Vector2 Reflect(Vector2 inDirection, Vector2 inNormal)
        // {
        //     return -2f * Dot(inNormal, inDirection) * inNormal + inDirection;
        // }

        // public static Vector2 Perpendicular(Vector2 inDirection)
        // {
        //     return new Vector2(-inDirection.y, inDirection.x);
        // }

        // public static TFloat Dot(Vector2 lhs, Vector2 rhs)
        // {
        //     return lhs.x * rhs.x + lhs.y * rhs.y;
        // }

        // public static TFloat Angle(Vector2 from, Vector2 to)
        // {
        //     TFloat num = Mathf.Sqrt(from.sqrMagnitude * to.sqrMagnitude);
        //     if (num < 1E-15f)
        //         return 0f;
        //     TFloat f = Mathf.Clamp(Dot(from, to) / num, -1f, 1f);
        //     return Mathf.Acos(f) * 57.29578f;
        // }

        // public static TFloat SignedAngle(Vector2 from, Vector2 to)
        // {
        //     TFloat num = Angle(from, to);
        //     TFloat num2 = Mathf.Sign(from.x * to.y - from.y * to.x);
        //     return num * num2;
        // }

        // public static TFloat Distance(Vector2 a, Vector2 b)
        // {
        //     return (a - b).magnitude;
        // }

        // public static Vector2 ClampMagnitude(Vector2 vector, TFloat maxLength)
        // {
        //     return vector.sqrMagnitude > maxLength * maxLength ? vector.normalized * maxLength : vector;
        // }

        // public static TFloat SqrMagnitude(Vector2 a)
        // {
        //     return a.x * a.x + a.y * a.y;
        // }

        // public static Vector2 Min(Vector2 lhs, Vector2 rhs)
        // {
        //     return new Vector2(Mathf.Min(lhs.x, rhs.x), Mathf.Min(lhs.y, rhs.y));
        // }

        // public static Vector2 Max(Vector2 lhs, Vector2 rhs)
        // {
        //     return new Vector2(Mathf.Max(lhs.x, rhs.x), Mathf.Max(lhs.y, rhs.y));
        // }

        // public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, TFloat smoothTime, TFloat maxSpeed)
        // {
        //     return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, Time.deltaTime);
        // }

        // public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, TFloat smoothTime)
        // {
        //     return SmoothDamp(current, target, ref currentVelocity, smoothTime, TFloat.PositiveInfinity, Time.deltaTime);
        // }

        // public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 currentVelocity, TFloat smoothTime, TFloat maxSpeed, TFloat deltaTime)
        // {
        //     smoothTime = Mathf.Max(0.0001f, smoothTime);
        //     TFloat num = 2f / smoothTime;
        //     TFloat num2 = num * deltaTime;
        //     TFloat d = 1f / (1f + num2 + 0.48f * num2 * num2 + 0.235f * num2 * num2 * num2);
        //     Vector2 vector = current - target;
        //     Vector2 vector2 = target;
        //     TFloat maxLength = maxSpeed * smoothTime;
        //     vector = ClampMagnitude(vector, maxLength);
        //     target = current - vector;
        //     Vector2 vector3 = (currentVelocity + num * vector) * deltaTime;
        //     currentVelocity = (currentVelocity - num * vector3) * d;
        //     Vector2 vector4 = target + (vector + vector3) * d;
        //     if (Dot(vector2 - current, vector4 - vector2) > 0f)
        //     {
        //         vector4 = vector2;
        //         currentVelocity = (vector4 - vector2) / deltaTime;
        //     }
        //     return vector4;
        // }

        // public static void Distance(ref Vector2 value1, ref Vector2 value2, out TFloat result)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     result = (TFloat)Mathf.Sqrt(num1 * num1 + num2 * num2);
        // }

        // public static TFloat DistanceSquared(Vector2 value1, Vector2 value2)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     return num1 * num1 + num2 * num2;
        // }

        // public static void DistanceSquared(ref Vector2 value1, ref Vector2 value2, out TFloat result)
        // {
        //     TFloat num1 = value1.x - value2.x;
        //     TFloat num2 = value1.y - value2.y;
        //     result = num1 * num1 + num2 * num2;
        // }

        // public static Vector2 Normalize(Vector2 value)
        // {
        //     TFloat num1 = value.x * value.x + value.y * value.y;
        //     if (num1 < 9.99999974737875E-06)
        //         return value;
        //     TFloat num2 = 1f / (TFloat)Mathf.Sqrt(num1);
        //     return new Vector2(value.x * num2, value.y * num2);
        // }

        // public static void Normalize(ref Vector2 value, out Vector2 result)
        // {
        //     TFloat num1 = value.x * value.x + value.y * value.y;
        //     if (num1 < 9.99999974737875E-06)
        //     {
        //         result = value;
        //     }
        //     else
        //     {
        //         TFloat num2 = 1f / (TFloat)Mathf.Sqrt(num1);
        //         result = new Vector2(value.x * num2, value.y * num2);
        //     }
        // }

        // public static void Reflect(ref Vector2 vector, ref Vector2 normal, out Vector2 result)
        // {
        //     TFloat num = vector.x * normal.x + vector.y * normal.y;
        //     result = new Vector2(vector.x - 2f * num * normal.x, vector.y - 2f * num * normal.y);
        // }

        // public static void Min(ref Vector2 value1, ref Vector2 value2, out Vector2 result)
        // {
        //     result = new Vector2(
        //         value1.x < value2.x ? value1.x : value2.x,
        //         value1.y < value2.y ? value1.y : value2.y);
        // }

        // public static void Max(ref Vector2 value1, ref Vector2 value2, out Vector2 result)
        // {
        //     result = new Vector2(
        //         value1.x > value2.x ? value1.x : value2.x,
        //         value1.y > value2.y ? value1.y : value2.y);
        // }

        // public static Vector2 Clamp(Vector2 value1, Vector2 min, Vector2 max)
        // {
        //     return new Vector2(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y));
        // }

        // public static void Clamp(ref Vector2 value1, ref Vector2 min, ref Vector2 max, out Vector2 result)
        // {
        //     result = new Vector2(
        //         Mathf.Clamp(value1.x, min.x, max.x),
        //         Mathf.Clamp(value1.y, min.y, max.y));
        // }

        // public static void Lerp(ref Vector2 value1, ref Vector2 value2, TFloat amount, out Vector2 result)
        // {
        //     result = new Vector2(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount);
        // }

        // public static Vector2 SmoothStep(Vector2 value1, Vector2 value2, TFloat amount)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     return new Vector2(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount);
        // }

        // public static void SmoothStep(ref Vector2 value1, ref Vector2 value2, TFloat amount, out Vector2 result)
        // {
        //     amount = Mathf.Clamp01(amount);
        //     amount = amount * amount * (3f - 2f * amount);
        //     result = new Vector2(
        //         value1.x + (value2.x - value1.x) * amount,
        //         value1.y + (value2.y - value1.y) * amount);
        // }

        // public static Vector2 Negate(Vector2 value) => new Vector2(-value.x, -value.y);
        // public static void Negate(ref Vector2 value, out Vector2 result) => result = new Vector2(-value.x, -value.y);
        // public static void Dot(ref Vector2 value1, ref Vector2 value2, out TFloat result) => result = value1.x * value2.x + value1.y * value2.y;
        // public static void Angle(ref Vector2 from, ref Vector2 to, out TFloat result)
        // {
        //     from.Normalize();
        //     to.Normalize();
        //     Dot(ref from, ref to, out TFloat result1);
        //     result = Mathf.Acos(Mathf.Clamp(result1, -1f, 1f)) * 57.29578f;
        // }

        // public static Vector2 Add(Vector2 value1, Vector2 value2) => new Vector2(value1.x + value2.x, value1.y + value2.y);
        // public static void Add(ref Vector2 value1, ref Vector2 value2, out Vector2 result) => result = new Vector2(value1.x + value2.x, value1.y + value2.y);
        // public static Vector2 Sub(Vector2 value1, Vector2 value2) => new Vector2(value1.x - value2.x, value1.y - value2.y);
        // public static void Sub(ref Vector2 value1, ref Vector2 value2, out Vector2 result) => result = new Vector2(value1.x - value2.x, value1.y - value2.y);
        // public static void Subtract(ref Vector2 value1, ref Vector2 value2, out Vector2 result) => result = new Vector2(value1.x - value2.x, value1.y - value2.y);
        // public static Vector2 Multiply(Vector2 value1, Vector2 value2) => new Vector2(value1.x * value2.x, value1.y * value2.y);
        // public static void Multiply(ref Vector2 value1, ref Vector2 value2, out Vector2 result) => result = new Vector2(value1.x * value2.x, value1.y * value2.y);
        // public static Vector2 Multiply(Vector2 value1, TFloat scaleFactor) => new Vector2(value1.x * scaleFactor, value1.y * scaleFactor);
        // public static void Multiply(ref Vector2 value1, TFloat scaleFactor, out Vector2 result) => result = new Vector2(value1.x * scaleFactor, value1.y * scaleFactor);
        // public static Vector2 Divide(Vector2 value1, Vector2 value2) => new Vector2(value1.x / value2.x, value1.y / value2.y);
        // public static void Divide(ref Vector2 value1, ref Vector2 value2, out Vector2 result) => result = new Vector2(value1.x / value2.x, value1.y / value2.y);
        // public static Vector2 Divide(Vector2 value1, TFloat divider) => new Vector2(value1.x / divider, value1.y / divider);
        // public static void Divide(ref Vector2 value1, TFloat divider, out Vector2 result) => result = new Vector2(value1.x / divider, value1.y / divider);

        // public override string ToString()
        // {
        //     return $"({x:F1}, {y:F1})";
        // }

        // public override int GetHashCode()
        // {
        //     return x.GetHashCode() ^ y.GetHashCode() << 2;
        // }

        // public override bool Equals(object other)
        // {
        //     return other is Vector2 other2 && Equals(other2);
        // }

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator /(Vector2 a, Vector2 b) => new Vector2(a.x / b.x, a.y / b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator *(Vector2 a, TFloat d) => new Vector2(a.x * d, a.y * d);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator *(TFloat d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator /(Vector2 a, TFloat d) => new Vector2(a.x / d, a.y / d);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(Vector2 lhs, Vector2 rhs) => (lhs - rhs).sqrMagnitude < 9.9999994E-11f;
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(Vector2 lhs, Vector2 rhs) => !(lhs == rhs);
        // public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        // public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);

        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector2 operator +(UnityEngine.Vector2 a, Vector2 b) => new UnityEngine.Vector2(a.x + b.x, a.y + b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector2 operator -(UnityEngine.Vector2 a, Vector2 b) => new UnityEngine.Vector2(a.x - b.x, a.y - b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector2 operator *(UnityEngine.Vector2 a, Vector2 b) => new UnityEngine.Vector2(a.x * b.x, a.y * b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static UnityEngine.Vector2 operator /(UnityEngine.Vector2 a, Vector2 b) => new UnityEngine.Vector2(a.x / b.x, a.y / b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator +(Vector2 a, UnityEngine.Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator -(Vector2 a, UnityEngine.Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator *(Vector2 a, UnityEngine.Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static Vector2 operator /(Vector2 a, UnityEngine.Vector2 b) => new Vector2(a.x / b.x, a.y / b.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator ==(UnityEngine.Vector2 lhs, Vector2 rhs) => (lhs - rhs).sqrMagnitude < 9.9999994E-11f;
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static bool operator !=(UnityEngine.Vector2 lhs, Vector2 rhs) => !(lhs == rhs);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator UnityEngine.Vector2(Vector2 v) => new UnityEngine.Vector2(v.x, v.y);
        // [MethodImpl(MethodImplOptions.AggressiveInlining)]
        // public static implicit operator Vector2(UnityEngine.Vector2 v) => new Vector2(v.x, v.y);

        // public static void Abs(ref Vector2 v, out Vector2 result)
        // {
        //     result.x = v.x < 0 ? -v.x : v.x;
        //     result.y = v.y < 0 ? -v.y : v.y;
        // }

        // public static Vector2 Abs(Vector2 v)
        // {
        //     Abs(ref v, out Vector2 result);
        //     return result;
        // }

        // public static Vector2 Zero => zero;
        // public static Vector2 UnitX => right;
        // public static Vector2 UnitY => up;
    }
}
