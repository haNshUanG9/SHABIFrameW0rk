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
    public partial struct Quaternion : IEquatable<Quaternion>
    {
        public static void Add(ref Quaternion a, ref Quaternion b, out Quaternion result)
        {
            result.x = a.x + b.x;
            result.y = a.y + b.y;
            result.z = a.z + b.z;
            result.w = a.w + b.w;
        }

        public static void Multiply(ref Quaternion q, TFloat scale, out Quaternion result)
        {
            result.x = q.x * scale;
            result.y = q.y * scale;
            result.z = q.z * scale;
            result.w = q.w * scale;
        }

        public static void Concatenate(ref Quaternion a, ref Quaternion b, out Quaternion result)
        {
            TFloat aX = a.x;
            TFloat aY = a.y;
            TFloat aZ = a.z;
            TFloat aW = a.w;
            TFloat bX = b.x;
            TFloat bY = b.y;
            TFloat bZ = b.z;
            TFloat bW = b.w;

            result.x = aW * bX + aX * bW + aZ * bY - aY * bZ;
            result.y = aW * bY + aY * bW + aX * bZ - aZ * bX;
            result.z = aW * bZ + aZ * bW + aY * bX - aX * bY;
            result.w = aW * bW - aX * bX - aY * bY - aZ * bZ;
        }

        public static Quaternion Concatenate(Quaternion a, Quaternion b)
        {
            Concatenate(ref a, ref b, out Quaternion result);
            return result;
        }

        public static void CreateFromRotationMatrix(ref Matrix3x3 r, out Quaternion q)
        {
            TFloat trace = r.M11 + r.M22 + r.M33;
            q = new Quaternion();
            if (trace >= 0)
            {
                var S = (TFloat)Mathf.Sqrt(trace + (TFloat)1) * 2;
                var inverseS = 1 / S;
                q.w = (TFloat)0.25f * S;
                q.x = (r.M23 - r.M32) * inverseS;
                q.y = (r.M31 - r.M13) * inverseS;
                q.z = (r.M12 - r.M21) * inverseS;
            }
            else if ((r.M11 > r.M22) & (r.M11 > r.M33))
            {
                var S = (TFloat)Mathf.Sqrt((TFloat)1 + r.M11 - r.M22 - r.M33) * 2;
                var inverseS = 1 / S;
                q.w = (r.M23 - r.M32) * inverseS;
                q.x = (TFloat)0.25f * S;
                q.y = (r.M21 + r.M12) * inverseS;
                q.z = (r.M31 + r.M13) * inverseS;
            }
            else if (r.M22 > r.M33)
            {
                var S = (TFloat)Mathf.Sqrt(1.0 + r.M22 - r.M11 - r.M33) * 2;
                var inverseS = 1 / S;
                q.w = (r.M31 - r.M13) * inverseS;
                q.x = (r.M21 + r.M12) * inverseS;
                q.y = (TFloat)0.25f * S;
                q.z = (r.M32 + r.M23) * inverseS;
            }
            else
            {
                var S = (TFloat)Mathf.Sqrt(1.0 + r.M33 - r.M11 - r.M22) * 2;
                var inverseS = 1 / S;
                q.w = (r.M12 - r.M21) * inverseS;
                q.x = (r.M31 + r.M13) * inverseS;
                q.y = (r.M32 + r.M23) * inverseS;
                q.z = (TFloat)0.25f * S;
            }
        }

        public static Quaternion CreateFromRotationMatrix(Matrix3x3 r)
        {
            CreateFromRotationMatrix(ref r, out Quaternion toReturn);
            return toReturn;
        }

        public static void CreateFromRotationMatrix(ref Matrix r, out Quaternion q)
        {
            Matrix3x3 downsizedMatrix;
            Matrix3x3.CreateFromMatrix(ref r, out downsizedMatrix);
            CreateFromRotationMatrix(ref downsizedMatrix, out q);
        }

        public static Quaternion CreateFromRotationMatrix(Matrix r)
        {
            CreateFromRotationMatrix(ref r, out Quaternion toReturn);
            return toReturn;
        }

        public static void Transform(ref Vector3 v, ref Quaternion rotation, out Vector3 result)
        {
            TFloat x2 = rotation.x + rotation.x;
            TFloat y2 = rotation.y + rotation.y;
            TFloat z2 = rotation.z + rotation.z;
            TFloat xx2 = rotation.x * x2;
            TFloat xy2 = rotation.x * y2;
            TFloat xz2 = rotation.x * z2;
            TFloat yy2 = rotation.y * y2;
            TFloat yz2 = rotation.y * z2;
            TFloat zz2 = rotation.z * z2;
            TFloat wx2 = rotation.w * x2;
            TFloat wy2 = rotation.w * y2;
            TFloat wz2 = rotation.w * z2;
            TFloat transformedX = v.x * (1f - yy2 - zz2) + v.y * (xy2 - wz2) + v.z * (xz2 + wy2);
            TFloat transformedY = v.x * (xy2 + wz2) + v.y * (1f - xx2 - zz2) + v.z * (yz2 - wx2);
            TFloat transformedZ = v.x * (xz2 - wy2) + v.y * (yz2 + wx2) + v.z * (1f - xx2 - yy2);
            result.x = transformedX;
            result.y = transformedY;
            result.z = transformedZ;
        }

        public static Vector3 Transform(Vector3 v, Quaternion rotation)
        {
            Transform(ref v, ref rotation, out Vector3 toReturn);
            return toReturn;
        }

        public static void TransformX(TFloat x, ref Quaternion rotation, out Vector3 result)
        {
            TFloat y2 = rotation.y + rotation.y;
            TFloat z2 = rotation.z + rotation.z;
            TFloat xy2 = rotation.x * y2;
            TFloat xz2 = rotation.x * z2;
            TFloat yy2 = rotation.y * y2;
            TFloat zz2 = rotation.z * z2;
            TFloat wy2 = rotation.w * y2;
            TFloat wz2 = rotation.w * z2;
            result.x = x * (1f - yy2 - zz2);
            result.y = x * (xy2 + wz2);
            result.z = x * (xz2 - wy2);
        }

        public static void TransformY(TFloat y, ref Quaternion rotation, out Vector3 result)
        {
            TFloat x2 = rotation.x + rotation.x;
            TFloat y2 = rotation.y + rotation.y;
            TFloat z2 = rotation.z + rotation.z;
            TFloat xx2 = rotation.x * x2;
            TFloat xy2 = rotation.x * y2;
            TFloat yz2 = rotation.y * z2;
            TFloat zz2 = rotation.z * z2;
            TFloat wx2 = rotation.w * x2;
            TFloat wz2 = rotation.w * z2;
            result.x = y * (xy2 - wz2);
            result.y = y * (1f - xx2 - zz2);
            result.z = y * (yz2 + wx2);
        }

        public static void TransformZ(TFloat z, ref Quaternion rotation, out Vector3 result)
        {
            TFloat x2 = rotation.x + rotation.x;
            TFloat y2 = rotation.y + rotation.y;
            TFloat z2 = rotation.z + rotation.z;
            TFloat xx2 = rotation.x * x2;
            TFloat xz2 = rotation.x * z2;
            TFloat yy2 = rotation.y * y2;
            TFloat yz2 = rotation.y * z2;
            TFloat wx2 = rotation.w * x2;
            TFloat wy2 = rotation.w * y2;
            result.x = z * (xz2 + wy2);
            result.y = z * (yz2 - wx2);
            result.z = z * (1f - xx2 - yy2);
        }

        public static TFloat GetAngleFromQuaternion(ref Quaternion q)
        {
            TFloat qw = Mathf.Abs(q.w);
            if (qw > 1)
                return 0;
            return 2 * Mathf.Acos(qw);
        }

        public static void GetAxisAngleFromQuaternion(ref Quaternion q, out Vector3 axis, out TFloat angle)
        {
            axis = new Vector3();
            TFloat qw = q.w;
            if (qw > 0)
            {
                axis.x = q.x;
                axis.y = q.y;
                axis.z = q.z;
            }
            else
            {
                axis.x = -q.x;
                axis.y = -q.y;
                axis.z = -q.z;
                qw = -qw;
            }

            TFloat lengthSquared = axis.LengthSquared();
            if (lengthSquared > 1e-14f)
            {
                Vector3.Divide(ref axis, Mathf.Sqrt(lengthSquared), out axis);
                angle = 2 * Mathf.Acos(Mathf.Clamp(qw, (TFloat)(-1), (TFloat)1));
            }
            else
            {
                axis = Vector3.up;
                angle = 0;
            }
        }

        public static void GetQuaternionBetweenNormalizedVectors(ref Vector3 v1, ref Vector3 v2, out Quaternion q)
        {
            TFloat dot;
            Vector3.Dot(ref v1, ref v2, out dot);
            if (dot < -(TFloat)0.9999f)
            {
                TFloat absX = Mathf.Abs(v1.x);
                TFloat absY = Mathf.Abs(v1.y);
                TFloat absZ = Mathf.Abs(v1.z);
                if (absX < absY && absX < absZ)
                    q = new Quaternion(0, -v1.z, v1.y, 0);
                else if (absY < absZ)
                    q = new Quaternion(-v1.z, 0, v1.x, 0);
                else
                    q = new Quaternion(-v1.y, v1.x, 0, 0);
            }
            else
            {
                Vector3 axis;
                Vector3.Cross(ref v1, ref v2, out axis);
                q = new Quaternion(axis.x, axis.y, axis.z, dot + 1);
            }
            q.Normalize();
        }

        public static void GetRelativeRotation(ref Quaternion start, ref Quaternion end, out Quaternion relative)
        {
            Conjugate(ref start, out Quaternion startInverse);
            Concatenate(ref startInverse, ref end, out relative);
        }

        public static void GetLocalRotation(ref Quaternion rotation, ref Quaternion targetBasis, out Quaternion localRotation)
        {
            Conjugate(ref targetBasis, out Quaternion basisInverse);
            Concatenate(ref rotation, ref basisInverse, out localRotation);
        }
    }
}