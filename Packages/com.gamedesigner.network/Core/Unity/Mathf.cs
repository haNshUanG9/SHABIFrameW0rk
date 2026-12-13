using System;
using System.Runtime.CompilerServices;
#if ENABLE_SFLOAT
using SoftFloat;
using TFloat = SoftFloat.sfloat;
using TFloat2 = SoftFloat.bigfloat;
#else
using TFloat = System.Single;
using TFloat2 = System.Double;
#endif

namespace Net
{
    public struct Mathf
    {
        #region 源码
        public static readonly TFloat PI = 3.1415927f;
        public static readonly TFloat Infinity = TFloat.PositiveInfinity;
        public static readonly TFloat NegativeInfinity = TFloat.NegativeInfinity;
        public static readonly TFloat _Deg2Rad = 0.017453292f;
        public static readonly TFloat _Rad2Deg = 57.29578f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Sin(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Sin(f);
#else
            return (TFloat)Math.Sin(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Cos(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Cos(f);
#else
            return (TFloat)Math.Cos(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Tan(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Tan(f);
#else
            return (TFloat)Math.Tan(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Asin(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Asin(f);
#else
            return (TFloat)Math.Asin(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Acos(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Acos(f);
#else
            return (TFloat)Math.Acos(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Atan(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.atanf(f);
#else
            return (TFloat)Math.Atan(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Atan2(TFloat y, TFloat x)
        {
#if ENABLE_SFLOAT
            return libm.atan2f(y, x);
#else
            return (TFloat)Math.Atan2(y, x);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Sqrt(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Sqrt(f);
#else
            return (TFloat)Math.Sqrt(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Abs(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Abs(f);
#else
            return Math.Abs(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Abs(int value)
        {
            return Math.Abs(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Min(TFloat a, TFloat b)
        {
            return (a >= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Min(params TFloat[] values)
        {
            int num = values.Length;
            TFloat result;
            if (num == 0)
            {
                result = 0f;
            }
            else
            {
                TFloat num2 = values[0];
                for (int i = 1; i < num; i++)
                {
                    if (values[i] < num2)
                    {
                        num2 = values[i];
                    }
                }
                result = num2;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Min(int a, int b)
        {
            return (a >= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Min(params int[] values)
        {
            int num = values.Length;
            int result;
            if (num == 0)
            {
                result = 0;
            }
            else
            {
                int num2 = values[0];
                for (int i = 1; i < num; i++)
                {
                    if (values[i] < num2)
                    {
                        num2 = values[i];
                    }
                }
                result = num2;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Max(TFloat a, TFloat b)
        {
            return (a <= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Max(params TFloat[] values)
        {
            int num = values.Length;
            TFloat result;
            if (num == 0)
            {
                result = 0f;
            }
            else
            {
                TFloat num2 = values[0];
                for (int i = 1; i < num; i++)
                {
                    if (values[i] > num2)
                    {
                        num2 = values[i];
                    }
                }
                result = num2;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Max(int a, int b)
        {
            return (a <= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Max(params int[] values)
        {
            int num = values.Length;
            int result;
            if (num == 0)
            {
                result = 0;
            }
            else
            {
                int num2 = values[0];
                for (int i = 1; i < num; i++)
                {
                    if (values[i] > num2)
                    {
                        num2 = values[i];
                    }
                }
                result = num2;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Pow(TFloat f, TFloat p)
        {
#if ENABLE_SFLOAT
            return libm.powf(f, p);
#else
            return (TFloat)Math.Pow(f, p);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Exp(TFloat power)
        {
#if ENABLE_SFLOAT
            return libm.expf(power);
#else
            return (TFloat)Math.Exp(power);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Log(TFloat f, TFloat p)
        {
#if ENABLE_SFLOAT
            return libm.Log(f, p);
#else
            return (TFloat)Math.Log(f, p);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Log(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.logf(f);
#else
            return (TFloat)Math.Log(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Log10(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.Log10(f);
#else
            return (TFloat)Math.Log10(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Ceil(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.ceilf(f);
#else
            return (TFloat)Math.Ceiling(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Floor(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.floorf(f);
#else
            return (TFloat)Math.Floor(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Round(TFloat f)
        {
#if ENABLE_SFLOAT
            return libm.roundf(f);
#else
            return (TFloat)Math.Round(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int CeilToInt(TFloat f)
        {
#if ENABLE_SFLOAT
            return (int)libm.ceilf(f);
#else
            return (int)Math.Ceiling(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int FloorToInt(TFloat f)
        {
#if ENABLE_SFLOAT
            return (int)libm.floorf(f);
#else
            return (int)Math.Floor(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int RoundToInt(TFloat f)
        {
#if ENABLE_SFLOAT
            return (int)libm.roundf(f);
#else
            return (int)Math.Round(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Sign(TFloat f)
        {
            return (f < 0f) ? -1f : 1f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Clamp(TFloat value, TFloat min, TFloat max)
        {
            if (value < min)
            {
                value = min;
            }
            else if (value > max)
            {
                value = max;
            }
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                value = min;
            }
            else if (value > max)
            {
                value = max;
            }
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Clamp01(TFloat value)
        {
            TFloat result;
            if (value < 0f)
            {
                result = 0f;
            }
            else if (value > 1f)
            {
                result = 1f;
            }
            else
            {
                result = value;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Lerp(TFloat a, TFloat b, TFloat t)
        {
            return a + (b - a) * Clamp01(t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat LerpUnclamped(TFloat a, TFloat b, TFloat t)
        {
            return a + (b - a) * t;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat LerpAngle(TFloat a, TFloat b, TFloat t)
        {
            TFloat num = Repeat(b - a, 360f);
            if (num > 180f)
            {
                num -= 360f;
            }
            return a + num * Clamp01(t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat MoveTowards(TFloat current, TFloat target, TFloat maxDelta)
        {
            TFloat result;
            if (Abs(target - current) <= maxDelta)
            {
                result = target;
            }
            else
            {
                result = current + Sign(target - current) * maxDelta;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat MoveTowardsAngle(TFloat current, TFloat target, TFloat maxDelta)
        {
            TFloat num = DeltaAngle(current, target);
            TFloat result;
            if (-maxDelta < num && num < maxDelta)
            {
                result = target;
            }
            else
            {
                target = current + num;
                result = MoveTowards(current, target, maxDelta);
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat SmoothStep(TFloat from, TFloat to, TFloat t)
        {
            t = Clamp01(t);
            t = -2f * t * t * t + 3f * t * t;
            return to * t + from * (1f - t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Gamma(TFloat value, TFloat absmax, TFloat gamma)
        {
            bool flag = false;
            if (value < 0f)
            {
                flag = true;
            }
            TFloat num = Abs(value);
            TFloat result;
            if (num > absmax)
            {
                result = ((!flag) ? num : (-num));
            }
            else
            {
                TFloat num2 = Pow(num / absmax, gamma) * absmax;
                result = ((!flag) ? num2 : (-num2));
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat SmoothDamp(TFloat current, TFloat target, ref TFloat currentVelocity, TFloat smoothTime, TFloat maxSpeed, TFloat deltaTime)
        {
            smoothTime = Max(0.0001f, smoothTime);
            TFloat num = 2f / smoothTime;
            TFloat num2 = num * deltaTime;
            TFloat num3 = 1f / (1f + num2 + 0.48f * num2 * num2 + 0.235f * num2 * num2 * num2);
            TFloat num4 = current - target;
            TFloat num5 = target;
            TFloat num6 = maxSpeed * smoothTime;
            num4 = Clamp(num4, -num6, num6);
            target = current - num4;
            TFloat num7 = (currentVelocity + num * num4) * deltaTime;
            currentVelocity = (currentVelocity - num * num7) * num3;
            TFloat num8 = target + (num4 + num7) * num3;
            if (num5 - current > 0f == num8 > num5)
            {
                num8 = num5;
                currentVelocity = (num8 - num5) / deltaTime;
            }
            return num8;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat SmoothDampAngle(TFloat current, TFloat target, ref TFloat currentVelocity, TFloat smoothTime, TFloat maxSpeed, TFloat deltaTime)
        {
            target = current + DeltaAngle(current, target);
            return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Repeat(TFloat t, TFloat length)
        {
            return Clamp(t - Floor(t / length) * length, 0f, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat PingPong(TFloat t, TFloat length)
        {
            t = Repeat(t, length * 2f);
            return length - Abs(t - length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat InverseLerp(TFloat a, TFloat b, TFloat value)
        {
            TFloat result;
            if (a != b)
            {
                result = Clamp01((value - a) / (b - a));
            }
            else
            {
                result = 0f;
            }
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat DeltaAngle(TFloat current, TFloat target)
        {
            TFloat num = Repeat(target - current, 360f);
            if (num > 180f)
            {
                num -= 360f;
            }
            return num;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool LineIntersection(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, ref Vector2 result)
        {
            TFloat num = p2.x - p1.x;
            TFloat num2 = p2.y - p1.y;
            TFloat num3 = p4.x - p3.x;
            TFloat num4 = p4.y - p3.y;
            TFloat num5 = num * num4 - num2 * num3;
            bool result2;
            if (num5 == 0f)
            {
                result2 = false;
            }
            else
            {
                TFloat num6 = p3.x - p1.x;
                TFloat num7 = p3.y - p1.y;
                TFloat num8 = (num6 * num4 - num7 * num3) / num5;
                result = new Vector2(p1.x + num8 * num, p1.y + num8 * num2);
                result2 = true;
            }
            return result2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool LineSegmentIntersection(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, ref Vector2 result)
        {
            TFloat num = p2.x - p1.x;
            TFloat num2 = p2.y - p1.y;
            TFloat num3 = p4.x - p3.x;
            TFloat num4 = p4.y - p3.y;
            TFloat num5 = num * num4 - num2 * num3;
            bool result2;
            if (num5 == 0f)
            {
                result2 = false;
            }
            else
            {
                TFloat num6 = p3.x - p1.x;
                TFloat num7 = p3.y - p1.y;
                TFloat num8 = (num6 * num4 - num7 * num3) / num5;
                if (num8 < 0f || num8 > 1f)
                {
                    result2 = false;
                }
                else
                {
                    TFloat num9 = (num6 * num2 - num7 * num) / num5;
                    if (num9 < 0f || num9 > 1f)
                    {
                        result2 = false;
                    }
                    else
                    {
                        result = new Vector2(p1.x + num8 * num, p1.y + num8 * num2);
                        result2 = true;
                    }
                }
            }
            return result2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long RandomToLong(Random r)
        {
            byte[] array = new byte[8];
            r.NextBytes(array);
            // Fixed byte order (big-endian) to avoid BitConverter's platform endian dependency
            ulong value = ((ulong)array[0] << 56) | ((ulong)array[1] << 48) |
                          ((ulong)array[2] << 40) | ((ulong)array[3] << 32) |
                          ((ulong)array[4] << 24) | ((ulong)array[5] << 16) |
                          ((ulong)array[6] << 8)  | (ulong)array[7];
            return (long)(value & 0x7FFFFFFFFFFFFFFFUL);
        }
        #endregion

        #region 网上代码
        public static readonly TFloat Epsilon = 0.00001F;

        public const float CosAngle20 = 0.9396926208f;
        public const float CompareEpsilon = 0.000001f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Rad2Deg(TFloat radians)
        {
#if ENABLE_SFLOAT
            return radians * 180 / libm.PI;
#else
            return (TFloat)(radians * 180 / Math.PI);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat Deg2Rad(TFloat degrees)
        {
#if ENABLE_SFLOAT
            return degrees * libm.PI / 180;
#else
            return (TFloat)(degrees * Math.PI / 180);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 Rad2Deg(Vector3 radians)
        {
#if ENABLE_SFLOAT
            return new Vector3(
                               radians.x * 180 / libm.PI,
                               radians.y * 180 / libm.PI,
                               radians.z * 180 / libm.PI);
#else
            return new Vector3(
                               (TFloat)(radians.x * 180 / Math.PI),
                               (TFloat)(radians.y * 180 / Math.PI),
                               (TFloat)(radians.z * 180 / Math.PI));
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 Deg2Rad(Vector3 degrees)
        {
#if ENABLE_SFLOAT
            return new Vector3(
                               degrees.x * libm.PI / 180,
                               degrees.y * libm.PI / 180,
                               degrees.z * libm.PI / 180);
#else
            return new Vector3(
                               (TFloat)(degrees.x * Math.PI / 180),
                               (TFloat)(degrees.y * Math.PI / 180),
                               (TFloat)(degrees.z * Math.PI / 180));
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CompareApproximate(TFloat f0, TFloat f1)
        {
            TFloat epsilon = 0.000001f;
#if ENABLE_SFLOAT
            return libm.Abs(f0 - f1) < epsilon;
#else
            return Math.Abs(f0 - f1) < epsilon;
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CompareApproximate(TFloat f0, TFloat f1, TFloat epsilon)
        {
#if ENABLE_SFLOAT
            return libm.Abs(f0 - f1) < epsilon;
#else
            return Math.Abs(f0 - f1) < epsilon;
#endif
        }

#if ENABLE_SFLOAT
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CompareApproximate(bigfloat f0, bigfloat f1)
        {
            return CompareApproximate(f0, f1, (TFloat)CompareEpsilon);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CompareApproximate(bigfloat f0, bigfloat f1, TFloat epsilon)
        {
            return bigfloat.Abs(f0 - f1) < epsilon;
        }
#else
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CompareApproximate(TFloat2 f0, TFloat2 f1, TFloat epsilon = CompareEpsilon)
        {
            return Math.Abs(f0 - f1) < epsilon;
        }
#endif

        /// <summary>
        /// 计算曼哈顿距离
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat ManhattanDistance(Vector2 a, Vector2 b)
        {
#if ENABLE_SFLOAT
            return libm.Abs(a.x - b.x) + libm.Abs(a.y - b.y);
#else
            return Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat ManhattanDistance(Vector3 a, Vector3 b)
        {
#if ENABLE_SFLOAT
            return libm.Abs(a.x - b.x) + libm.Abs(a.y - b.y) + libm.Abs(a.z - b.z);
#else
            return Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y) + Math.Abs(a.z - b.z);
#endif
        }
        #endregion

        #region TFloat2 重载

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Sqrt(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Sqrt(f);
#else
            return (TFloat2)Math.Sqrt(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Abs(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Abs(f);
#else
            return Math.Abs(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Min(TFloat2 a, TFloat2 b)
        {
            return (a >= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Min(params TFloat2[] values)
        {
            int num = values.Length;
            if (num == 0) return 0d;
            TFloat2 num2 = values[0];
            for (int i = 1; i < num; i++)
            {
                if (values[i] < num2) num2 = values[i];
            }
            return num2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Max(TFloat2 a, TFloat2 b)
        {
            return (a <= b) ? b : a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Max(params TFloat2[] values)
        {
            int num = values.Length;
            if (num == 0) return 0d;
            TFloat2 num2 = values[0];
            for (int i = 1; i < num; i++)
            {
                if (values[i] > num2) num2 = values[i];
            }
            return num2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Clamp(TFloat2 value, TFloat2 min, TFloat2 max)
        {
            if (value < min) value = min;
            else if (value > max) value = max;
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Clamp01(TFloat2 value)
        {
            if (value < 0d) return 0d;
            if (value > 1d) return 1d;
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Sign(TFloat2 f)
        {
            return (f < 0d) ? -1d : 1d;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Lerp(TFloat2 a, TFloat2 b, TFloat2 t)
        {
            return a + (b - a) * Clamp01(t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 LerpUnclamped(TFloat2 a, TFloat2 b, TFloat2 t)
        {
            return a + (b - a) * t;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Ceil(TFloat2 f)
        {
#if ENABLE_SFLOAT
            long truncated = (long)f;
            bigfloat bf = (bigfloat)truncated;
            if (f > bf) return (bigfloat)(truncated + 1);
            return bf;
#else
            return Math.Ceiling(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Floor(TFloat2 f)
        {
#if ENABLE_SFLOAT
            long truncated = (long)f;
            bigfloat bf = (bigfloat)truncated;
            if (f < bf) return (bigfloat)(truncated - 1);
            return bf;
#else
            return Math.Floor(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Round(TFloat2 f)
        {
#if ENABLE_SFLOAT
            long truncated = (long)f;
            bigfloat absF = bigfloat.Abs(f);
            bigfloat absTrunc = bigfloat.Abs((bigfloat)truncated);
            bigfloat frac = absF - absTrunc;
            if (frac < 0.5d) return (bigfloat)truncated;
            if (frac > 0.5d) return (bigfloat)(truncated + (f > 0d ? 1 : -1));
            if ((truncated & 1) == 0) return (bigfloat)truncated;
            return (bigfloat)(truncated + (f > 0d ? 1 : -1));
#else
            return Math.Round(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int CeilToInt(TFloat2 f)
        {
#if ENABLE_SFLOAT
            long truncated = (long)f;
            if (f > (bigfloat)truncated) return (int)(truncated + 1);
            return (int)truncated;
#else
            return (int)Math.Ceiling(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int FloorToInt(TFloat2 f)
        {
#if ENABLE_SFLOAT
            long truncated = (long)f;
            if (f < (bigfloat)truncated) return (int)(truncated - 1);
            return (int)truncated;
#else
            return (int)Math.Floor(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int RoundToInt(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return (int)Round(f);
#else
            return (int)Math.Round(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Repeat(TFloat2 t, TFloat2 length)
        {
            return Clamp(t - Floor(t / length) * length, 0d, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 DeltaAngle(TFloat2 current, TFloat2 target)
        {
            TFloat2 num = Repeat(target - current, 360d);
            if (num > 180d) num -= 360d;
            return num;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 PingPong(TFloat2 t, TFloat2 length)
        {
            t = Repeat(t, length * 2d);
            return length - Abs(t - length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 InverseLerp(TFloat2 a, TFloat2 b, TFloat2 value)
        {
            if (a != b) return Clamp01((value - a) / (b - a));
            return 0d;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 LerpAngle(TFloat2 a, TFloat2 b, TFloat2 t)
        {
            TFloat2 num = Repeat(b - a, 360d);
            if (num > 180d) num -= 360d;
            return a + num * Clamp01(t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 MoveTowards(TFloat2 current, TFloat2 target, TFloat2 maxDelta)
        {
            if (Abs(target - current) <= maxDelta) return target;
            return current + Sign(target - current) * maxDelta;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 MoveTowardsAngle(TFloat2 current, TFloat2 target, TFloat2 maxDelta)
        {
            TFloat2 num = DeltaAngle(current, target);
            if (-maxDelta < num && num < maxDelta) return target;
            target = current + num;
            return MoveTowards(current, target, maxDelta);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 SmoothStep(TFloat2 from, TFloat2 to, TFloat2 t)
        {
            t = Clamp01(t);
            t = -2d * t * t * t + 3d * t * t;
            return to * t + from * (1d - t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Gamma(TFloat2 value, TFloat2 absmax, TFloat2 gamma)
        {
            bool flag = false;
            if (value < 0d) flag = true;
            TFloat2 num = Abs(value);
            if (num > absmax) return flag ? -num : num;
            TFloat2 num2 = Pow(num / absmax, gamma) * absmax;
            return flag ? -num2 : num2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 SmoothDamp(TFloat2 current, TFloat2 target, ref TFloat2 currentVelocity, TFloat2 smoothTime, TFloat2 maxSpeed, TFloat2 deltaTime)
        {
            smoothTime = Max(0.0001d, smoothTime);
            TFloat2 num = 2d / smoothTime;
            TFloat2 num2 = num * deltaTime;
            TFloat2 num3 = 1d / (1d + num2 + 0.48d * num2 * num2 + 0.235d * num2 * num2 * num2);
            TFloat2 num4 = current - target;
            TFloat2 num5 = target;
            TFloat2 num6 = maxSpeed * smoothTime;
            num4 = Clamp(num4, -num6, num6);
            target = current - num4;
            TFloat2 num7 = (currentVelocity + num * num4) * deltaTime;
            currentVelocity = (currentVelocity - num * num7) * num3;
            TFloat2 num8 = target + (num4 + num7) * num3;
            if (num5 - current > 0d == num8 > num5)
            {
                num8 = num5;
                currentVelocity = (num8 - num5) / deltaTime;
            }
            return num8;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 SmoothDampAngle(TFloat2 current, TFloat2 target, ref TFloat2 currentVelocity, TFloat2 smoothTime, TFloat2 maxSpeed, TFloat2 deltaTime)
        {
            target = current + DeltaAngle(current, target);
            return SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Sin(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Sin(f);
#else
            return Math.Sin(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Cos(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Cos(f);
#else
            return Math.Cos(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Tan(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Tan(f);
#else
            return Math.Tan(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Asin(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Asin(f);
#else
            return Math.Asin(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Acos(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Acos(f);
#else
            return Math.Acos(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Atan(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Atan(f);
#else
            return Math.Atan(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Atan2(TFloat2 y, TFloat2 x)
        {
#if ENABLE_SFLOAT
            return bigfloat.Atan2(y, x);
#else
            return Math.Atan2(y, x);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Pow(TFloat2 f, TFloat2 p)
        {
#if ENABLE_SFLOAT
            return bigfloat.Pow(f, p);
#else
            return Math.Pow(f, p);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Exp(TFloat2 power)
        {
#if ENABLE_SFLOAT
            return bigfloat.Exp(power);
#else
            return Math.Exp(power);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Log(TFloat2 f, TFloat2 p)
        {
#if ENABLE_SFLOAT
            return bigfloat.Log(f, p);
#else
            return Math.Log(f, p);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Log(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Log(f);
#else
            return Math.Log(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Log10(TFloat2 f)
        {
#if ENABLE_SFLOAT
            return bigfloat.Log10(f);
#else
            return Math.Log10(f);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Rad2Deg(TFloat2 radians)
        {
#if ENABLE_SFLOAT
            return radians * 180d / bigfloat.Pi;
#else
            return radians * 180d / (TFloat2)Math.PI;
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TFloat2 Deg2Rad(TFloat2 degrees)
        {
#if ENABLE_SFLOAT
            return degrees * bigfloat.Pi / 180d;
#else
            return degrees * (TFloat2)Math.PI / 180d;
#endif
        }

        #endregion
    }
}
