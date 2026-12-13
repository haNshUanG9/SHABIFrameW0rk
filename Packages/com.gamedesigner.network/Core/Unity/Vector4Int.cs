using System;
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
    [Serializable]
    public struct Vector4Int : IEquatable<Vector4Int>
    {
        public int x;
        public int y;
        public int z;
        public int w;

        private static readonly Vector4Int zeroVector = new Vector4Int(0, 0, 0, 0);
        private static readonly Vector4Int oneVector = new Vector4Int(1, 1, 1, 1);

        public int this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return x;
                    case 1: return y;
                    case 2: return z;
                    case 3: return w;
                    default: throw new IndexOutOfRangeException("Invalid Vector4Int index!");
                }
            }
            set
            {
                switch (index)
                {
                    case 0: x = value; break;
                    case 1: y = value; break;
                    case 2: z = value; break;
                    case 3: w = value; break;
                    default: throw new IndexOutOfRangeException("Invalid Vector4Int index!");
                }
            }
        }

        [Newtonsoft_X.Json.JsonIgnore]
        public TFloat magnitude => Mathf.Sqrt(Dot(this, this));
        public int sqrMagnitude => Dot(this, this);

        public static Vector4Int zero => zeroVector;
        public static Vector4Int one => oneVector;

        public Vector4Int(int x, int y, int z, int w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public Vector4Int(int x, int y, int z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            w = 0;
        }

        public Vector4Int(int x, int y)
        {
            this.x = x;
            this.y = y;
            z = 0;
            w = 0;
        }

        public void Set(int newX, int newY, int newZ, int newW)
        {
            x = newX;
            y = newY;
            z = newZ;
            w = newW;
        }

        public void Scale(Vector4Int scale)
        {
            x *= scale.x;
            y *= scale.y;
            z *= scale.z;
            w *= scale.w;
        }

        public bool Equals(Vector4Int other) => this == other;

        public int SqrMagnitude() => Dot(this, this);

        public TFloat Length() => Mathf.Sqrt(x * x + y * y + z * z + w * w);
        public int LengthSquared() => x * x + y * y + z * z + w * w;

        public static Vector4Int Scale(Vector4Int a, Vector4Int b) => new Vector4Int(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
        public static int Dot(Vector4Int a, Vector4Int b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static TFloat Distance(Vector4Int a, Vector4Int b) => Mathf.Sqrt(DistanceSquared(a, b));
        public static TFloat Magnitude(Vector4Int a) => Mathf.Sqrt(Dot(a, a));
        public static int SqrMagnitude(Vector4Int a) => Dot(a, a);
        public static Vector4Int Min(Vector4Int lhs, Vector4Int rhs) => new Vector4Int(Math.Min(lhs.x, rhs.x), Math.Min(lhs.y, rhs.y), Math.Min(lhs.z, rhs.z), Math.Min(lhs.w, rhs.w));
        public static Vector4Int Max(Vector4Int lhs, Vector4Int rhs) => new Vector4Int(Math.Max(lhs.x, rhs.x), Math.Max(lhs.y, rhs.y), Math.Max(lhs.z, rhs.z), Math.Max(lhs.w, rhs.w));

        public static void Distance(ref Vector4Int value1, ref Vector4Int value2, out TFloat result)
        {
            int num1 = value1.x - value2.x;
            int num2 = value1.y - value2.y;
            int num3 = value1.z - value2.z;
            int num4 = value1.w - value2.w;
            int num5 = num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4;
            result = Mathf.Sqrt(num5);
        }

        public static int DistanceSquared(Vector4Int value1, Vector4Int value2)
        {
            int num1 = value1.x - value2.x;
            int num2 = value1.y - value2.y;
            int num3 = value1.z - value2.z;
            int num4 = value1.w - value2.w;
            return num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4;
        }

        public static void DistanceSquared(ref Vector4Int value1, ref Vector4Int value2, out int result)
        {
            int num1 = value1.x - value2.x;
            int num2 = value1.y - value2.y;
            int num3 = value1.z - value2.z;
            int num4 = value1.w - value2.w;
            result = num1 * num1 + num2 * num2 + num3 * num3 + num4 * num4;
        }

        public static void Dot(ref Vector4Int vector1, ref Vector4Int vector2, out int result) => result = vector1.x * vector2.x + vector1.y * vector2.y + vector1.z * vector2.z + vector1.w * vector2.w;
        public static void Min(ref Vector4Int value1, ref Vector4Int value2, out Vector4Int result)
        {
            result.x = value1.x < value2.x ? value1.x : value2.x;
            result.y = value1.y < value2.y ? value1.y : value2.y;
            result.z = value1.z < value2.z ? value1.z : value2.z;
            result.w = value1.w < value2.w ? value1.w : value2.w;
        }

        public static void Max(ref Vector4Int value1, ref Vector4Int value2, out Vector4Int result)
        {
            result.x = value1.x > value2.x ? value1.x : value2.x;
            result.y = value1.y > value2.y ? value1.y : value2.y;
            result.z = value1.z > value2.z ? value1.z : value2.z;
            result.w = value1.w > value2.w ? value1.w : value2.w;
        }

        public static Vector4Int Clamp(Vector4Int value1, Vector4Int min, Vector4Int max)
        {
            int num1 = value1.x > max.x ? max.x : value1.x;
            int num2 = num1 < min.x ? min.x : num1;
            int num3 = value1.y > max.y ? max.y : value1.y;
            int num4 = num3 < min.y ? min.y : num3;
            int num5 = value1.z > max.z ? max.z : value1.z;
            int num6 = num5 < min.z ? min.z : num5;
            int num7 = value1.w > max.w ? max.w : value1.w;
            int num8 = num7 < min.w ? min.w : num7;
            return new Vector4Int(num2, num4, num6, num8);
        }

        public static void Clamp(ref Vector4Int value1, ref Vector4Int min, ref Vector4Int max, out Vector4Int result)
        {
            int num1 = value1.x > max.x ? max.x : value1.x;
            int num2 = num1 < min.x ? min.x : num1;
            int num3 = value1.y > max.y ? max.y : value1.y;
            int num4 = num3 < min.y ? min.y : num3;
            int num5 = value1.z > max.z ? max.z : value1.z;
            int num6 = num5 < min.z ? min.z : num5;
            int num7 = value1.w > max.w ? max.w : value1.w;
            int num8 = num7 < min.w ? min.w : num7;
            result = new Vector4Int(num2, num4, num6, num8);
        }

        public static Vector4Int Negate(Vector4Int value) => new Vector4Int(-value.x, -value.y, -value.z, -value.w);
        public static void Negate(ref Vector4Int value, out Vector4Int result) => result = new Vector4Int(-value.x, -value.y, -value.z, -value.w);
        public static Vector4Int Add(Vector4Int value1, Vector4Int value2) => new Vector4Int(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z, value1.w + value2.w);
        public static void Add(ref Vector4Int value1, ref Vector4Int value2, out Vector4Int result) => result = new Vector4Int(value1.x + value2.x, value1.y + value2.y, value1.z + value2.z, value1.w + value2.w);
        public static Vector4Int Sub(Vector4Int value1, Vector4Int value2) => new Vector4Int(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z, value1.w - value2.w);
        public static void Sub(ref Vector4Int value1, ref Vector4Int value2, out Vector4Int result) => result = new Vector4Int(value1.x - value2.x, value1.y - value2.y, value1.z - value2.z, value1.w - value2.w);
        public static Vector4Int Multiply(Vector4Int value1, Vector4Int value2) => new Vector4Int(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);
        public static void Multiply(ref Vector4Int value1, ref Vector4Int value2, out Vector4Int result) => result = new Vector4Int(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);

        public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() << 2 ^ z.GetHashCode() >> 2 ^ w.GetHashCode() >> 1;
        public override bool Equals(object other) => other is Vector4Int other2 && Equals(other2);
        public override string ToString() => $"({x}, {y}, {z}, {w})";

        public static Vector4Int operator +(Vector4Int a, Vector4Int b) => new Vector4Int(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4Int operator -(Vector4Int a, Vector4Int b) => new Vector4Int(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static Vector4Int operator -(Vector4Int a) => new Vector4Int(-a.x, -a.y, -a.z, -a.w);
        public static Vector4Int operator *(Vector4Int a, int d) => new Vector4Int(a.x * d, a.y * d, a.z * d, a.w * d);
        public static Vector4Int operator *(int d, Vector4Int a) => new Vector4Int(a.x * d, a.y * d, a.z * d, a.w * d);
        public static Vector4Int operator /(Vector4Int a, int d) => new Vector4Int(a.x / d, a.y / d, a.z / d, a.w / d);
        public static bool operator ==(Vector4Int lhs, Vector4Int rhs) => lhs.x == rhs.x && lhs.y == rhs.y && lhs.z == rhs.z && lhs.w == rhs.w;
        public static bool operator !=(Vector4Int lhs, Vector4Int rhs) => !(lhs == rhs);
        public static Vector4Int operator *(Vector4Int value1, Vector4Int value2) => new Vector4Int(value1.x * value2.x, value1.y * value2.y, value1.z * value2.z, value1.w * value2.w);
        public static Vector4Int operator /(Vector4Int value1, Vector4Int value2) => new Vector4Int(value1.x / value2.x, value1.y / value2.y, value1.z / value2.z, value1.w / value2.w);
        public static implicit operator Vector4Int(Vector3Int v) => new Vector4Int(v.x, v.y, v.z, 0);
        public static implicit operator Vector3Int(Vector4Int v) => new Vector3Int(v.x, v.y, v.z);
        public static implicit operator Vector4Int(Vector2Int v) => new Vector4Int(v.x, v.y, 0, 0);
        public static implicit operator Vector2Int(Vector4Int v) => new Vector2Int(v.x, v.y);
    }
}