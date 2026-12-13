using System;
using Net.Common;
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
    public partial struct Quaternion : IEquatable<Quaternion>
    {
        #region 实例字段
        public TFloat x;
        public TFloat y;
        public TFloat z;
        public TFloat w;
        #endregion

        #region 静态字段
        private static readonly Quaternion identityQuaternion = new(0f, 0f, 0f, 1f);
        public static readonly Quaternion zero = new(0, 0, 0, 0);
        public static readonly TFloat kEpsilon = 1E-06f;
        #endregion

        #region 属性
        public TFloat this[int index]
        {
            get
            {
                return index switch
                {
                    0 => x,
                    1 => y,
                    2 => z,
                    3 => w,
                    _ => throw new IndexOutOfRangeException("Invalid Quaternion index!")
                };
            }
            set
            {
                switch (index)
                {
                    case 0: x = value; break;
                    case 1: y = value; break;
                    case 2: z = value; break;
                    case 3: w = value; break;
                    default: throw new IndexOutOfRangeException("Invalid Quaternion index!");
                }
            }
        }

        public Vector3 eulerAngles
        {
            get
            {
                Matrix4x4 m = QuaternionToMatrix(this);
                return MatrixToEuler(m) * 180f / Mathf.PI;
            }
            set => this = Euler(value);
        }

        [Newtonsoft_X.Json.JsonIgnore]
        public Quaternion normalized => Normalize(this);

        public static Quaternion identity => identityQuaternion;
        public static Quaternion Identity => identityQuaternion;
        #endregion

        #region 实例方法
        public Quaternion(TFloat x, TFloat y, TFloat z, TFloat w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public Quaternion(TFloat angle, Vector3 rkAxis)
        {
            TFloat num1 = angle * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            x = rkAxis.x * num2;
            y = rkAxis.y * num2;
            z = rkAxis.z * num2;
            w = num3;
        }

        public Quaternion(Vector3 xaxis, Vector3 yaxis, Vector3 zaxis)
        {
            Matrix4x4 identityM = Matrix4x4.identity;
            identityM[0, 0] = xaxis.x;
            identityM[1, 0] = xaxis.y;
            identityM[2, 0] = xaxis.z;
            identityM[0, 1] = yaxis.x;
            identityM[1, 1] = yaxis.y;
            identityM[2, 1] = yaxis.z;
            identityM[0, 2] = zaxis.x;
            identityM[1, 2] = zaxis.y;
            identityM[2, 2] = zaxis.z;
            CreateFromRotationMatrix(ref identityM, out this);
        }

        public Quaternion(TFloat yaw, TFloat pitch, TFloat roll)
        {
            TFloat num1 = roll * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            TFloat num4 = pitch * 0.5f;
            TFloat num5 = Mathf.Sin(num4);
            TFloat num6 = Mathf.Cos(num4);
            TFloat num7 = yaw * 0.5f;
            TFloat num8 = Mathf.Sin(num7);
            TFloat num9 = Mathf.Cos(num7);
            x = (TFloat)(num9 * (TFloat2)num5 * num3 + num8 * (TFloat2)num6 * num2);
            y = (TFloat)(num8 * (TFloat2)num6 * num3 - num9 * (TFloat2)num5 * num2);
            z = (TFloat)(num9 * (TFloat2)num6 * num2 - num8 * (TFloat2)num5 * num3);
            w = (TFloat)(num9 * (TFloat2)num6 * num3 + num8 * (TFloat2)num5 * num2);
        }

        public void Set(TFloat newX, TFloat newY, TFloat newZ, TFloat newW)
        {
            x = newX;
            y = newY;
            z = newZ;
            w = newW;
        }

        public TFloat LengthSquared() => x * x + y * y + z * z + w * w;

        public TFloat Length() => Mathf.Sqrt(x * x + y * y + z * z + w * w);

        public void Normalize() => this = Normalize(this);

        public void Conjugate()
        {
            x = -x;
            y = -y;
            z = -z;
        }

        public bool Equals(Quaternion other) => x.Equals(other.x) && y.Equals(other.y) && z.Equals(other.z) && w.Equals(other.w);

        public string ToString(string format) => string.Format("({0}, {1}, {2}, {3})", x.ToString(format), y.ToString(format), z.ToString(format), w.ToString(format));

        private Vector3 MatrixToEuler(Matrix4x4 m)
        {
            Vector3 v = new Vector3();
            if (m[1, 2] < 1)
            {
                if (m[1, 2] > -1)
                {
                    v.x = Mathf.Asin(-m[1, 2]);
                    v.y = Mathf.Atan2(m[0, 2], m[2, 2]);
                    v.z = Mathf.Atan2(m[1, 0], m[1, 1]);
                }
                else
                {
                    v.x = Mathf.PI * 0.5f;
                    v.y = Mathf.Atan2(m[0, 1], m[0, 0]);
                    v.z = 0;
                }
            }
            else
            {
                v.x = -Mathf.PI * 0.5f;
                v.y = Mathf.Atan2(-m[0, 1], m[0, 0]);
                v.z = 0;
            }

            for (int i = 0; i < 3; i++)
            {
                if (v[i] < 0) v[i] += 2 * Mathf.PI;
                else if (v[i] > 2 * Mathf.PI) v[i] -= 2 * Mathf.PI;
            }

            return v;
        }
        #endregion

        #region 静态方法
        private static bool IsEqualUsingDot(TFloat dot) => dot > 0.999999f;

        public static TFloat Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;

        public static TFloat Angle(Quaternion a, Quaternion b) => !IsEqualUsingDot(Dot(a, b))
            ? (Mathf.Acos(Mathf.Min(Mathf.Abs(Dot(a, b)), 1f)) * 2f * 57.29578f)
            : 0f;

        public static Quaternion Normalize(Quaternion q)
        {
            TFloat num = Mathf.Sqrt(Dot(q, q));
            return num < Mathf.Epsilon ? identity : new Quaternion(q.x / num, q.y / num, q.z / num, q.w / num);
        }

        public static Quaternion Inverse(Quaternion quaternion)
        {
            TFloat num = 1f / (TFloat)(quaternion.x * (TFloat2)quaternion.x + quaternion.y * (TFloat2)quaternion.y +
                quaternion.z * (TFloat2)quaternion.z + quaternion.w * (TFloat2)quaternion.w);
            return new Quaternion(-quaternion.x * num, -quaternion.y * num, -quaternion.z * num, quaternion.w * num);
        }

        public static Quaternion CreateFromAxisAngle(Vector3 axis, TFloat angle)
        {
            TFloat num1 = angle * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            return new Quaternion(axis.x * num2, axis.y * num2, axis.z * num2, num3);
        }

        public static Quaternion CreateFromYawPitchRoll(TFloat yaw, TFloat pitch, TFloat roll)
        {
            TFloat num1 = roll * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            TFloat num4 = pitch * 0.5f;
            TFloat num5 = Mathf.Sin(num4);
            TFloat num6 = Mathf.Cos(num4);
            TFloat num7 = yaw * 0.5f;
            TFloat num8 = Mathf.Sin(num7);
            TFloat num9 = Mathf.Cos(num7);
            return new Quaternion(
                (TFloat)(num9 * (TFloat2)num5 * num3 + num8 * (TFloat2)num6 * num2),
                (TFloat)(num8 * (TFloat2)num6 * num3 - num9 * (TFloat2)num5 * num2),
                (TFloat)(num9 * (TFloat2)num6 * num2 - num8 * (TFloat2)num5 * num3),
                (TFloat)(num9 * (TFloat2)num6 * num3 + num8 * (TFloat2)num5 * num2)
            );
        }

        public static Quaternion Euler(Vector3 eulerAngle)
        {
            eulerAngle = Mathf.Deg2Rad(eulerAngle);
            TFloat cX = Mathf.Cos(eulerAngle.x / 2.0f);
            TFloat sX = Mathf.Sin(eulerAngle.x / 2.0f);
            TFloat cY = Mathf.Cos(eulerAngle.y / 2.0f);
            TFloat sY = Mathf.Sin(eulerAngle.y / 2.0f);
            TFloat cZ = Mathf.Cos(eulerAngle.z / 2.0f);
            TFloat sZ = Mathf.Sin(eulerAngle.z / 2.0f);
            var qX = new Quaternion(sX, 0, 0, cX);
            var qY = new Quaternion(0, sY, 0, cY);
            var qZ = new Quaternion(0, 0, sZ, cZ);
            return qY * qX * qZ;
        }

        public static Quaternion Euler(TFloat x, TFloat y, TFloat z) => Euler(new Vector3(x, y, z));

        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            Vector3 start = a.normalized;
            Vector3 dest = b.normalized;
            TFloat cosTheta = Vector3.Dot(start, dest);
            Vector3 rotationAxis;
            Quaternion quaternion;

            if (cosTheta < -1 + 0.001f)
            {
                rotationAxis = Vector3.Cross(new Vector3(0.0f, 0.0f, 1.0f), start);
                if (rotationAxis.sqrMagnitude < 0.01f)
                    rotationAxis = Vector3.Cross(new Vector3(1.0f, 0.0f, 0.0f), start);

                rotationAxis.Normalize();
                quaternion = new Quaternion(Mathf.PI, rotationAxis);
                quaternion.Normalize();
                return quaternion;
            }

            rotationAxis = Vector3.Cross(start, dest);
            TFloat s = Mathf.Sqrt((1 + cosTheta) * 2);
            TFloat invs = 1 / s;
            quaternion = new Quaternion(rotationAxis.x * invs, rotationAxis.y * invs, rotationAxis.z * invs, s * 0.5f);
            quaternion.Normalize();
            return quaternion;
        }

        public static Quaternion LookRotation(Vector3 cameraPosition, Vector3 cameraTarget, Vector3 cameraUpVector)
        {
            var matrix = Matrix4x4.CreateLookAt(cameraPosition, cameraTarget, cameraUpVector);
            return matrix.GetRotation();
        }

        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards)
        {
            forward = Vector3.Normalize(forward);
            var right = Vector3.Normalize(Vector3.Cross(upwards, forward));
            upwards = Vector3.Cross(forward, right);

            var m00 = right.x;
            var m01 = upwards.x;
            var m02 = forward.x;
            var m10 = right.y;
            var m11 = upwards.y;
            var m12 = forward.y;
            var m20 = right.z;
            var m21 = upwards.z;
            var m22 = forward.z;

            var trace = m00 + m11 + m22;
            var q = new Quaternion();

            if (trace > 0f)
            {
                var num = Mathf.Sqrt(1f + trace);
                q.w = num * 0.5f;
                num = 0.5f / num;
                q.x = (m21 - m12) * num;
                q.y = (m02 - m20) * num;
                q.z = (m10 - m01) * num;
                return q;
            }

            if (m00 >= m11 && m00 >= m22)
            {
                TFloat num = Mathf.Sqrt(1f + m00 - m11 - m22);
                TFloat num4 = 0.5f / num;
                q.x = 0.5f * num;
                q.y = (m01 + m10) * num4;
                q.z = (m02 + m20) * num4;
                q.w = (m12 - m21) * num4;
                return q;
            }

            if (m11 > m22)
            {
                TFloat num6 = Mathf.Sqrt(1f + m11 - m00 - m22);
                TFloat num3 = 0.5f / num6;
                q.x = (m10 + m01) * num3;
                q.y = 0.5f * num6;
                q.z = (m21 + m12) * num3;
                q.w = (m02 - m20) * num3;
                return q;
            }

            var num5 = Mathf.Sqrt(1f + m22 - m00 - m11);
            var num2 = 0.5f / num5;
            q.x = (m20 + m02) * num2;
            q.y = (m21 + m12) * num2;
            q.z = 0.5f * num5;
            q.w = (m01 - m10) * num2;
            return q;
        }

        public static Quaternion CreateFromRotationMatrix(Matrix4x4 matrix)
        {
            TFloat num1 = matrix.m00 + matrix.m11 + matrix.m22;
            Quaternion quaternion = new Quaternion();

            if (num1 > 0.0)
            {
                TFloat num2 = Mathf.Sqrt(num1 + 1.0f);
                quaternion.w = num2 * 0.5f;
                TFloat num3 = 0.5f / num2;
                quaternion.x = (matrix.m21 - matrix.m12) * num3;
                quaternion.y = (matrix.m02 - matrix.m20) * num3;
                quaternion.z = (matrix.m10 - matrix.m01) * num3;
                return quaternion;
            }

            if (matrix.m00 >= (TFloat2)matrix.m11 && matrix.m00 >= (TFloat2)matrix.m22)
            {
                TFloat num2 = Mathf.Sqrt(1.0f + matrix.m00 - matrix.m11 - matrix.m22);
                TFloat num3 = 0.5f / num2;
                quaternion.x = 0.5f * num2;
                quaternion.y = (matrix.m10 + matrix.m01) * num3;
                quaternion.z = (matrix.m20 + matrix.m02) * num3;
                quaternion.w = (matrix.m21 - matrix.m12) * num3;
                return quaternion;
            }

            if (matrix.m11 > (TFloat2)matrix.m22)
            {
                TFloat num2 = Mathf.Sqrt(1.0f + matrix.m11 - matrix.m00 - matrix.m22);
                TFloat num3 = 0.5f / num2;
                quaternion.x = (matrix.m01 + matrix.m10) * num3;
                quaternion.y = 0.5f * num2;
                quaternion.z = (matrix.m12 + matrix.m21) * num3;
                quaternion.w = (matrix.m02 - matrix.m20) * num3;
                return quaternion;
            }

            TFloat num4 = Mathf.Sqrt(1.0f + matrix.m22 - matrix.m00 - matrix.m11);
            TFloat num5 = 0.5f / num4;
            quaternion.x = (matrix.m02 + matrix.m20) * num5;
            quaternion.y = (matrix.m12 + matrix.m21) * num5;
            quaternion.z = 0.5f * num4;
            quaternion.w = (matrix.m10 - matrix.m01) * num5;
            return quaternion;
        }

        public static Quaternion Slerp(Quaternion q1, Quaternion q2, TFloat t)
        {
            TFloat cosTheta = (TFloat)(q1.x * (TFloat2)q2.x + q1.y * (TFloat2)q2.y + q1.z * (TFloat2)q2.z + q1.w * (TFloat2)q2.w);
            bool invertCoefficient = false;

            if (cosTheta < 0.0f)
            {
                invertCoefficient = true;
                cosTheta = -cosTheta;
            }

            TFloat coefficient1, coefficient2;
            TFloat epsilon = 0.999999f;

            if (cosTheta > epsilon)
            {
                coefficient1 = 1.0f - t;
                coefficient2 = invertCoefficient ? -t : t;
            }
            else
            {
                TFloat theta = Mathf.Acos(cosTheta);
                TFloat oneOverSinTheta = 1.0f / Mathf.Sin(theta);
                coefficient1 = Mathf.Sin((1.0f - t) * theta) * oneOverSinTheta;
                coefficient2 = invertCoefficient
                    ? -Mathf.Sin(t * theta) * oneOverSinTheta
                    : Mathf.Sin(t * theta) * oneOverSinTheta;
            }

            return new Quaternion(
                (TFloat)(coefficient1 * (TFloat2)q1.x + coefficient2 * (TFloat2)q2.x),
                (TFloat)(coefficient1 * (TFloat2)q1.y + coefficient2 * (TFloat2)q2.y),
                (TFloat)(coefficient1 * (TFloat2)q1.z + coefficient2 * (TFloat2)q2.z),
                (TFloat)(coefficient1 * (TFloat2)q1.w + coefficient2 * (TFloat2)q2.w)
            );
        }

        public static Quaternion Lerp(Quaternion quaternion1, Quaternion quaternion2, TFloat amount)
        {
            TFloat num1 = amount;
            TFloat num2 = 1f - num1;
            Quaternion quaternion = new Quaternion();

            if (quaternion1.x * (TFloat2)quaternion2.x + quaternion1.y * (TFloat2)quaternion2.y +
                quaternion1.z * (TFloat2)quaternion2.z + quaternion1.w * (TFloat2)quaternion2.w >= 0.0)
            {
                quaternion.x = (TFloat)(num2 * (TFloat2)quaternion1.x + num1 * (TFloat2)quaternion2.x);
                quaternion.y = (TFloat)(num2 * (TFloat2)quaternion1.y + num1 * (TFloat2)quaternion2.y);
                quaternion.z = (TFloat)(num2 * (TFloat2)quaternion1.z + num1 * (TFloat2)quaternion2.z);
                quaternion.w = (TFloat)(num2 * (TFloat2)quaternion1.w + num1 * (TFloat2)quaternion2.w);
            }
            else
            {
                quaternion.x = (TFloat)(num2 * (TFloat2)quaternion1.x - num1 * (TFloat2)quaternion2.x);
                quaternion.y = (TFloat)(num2 * (TFloat2)quaternion1.y - num1 * (TFloat2)quaternion2.y);
                quaternion.z = (TFloat)(num2 * (TFloat2)quaternion1.z - num1 * (TFloat2)quaternion2.z);
                quaternion.w = (TFloat)(num2 * (TFloat2)quaternion1.w - num1 * (TFloat2)quaternion2.w);
            }

            TFloat num3 = 1f / (TFloat)Mathf.Sqrt(quaternion.x * (TFloat2)quaternion.x + quaternion.y * (TFloat2)quaternion.y +
                                                 quaternion.z * (TFloat2)quaternion.z + quaternion.w * (TFloat2)quaternion.w);
            quaternion.x *= num3;
            quaternion.y *= num3;
            quaternion.z *= num3;
            quaternion.w *= num3;

            return TFloat.IsNaN(quaternion.x) || TFloat.IsNaN(quaternion.y) || TFloat.IsNaN(quaternion.z) || TFloat.IsNaN(quaternion.w)
                ? new Quaternion() : quaternion;
        }

        public static Quaternion Conjugate(Quaternion value) => new Quaternion(-value.x, -value.y, -value.z, value.w);

        public static Quaternion Negate(Quaternion quaternion) => new Quaternion(-quaternion.x, -quaternion.y, -quaternion.z, -quaternion.w);

        public static Quaternion Sub(Quaternion quaternion1, Quaternion quaternion2) =>
            new Quaternion(quaternion1.x - quaternion2.x, quaternion1.y - quaternion2.y, quaternion1.z - quaternion2.z, quaternion1.w - quaternion2.w);

        public static Quaternion Multiply(Quaternion quaternion1, Quaternion quaternion2)
        {
            TFloat x1 = quaternion1.x, y1 = quaternion1.y, z1 = quaternion1.z, w1 = quaternion1.w;
            TFloat x2 = quaternion2.x, y2 = quaternion2.y, z2 = quaternion2.z, w2 = quaternion2.w;

            TFloat num1 = (TFloat)(y1 * (TFloat2)z2 - z1 * (TFloat2)y2);
            TFloat num2 = (TFloat)(z1 * (TFloat2)x2 - x1 * (TFloat2)z2);
            TFloat num3 = (TFloat)(x1 * (TFloat2)y2 - y1 * (TFloat2)x2);
            TFloat num4 = (TFloat)(x1 * (TFloat2)x2 + y1 * (TFloat2)y2 + z1 * (TFloat2)z2);

            return new Quaternion(
                (TFloat)(x1 * (TFloat2)w2 + x2 * (TFloat2)w1) + num1,
                (TFloat)(y1 * (TFloat2)w2 + y2 * (TFloat2)w1) + num2,
                (TFloat)(z1 * (TFloat2)w2 + z2 * (TFloat2)w1) + num3,
                (TFloat)(w1 * (TFloat2)w2 - num4)
            );
        }

        public static Vector3 Rotate(Quaternion rotation, Vector3 vector3)
        {
            TFloat num1 = rotation.x * 2f;
            TFloat num2 = rotation.y * 2f;
            TFloat num3 = rotation.z * 2f;
            TFloat num4 = rotation.x * num1;
            TFloat num5 = rotation.y * num2;
            TFloat num6 = rotation.z * num3;
            TFloat num7 = rotation.x * num2;
            TFloat num8 = rotation.x * num3;
            TFloat num9 = rotation.y * num3;
            TFloat num10 = rotation.w * num1;
            TFloat num11 = rotation.w * num2;
            TFloat num12 = rotation.w * num3;

            return new Vector3(
                (TFloat)((1.0 - (num5 + (TFloat2)num6)) * vector3.x + (num7 - (TFloat2)num12) * vector3.y + (num8 + (TFloat2)num11) * vector3.z),
                (TFloat)((num7 + (TFloat2)num12) * vector3.x + (1.0 - (num4 + (TFloat2)num6)) * vector3.y + (num9 - (TFloat2)num10) * vector3.z),
                (TFloat)((num8 - (TFloat2)num11) * vector3.x + (num9 + (TFloat2)num10) * vector3.y + (1.0 - (num4 + (TFloat2)num5)) * vector3.z)
            );
        }

        public static void Normalize(ref Quaternion quaternion, out Quaternion result)
        {
            TFloat num = 1f / (TFloat)Mathf.Sqrt(quaternion.x * (TFloat2)quaternion.x + quaternion.y * (TFloat2)quaternion.y +
                                                quaternion.z * (TFloat2)quaternion.z + quaternion.w * (TFloat2)quaternion.w);
            result.x = quaternion.x * num;
            result.y = quaternion.y * num;
            result.z = quaternion.z * num;
            result.w = quaternion.w * num;
        }

        public static void Inverse(ref Quaternion quaternion, out Quaternion result)
        {
            TFloat num = 1f / (TFloat)(quaternion.x * (TFloat2)quaternion.x + quaternion.y * (TFloat2)quaternion.y +
                quaternion.z * (TFloat2)quaternion.z + quaternion.w * (TFloat2)quaternion.w);
            result.x = -quaternion.x * num;
            result.y = -quaternion.y * num;
            result.z = -quaternion.z * num;
            result.w = quaternion.w * num;
        }

        public static void CreateFromAxisAngle(ref Vector3 axis, TFloat angle, out Quaternion result)
        {
            TFloat num1 = angle * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            result.x = axis.x * num2;
            result.y = axis.y * num2;
            result.z = axis.z * num2;
            result.w = num3;
        }

        public static void CreateFromYawPitchRoll(TFloat yaw, TFloat pitch, TFloat roll, out Quaternion result)
        {
            TFloat num1 = roll * 0.5f;
            TFloat num2 = Mathf.Sin(num1);
            TFloat num3 = Mathf.Cos(num1);
            TFloat num4 = pitch * 0.5f;
            TFloat num5 = Mathf.Sin(num4);
            TFloat num6 = Mathf.Cos(num4);
            TFloat num7 = yaw * 0.5f;
            TFloat num8 = Mathf.Sin(num7);
            TFloat num9 = Mathf.Cos(num7);
            result.x = (TFloat)(num9 * (TFloat2)num5 * num3 + num8 * (TFloat2)num6 * num2);
            result.y = (TFloat)(num8 * (TFloat2)num6 * num3 - num9 * (TFloat2)num5 * num2);
            result.z = (TFloat)(num9 * (TFloat2)num6 * num2 - num8 * (TFloat2)num5 * num3);
            result.w = (TFloat)(num9 * (TFloat2)num6 * num3 + num8 * (TFloat2)num5 * num2);
        }

        public static void CreateFromRotationMatrix(ref Matrix4x4 matrix, out Quaternion result)
        {
            TFloat num1 = matrix.m00 + matrix.m11 + matrix.m22;
            if (num1 > 0.0)
            {
                TFloat num2 = Mathf.Sqrt(num1 + 1.0f);
                result.w = num2 * 0.5f;
                TFloat num3 = 0.5f / num2;
                result.x = (matrix.m21 - matrix.m12) * num3;
                result.y = (matrix.m02 - matrix.m20) * num3;
                result.z = (matrix.m10 - matrix.m01) * num3;
            }
            else if (matrix.m00 >= (TFloat2)matrix.m11 && matrix.m00 >= (TFloat2)matrix.m22)
            {
                TFloat num2 = Mathf.Sqrt(1.0f + matrix.m00 - matrix.m11 - matrix.m22);
                TFloat num3 = 0.5f / num2;
                result.x = 0.5f * num2;
                result.y = (matrix.m10 + matrix.m01) * num3;
                result.z = (matrix.m20 + matrix.m02) * num3;
                result.w = (matrix.m21 - matrix.m12) * num3;
            }
            else if (matrix.m11 > (TFloat2)matrix.m22)
            {
                TFloat num2 = Mathf.Sqrt(1.0f + matrix.m11 - matrix.m00 - matrix.m22);
                TFloat num3 = 0.5f / num2;
                result.x = (matrix.m01 + matrix.m10) * num3;
                result.y = 0.5f * num2;
                result.z = (matrix.m12 + matrix.m21) * num3;
                result.w = (matrix.m02 - matrix.m20) * num3;
            }
            else
            {
                TFloat num2 = Mathf.Sqrt(1.0f + matrix.m22 - matrix.m00 - matrix.m11);
                TFloat num3 = 0.5f / num2;
                result.x = (matrix.m02 + matrix.m20) * num3;
                result.y = (matrix.m12 + matrix.m21) * num3;
                result.z = 0.5f * num2;
                result.w = (matrix.m10 - matrix.m01) * num3;
            }
        }

        public static void Slerp(ref Quaternion quaternion1, ref Quaternion quaternion2, TFloat amount, out Quaternion result)
        {
            TFloat num1 = amount;
            TFloat num2 = (TFloat)(quaternion1.x * (TFloat2)quaternion2.x + quaternion1.y * (TFloat2)quaternion2.y +
                quaternion1.z * (TFloat2)quaternion2.z + quaternion1.w * (TFloat2)quaternion2.w);
            bool flag = false;
            if (num2 < 0.0)
            {
                flag = true;
                num2 = -num2;
            }

            TFloat num3, num4;
            if (num2 > 0.999998986721039)
            {
                num3 = 1f - num1;
                num4 = flag ? -num1 : num1;
            }
            else
            {
                TFloat num5 = Mathf.Acos(num2);
                TFloat num6 = 1.0f / Mathf.Sin(num5);
                num3 = Mathf.Sin((1.0f - num1) * num5) * num6;
                num4 = flag
                    ? -Mathf.Sin(num1 * num5) * num6
                    : Mathf.Sin(num1 * num5) * num6;
            }

            result.x = (TFloat)(num3 * (TFloat2)quaternion1.x + num4 * (TFloat2)quaternion2.x);
            result.y = (TFloat)(num3 * (TFloat2)quaternion1.y + num4 * (TFloat2)quaternion2.y);
            result.z = (TFloat)(num3 * (TFloat2)quaternion1.z + num4 * (TFloat2)quaternion2.z);
            result.w = (TFloat)(num3 * (TFloat2)quaternion1.w + num4 * (TFloat2)quaternion2.w);
        }

        public static void Lerp(ref Quaternion quaternion1, ref Quaternion quaternion2, TFloat amount, out Quaternion result)
        {
            TFloat num1 = amount;
            TFloat num2 = 1f - num1;
            if (quaternion1.x * (TFloat2)quaternion2.x + quaternion1.y * (TFloat2)quaternion2.y +
                quaternion1.z * (TFloat2)quaternion2.z + quaternion1.w * (TFloat2)quaternion2.w >= 0.0)
            {
                result.x = (TFloat)(num2 * (TFloat2)quaternion1.x + num1 * (TFloat2)quaternion2.x);
                result.y = (TFloat)(num2 * (TFloat2)quaternion1.y + num1 * (TFloat2)quaternion2.y);
                result.z = (TFloat)(num2 * (TFloat2)quaternion1.z + num1 * (TFloat2)quaternion2.z);
                result.w = (TFloat)(num2 * (TFloat2)quaternion1.w + num1 * (TFloat2)quaternion2.w);
            }
            else
            {
                result.x = (TFloat)(num2 * (TFloat2)quaternion1.x - num1 * (TFloat2)quaternion2.x);
                result.y = (TFloat)(num2 * (TFloat2)quaternion1.y - num1 * (TFloat2)quaternion2.y);
                result.z = (TFloat)(num2 * (TFloat2)quaternion1.z - num1 * (TFloat2)quaternion2.z);
                result.w = (TFloat)(num2 * (TFloat2)quaternion1.w - num1 * (TFloat2)quaternion2.w);
            }

            TFloat num3 = 1f / (TFloat)Mathf.Sqrt(result.x * (TFloat2)result.x + result.y * (TFloat2)result.y +
                                                 result.z * (TFloat2)result.z + result.w * (TFloat2)result.w);
            if (TFloat.IsNaN(num3) || TFloat.IsInfinity(num3))
                num3 = 0;
            result.x *= num3;
            result.y *= num3;
            result.z *= num3;
            result.w *= num3;
        }

        public static void Conjugate(ref Quaternion value, out Quaternion result)
        {
            result.x = -value.x;
            result.y = -value.y;
            result.z = -value.z;
            result.w = value.w;
        }

        public static void Negate(ref Quaternion quaternion, out Quaternion result)
        {
            result.x = -quaternion.x;
            result.y = -quaternion.y;
            result.z = -quaternion.z;
            result.w = -quaternion.w;
        }

        public static void Sub(ref Quaternion quaternion1, ref Quaternion quaternion2, out Quaternion result)
        {
            result.x = quaternion1.x - quaternion2.x;
            result.y = quaternion1.y - quaternion2.y;
            result.z = quaternion1.z - quaternion2.z;
            result.w = quaternion1.w - quaternion2.w;
        }
        public static void Subtract(ref Quaternion quaternion1, ref Quaternion quaternion2, out Quaternion result)
        {
            result.x = quaternion1.x - quaternion2.x;
            result.y = quaternion1.y - quaternion2.y;
            result.z = quaternion1.z - quaternion2.z;
            result.w = quaternion1.w - quaternion2.w;
        }

        public static void Rotate(ref Quaternion rotation, ref Vector3 vector3, out Vector3 result)
        {
            TFloat num1 = rotation.x * 2f;
            TFloat num2 = rotation.y * 2f;
            TFloat num3 = rotation.z * 2f;
            TFloat num4 = rotation.x * num1;
            TFloat num5 = rotation.y * num2;
            TFloat num6 = rotation.z * num3;
            TFloat num7 = rotation.x * num2;
            TFloat num8 = rotation.x * num3;
            TFloat num9 = rotation.y * num3;
            TFloat num10 = rotation.w * num1;
            TFloat num11 = rotation.w * num2;
            TFloat num12 = rotation.w * num3;
            result.x = (TFloat)((1.0 - (num5 + (TFloat2)num6)) * vector3.x + (num7 - (TFloat2)num12) * vector3.y +
                (num8 + (TFloat2)num11) * vector3.z);
            result.y = (TFloat)((num7 + (TFloat2)num12) * vector3.x + (1.0 - (num4 + (TFloat2)num6)) * vector3.y +
                (num9 - (TFloat2)num10) * vector3.z);
            result.z = (TFloat)((num8 - (TFloat2)num11) * vector3.x + (num9 + (TFloat2)num10) * vector3.y +
                (1.0 - (num4 + (TFloat2)num5)) * vector3.z);
        }

        public static void Multiply(ref Quaternion quaternion1, ref Quaternion quaternion2, out Quaternion result)
        {
            TFloat x1 = quaternion1.x, y1 = quaternion1.y, z1 = quaternion1.z, w1 = quaternion1.w;
            TFloat x2 = quaternion2.x, y2 = quaternion2.y, z2 = quaternion2.z, w2 = quaternion2.w;
            TFloat num1 = (TFloat)(y1 * (TFloat2)z2 - z1 * (TFloat2)y2);
            TFloat num2 = (TFloat)(z1 * (TFloat2)x2 - x1 * (TFloat2)z2);
            TFloat num3 = (TFloat)(x1 * (TFloat2)y2 - y1 * (TFloat2)x2);
            TFloat num4 = (TFloat)(x1 * (TFloat2)x2 + y1 * (TFloat2)y2 + z1 * (TFloat2)z2);
            result.x = (TFloat)(x1 * (TFloat2)w2 + x2 * (TFloat2)w1) + num1;
            result.y = (TFloat)(y1 * (TFloat2)w2 + y2 * (TFloat2)w1) + num2;
            result.z = (TFloat)(z1 * (TFloat2)w2 + z2 * (TFloat2)w1) + num3;
            result.w = w1 * w2 - num4;
        }

        public static void Dot(ref Quaternion q1, ref Quaternion q2, out TFloat result) =>
            result = (TFloat)(q1.x * (TFloat2)q2.x + q1.y * (TFloat2)q2.y + q1.z * (TFloat2)q2.z + q1.w * (TFloat2)q2.w);

        private static void Angle(ref Quaternion a, ref Quaternion b, out TFloat result) =>
            result = Mathf.Acos(Mathf.Min(Mathf.Abs(Dot(a, b)), 1f)) * 2.0f * 57.2957801818848f;

        private static Vector3 Internal_MakePositive(Vector3 euler)
        {
            TFloat num = -0.005729578f;
            TFloat num2 = 360f + num;
            if (euler.x < num) euler.x += 360f;
            else if (euler.x > num2) euler.x -= 360f;
            if (euler.y < num) euler.y += 360f;
            else if (euler.y > num2) euler.y -= 360f;
            if (euler.z < num) euler.z += 360f;
            else if (euler.z > num2) euler.z -= 360f;
            return euler;
        }

        public static Matrix4x4 QuaternionToMatrix(Quaternion quat)
        {
            Matrix4x4 m = new Matrix4x4();
            TFloat x = quat.x * 2, y = quat.y * 2, z = quat.z * 2;
            TFloat xx = quat.x * x, yy = quat.y * y, zz = quat.z * z;
            TFloat xy = quat.x * y, xz = quat.x * z, yz = quat.y * z;
            TFloat wx = quat.w * x, wy = quat.w * y, wz = quat.w * z;

            m[0] = 1.0f - (yy + zz);
            m[1] = xy + wz;
            m[2] = xz - wy;
            m[3] = 0.0F;
            m[4] = xy - wz;
            m[5] = 1.0f - (xx + zz);
            m[6] = yz + wx;
            m[7] = 0.0F;
            m[8] = xz + wy;
            m[9] = yz - wx;
            m[10] = 1.0f - (xx + yy);
            m[11] = 0.0F;
            m[12] = 0.0F;
            m[13] = 0.0F;
            m[14] = 0.0F;
            m[15] = 1.0F;

            return m;
        }
        #endregion

        #region Override方法
        public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() << 2 ^ z.GetHashCode() >> 2 ^ w.GetHashCode() >> 1;

        public override bool Equals(object other) => other is Quaternion quaternion && Equals(quaternion);

        public override string ToString() => string.Format("({0:F1}, {1:F1}, {2:F1}, {3:F1})", x, y, z, w);
        #endregion

        #region 操作符
        public static Quaternion operator *(Quaternion lhs, Quaternion rhs)
        {
            TFloat x1 = lhs.x, y1 = lhs.y, z1 = lhs.z, w1 = lhs.w;
            TFloat x2 = rhs.x, y2 = rhs.y, z2 = rhs.z, w2 = rhs.w;
            return new Quaternion(
                (TFloat)(w1 * (TFloat2)x2 + x1 * (TFloat2)w2 + y1 * (TFloat2)z2 - z1 * (TFloat2)y2),
                (TFloat)(w1 * (TFloat2)y2 + y1 * (TFloat2)w2 + z1 * (TFloat2)x2 - x1 * (TFloat2)z2),
                (TFloat)(w1 * (TFloat2)z2 + z1 * (TFloat2)w2 + x1 * (TFloat2)y2 - y1 * (TFloat2)x2),
                (TFloat)(w1 * (TFloat2)w2 - x1 * (TFloat2)x2 - y1 * (TFloat2)y2 - z1 * (TFloat2)z2)
            );
        }

        public static Vector3 operator *(Quaternion rotation, Vector3 point)
        {
            Transform(ref point, ref rotation, out Vector3 result);
            return result;
        }

        public static bool operator ==(Quaternion lhs, Quaternion rhs) =>
            lhs.x == rhs.x && lhs.y == rhs.y && lhs.z == rhs.z && lhs.w == rhs.w;

        public static bool operator !=(Quaternion lhs, Quaternion rhs) => !(lhs == rhs);

        public static Quaternion operator -(Quaternion quaternion) =>
            new Quaternion(-quaternion.x, -quaternion.y, -quaternion.z, -quaternion.w);

        public static Quaternion operator -(Quaternion quaternion1, Quaternion quaternion2) =>
            new Quaternion(quaternion1.x - quaternion2.x, quaternion1.y - quaternion2.y, quaternion1.z - quaternion2.z, quaternion1.w - quaternion2.w);

#if UNITY_5_3_OR_NEWER // Unity 侧互操作，服务端不编译
        public static bool operator ==(Quaternion lhs, UnityEngine.Quaternion rhs) => IsEqualUsingDot(Dot(lhs, rhs));
        public static bool operator !=(Quaternion lhs, UnityEngine.Quaternion rhs) => !(lhs == rhs);
        public static bool operator ==(UnityEngine.Quaternion lhs, Quaternion rhs) => IsEqualUsingDot(Dot(lhs, rhs));
        public static bool operator !=(UnityEngine.Quaternion lhs, Quaternion rhs) => !(lhs == rhs);

        public static implicit operator UnityEngine.Quaternion(Quaternion q) => new UnityEngine.Quaternion(q.x, q.y, q.z, q.w);
        public static implicit operator Quaternion(UnityEngine.Quaternion q) => new Quaternion(q.x, q.y, q.z, q.w);
        public static implicit operator UnityEngine.Vector4(Quaternion q) => new UnityEngine.Vector4(q.x, q.y, q.z, q.w);
        public static implicit operator Quaternion(UnityEngine.Vector4 q) => new Quaternion(q.x, q.y, q.z, q.w);
#endif
        #endregion
    }
}
