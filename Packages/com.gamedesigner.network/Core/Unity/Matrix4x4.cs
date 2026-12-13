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
    [Serializable]
    public struct Matrix4x4 : IEquatable<Matrix4x4>
    {
        // ===== 1. Instance Fields =====
        public TFloat m00;
        public TFloat m10;
        public TFloat m20;
        public TFloat m30;
        public TFloat m01;
        public TFloat m11;
        public TFloat m21;
        public TFloat m31;
        public TFloat m02;
        public TFloat m12;
        public TFloat m22;
        public TFloat m32;
        public TFloat m03;
        public TFloat m13;
        public TFloat m23;
        public TFloat m33;

        // ===== 2. Static Fields =====
        private static readonly Matrix4x4 zeroMatrix = new Matrix4x4(new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f));
        private static readonly Matrix4x4 identityMatrix = new Matrix4x4(new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, 0f, 0f, 1f));

        // ===== 3. Constants =====
        // (none)

        // ===== 4. Properties (instance first, then static) =====

        public bool isIdentity
        {
            get
            {
                return m00 == 1f && m11 == 1f && m22 == 1f && m33 == 1f && // Check diagonal element first for early out.
                m12 == 0.0f && m13 == 0.0f && m13 == 0.0f && m21 == 0.0f && m23 == 0.0f && m23 == 0.0f && m31 == 0.0f && m32 == 0.0f && m33 == 0.0f;
            }
        }

        public Vector3 up
        {
            get
            {
                Vector3 vector3;
                vector3.x = m01;
                vector3.y = m11;
                vector3.z = m21;
                return vector3;
            }
            set
            {
                m01 = value.x;
                m11 = value.y;
                m21 = value.z;
            }
        }

        public Vector3 down
        {
            get
            {
                Vector3 vector3;
                vector3.x = -m01;
                vector3.y = -m11;
                vector3.z = -m21;
                return vector3;
            }
            set
            {
                m01 = -value.x;
                m11 = -value.y;
                m21 = -value.z;
            }
        }

        public Vector3 right
        {
            get
            {
                Vector3 vector3;
                vector3.x = m00;
                vector3.y = m10;
                vector3.z = m20;
                return vector3;
            }
            set
            {
                m00 = value.x;
                m10 = value.y;
                m20 = value.z;
            }
        }

        public Vector3 left
        {
            get
            {
                Vector3 vector3;
                vector3.x = -m00;
                vector3.y = -m10;
                vector3.z = -m20;
                return vector3;
            }
            set
            {
                m00 = -value.x;
                m10 = -value.y;
                m20 = -value.z;
            }
        }

        public Vector3 forward
        {
            get
            {
                Vector3 vector3;
                vector3.x = m02;
                vector3.y = m12;
                vector3.z = m22;
                return vector3;
            }
            set
            {
                m02 = value.x;
                m12 = value.y;
                m22 = value.z;
            }
        }

        public Vector3 back
        {
            get
            {
                Vector3 vector3;
                vector3.x = -m02;
                vector3.y = -m12;
                vector3.z = -m22;
                return vector3;
            }
            set
            {
                m02 = -value.x;
                m12 = -value.y;
                m22 = -value.z;
            }
        }

        public Vector3 position
        {
            get
            {
                return new Vector3(m03, m13, m23);
            }
            set
            {
                m03 = value.x;
                m13 = value.y;
                m23 = value.z;
            }
        }

        public Quaternion rotation
        {
            get
            {
                return Quaternion.LookRotation(forward, up);
            }
            set
            {
                var result = Rotate(value);
                m00 = result.m00;
                m01 = result.m01;
                m02 = result.m02;
                m10 = result.m10;
                m11 = result.m11;
                m12 = result.m12;
                m20 = result.m20;
                m21 = result.m21;
                m22 = result.m22;
            }
        }

        public Matrix4x4 inverse
        {
            get
            {
                return Invert(this);
            }
        }

        public TFloat this[int row, int column]
        {
            get
            {
                return this[row + column * 4];
            }
            set
            {
                this[row + column * 4] = value;
            }
        }

        public TFloat this[int index]
        {
            get
            {
                TFloat result;
                switch (index)
                {
                    case 0:
                        result = m00;
                        break;
                    case 1:
                        result = m10;
                        break;
                    case 2:
                        result = m20;
                        break;
                    case 3:
                        result = m30;
                        break;
                    case 4:
                        result = m01;
                        break;
                    case 5:
                        result = m11;
                        break;
                    case 6:
                        result = m21;
                        break;
                    case 7:
                        result = m31;
                        break;
                    case 8:
                        result = m02;
                        break;
                    case 9:
                        result = m12;
                        break;
                    case 10:
                        result = m22;
                        break;
                    case 11:
                        result = m32;
                        break;
                    case 12:
                        result = m03;
                        break;
                    case 13:
                        result = m13;
                        break;
                    case 14:
                        result = m23;
                        break;
                    case 15:
                        result = m33;
                        break;
                    default:
                        throw new IndexOutOfRangeException("Invalid matrix index!");
                }
                return result;
            }
            set
            {
                switch (index)
                {
                    case 0:
                        m00 = value;
                        break;
                    case 1:
                        m10 = value;
                        break;
                    case 2:
                        m20 = value;
                        break;
                    case 3:
                        m30 = value;
                        break;
                    case 4:
                        m01 = value;
                        break;
                    case 5:
                        m11 = value;
                        break;
                    case 6:
                        m21 = value;
                        break;
                    case 7:
                        m31 = value;
                        break;
                    case 8:
                        m02 = value;
                        break;
                    case 9:
                        m12 = value;
                        break;
                    case 10:
                        m22 = value;
                        break;
                    case 11:
                        m32 = value;
                        break;
                    case 12:
                        m03 = value;
                        break;
                    case 13:
                        m13 = value;
                        break;
                    case 14:
                        m23 = value;
                        break;
                    case 15:
                        m33 = value;
                        break;
                    default:
                        throw new IndexOutOfRangeException("Invalid matrix index!");
                }
            }
        }

        public static Matrix4x4 zero => zeroMatrix;

        public static Matrix4x4 identity => identityMatrix;

        // ===== 5. Events =====
        // (none)

        // ===== 6. Methods (instance first, then static) =====

        public Vector3 GetPosition()
        {
            return new Vector3(m03, m13, m23);
        }

        public Matrix4x4(Vector4 column0, Vector4 column1, Vector4 column2, Vector4 column3)
        {
            m00 = column0.x;
            m01 = column1.x;
            m02 = column2.x;
            m03 = column3.x;
            m10 = column0.y;
            m11 = column1.y;
            m12 = column2.y;
            m13 = column3.y;
            m20 = column0.z;
            m21 = column1.z;
            m22 = column2.z;
            m23 = column3.z;
            m30 = column0.w;
            m31 = column1.w;
            m32 = column2.w;
            m33 = column3.w;
        }

        public Matrix4x4(
            TFloat m00, TFloat m01, TFloat m02, TFloat m03, TFloat m10, TFloat m11, TFloat m12, TFloat m13, TFloat m20, TFloat m21, TFloat m22, TFloat m23,
            TFloat m30, TFloat m31, TFloat m32, TFloat m33)
        {
            this.m00 = m00;
            this.m01 = m01;
            this.m02 = m02;
            this.m03 = m03;
            this.m10 = m10;
            this.m11 = m11;
            this.m12 = m12;
            this.m13 = m13;
            this.m20 = m20;
            this.m21 = m21;
            this.m22 = m22;
            this.m23 = m23;
            this.m30 = m30;
            this.m31 = m31;
            this.m32 = m32;
            this.m33 = m33;
        }

        public Vector4 GetColumn(int index)
        {
            Vector4 result;
            switch (index)
            {
                case 0:
                    result = new Vector4(m00, m10, m20, m30);
                    break;
                case 1:
                    result = new Vector4(m01, m11, m21, m31);
                    break;
                case 2:
                    result = new Vector4(m02, m12, m22, m32);
                    break;
                case 3:
                    result = new Vector4(m03, m13, m23, m33);
                    break;
                default:
                    throw new IndexOutOfRangeException("Invalid column index!");
            }
            return result;
        }

        public Vector4 GetRow(int index)
        {
            Vector4 result;
            switch (index)
            {
                case 0:
                    result = new Vector4(m00, m01, m02, m03);
                    break;
                case 1:
                    result = new Vector4(m10, m11, m12, m13);
                    break;
                case 2:
                    result = new Vector4(m20, m21, m22, m23);
                    break;
                case 3:
                    result = new Vector4(m30, m31, m32, m33);
                    break;
                default:
                    throw new IndexOutOfRangeException("Invalid row index!");
            }
            return result;
        }

        public void SetColumn(int index, Vector4 column)
        {
            this[0, index] = column.x;
            this[1, index] = column.y;
            this[2, index] = column.z;
            this[3, index] = column.w;
        }

        public void SetRow(int index, Vector4 row)
        {
            this[index, 0] = row.x;
            this[index, 1] = row.y;
            this[index, 2] = row.z;
            this[index, 3] = row.w;
        }

        public Vector3 MultiplyPoint(Vector3 point)
        {
            Vector3 result;
            result.x = m00 * point.x + m01 * point.y + m02 * point.z + m03;
            result.y = m10 * point.x + m11 * point.y + m12 * point.z + m13;
            result.z = m20 * point.x + m21 * point.y + m22 * point.z + m23;
            TFloat num = m30 * point.x + m31 * point.y + m32 * point.z + m33;
            num = 1f / num;
            result.x *= num;
            result.y *= num;
            result.z *= num;
            return result;
        }

        public Vector3 MultiplyPoint3x4(Vector3 point)
        {
            Vector3 result;
            result.x = m00 * point.x + m01 * point.y + m02 * point.z + m03;
            result.y = m10 * point.x + m11 * point.y + m12 * point.z + m13;
            result.z = m20 * point.x + m21 * point.y + m22 * point.z + m23;
            return result;
        }

        public Vector3 MultiplyVector(Vector3 vector)
        {
            Vector3 result;
            result.x = m00 * vector.x + m01 * vector.y + m02 * vector.z;
            result.y = m10 * vector.x + m11 * vector.y + m12 * vector.z;
            result.z = m20 * vector.x + m21 * vector.y + m22 * vector.z;
            return result;
        }

        public void Decompose(out Vector3 scale, out Quaternion rotation, out Vector3 translation)
        {
            Matrix4x4 identity = Matrix4x4.identity;
            TFloat num1 = 1f / (TFloat)Mathf.Sqrt(this[0, 0] * (TFloat2)this[0, 0] + this[1, 0] * (TFloat2)this[1, 0] +
                                                 this[2, 0] * (TFloat2)this[2, 0]);
            identity[0, 0] = this[0, 0] * num1;
            identity[1, 0] = this[1, 0] * num1;
            identity[2, 0] = this[2, 0] * num1;
            TFloat num2 = (TFloat)(identity[0, 0] * (TFloat2)this[0, 1] + identity[1, 0] * (TFloat2)this[1, 1] +
                identity[2, 0] * (TFloat2)this[2, 1]);
            identity[0, 1] = this[0, 1] - num2 * identity[0, 0];
            identity[1, 1] = this[1, 1] - num2 * identity[1, 0];
            identity[2, 1] = this[2, 1] - num2 * identity[2, 0];
            TFloat num3 = 1f / (TFloat)Mathf.Sqrt(identity[0, 1] * (TFloat2)identity[0, 1] +
                                                 identity[1, 1] * (TFloat2)identity[1, 1] +
                                                 identity[2, 1] * (TFloat2)identity[2, 1]);
            identity[0, 1] *= num3;
            identity[1, 1] *= num3;
            identity[2, 1] *= num3;
            TFloat num4 = (TFloat)(identity[0, 0] * (TFloat2)this[0, 2] + identity[1, 0] * (TFloat2)this[1, 2] +
                identity[2, 0] * (TFloat2)this[2, 2]);
            identity[0, 2] = this[0, 2] - num4 * identity[0, 0];
            identity[1, 2] = this[1, 2] - num4 * identity[1, 0];
            identity[2, 2] = this[2, 2] - num4 * identity[2, 0];
            TFloat num5 = (TFloat)(identity[0, 1] * (TFloat2)this[0, 2] + identity[1, 1] * (TFloat2)this[1, 2] +
                identity[2, 1] * (TFloat2)this[2, 2]);
            identity[0, 2] -= num5 * identity[0, 1];
            identity[1, 2] -= num5 * identity[1, 1];
            identity[2, 2] -= num5 * identity[2, 1];
            TFloat num6 = 1f / (TFloat)Mathf.Sqrt(identity[0, 2] * (TFloat2)identity[0, 2] +
                                                 identity[1, 2] * (TFloat2)identity[1, 2] +
                                                 identity[2, 2] * (TFloat2)identity[2, 2]);
            identity[0, 2] *= num6;
            identity[1, 2] *= num6;
            identity[2, 2] *= num6;
            if (identity[0, 0] * (TFloat2)identity[1, 1] * identity[2, 2] +
                identity[0, 1] * (TFloat2)identity[1, 2] * identity[2, 0] +
                identity[0, 2] * (TFloat2)identity[1, 0] * identity[2, 1] -
                identity[0, 2] * (TFloat2)identity[1, 1] * identity[2, 0] -
                identity[0, 1] * (TFloat2)identity[1, 0] * identity[2, 2] -
                identity[0, 0] * (TFloat2)identity[1, 2] * identity[2, 1] < 0.0)
            {
                for (int index1 = 0; index1 < 3; ++index1)
                {
                    for (int index2 = 0; index2 < 3; ++index2)
                        identity[index1, index2] = -identity[index1, index2];
                }
            }

            scale = new Vector3((TFloat)(identity[0, 0] * (TFloat2)this[0, 0] + identity[1, 0] * (TFloat2)this[1, 0] + identity[2, 0] * (TFloat2)this[2, 0]),
                                    (TFloat)(identity[0, 1] * (TFloat2)this[0, 1] + identity[1, 1] * (TFloat2)this[1, 1] +
                                        identity[2, 1] * (TFloat2)this[2, 1]),
                                    (TFloat)(identity[0, 2] * (TFloat2)this[0, 2] + identity[1, 2] * (TFloat2)this[1, 2] +
                                        identity[2, 2] * (TFloat2)this[2, 2]));
            rotation = Quaternion.CreateFromRotationMatrix(identity);
            translation = new Vector3(this[0, 3], this[1, 3], this[2, 3]);
        }

        public TFloat Determinant()
        {
            TFloat m00 = this.m00;
            TFloat m10 = this.m10;
            TFloat m20 = this.m20;
            TFloat m30 = this.m30;
            TFloat m01 = this.m01;
            TFloat m11 = this.m11;
            TFloat m21 = this.m21;
            TFloat m31 = this.m31;
            TFloat m02 = this.m02;
            TFloat m12 = this.m12;
            TFloat m22 = this.m22;
            TFloat m32 = this.m32;
            TFloat m03 = this.m03;
            TFloat m13 = this.m13;
            TFloat m23 = this.m23;
            TFloat m33 = this.m33;
            TFloat num1 = (TFloat)(m22 * (TFloat2)m33 - m32 * (TFloat2)m23);
            TFloat num2 = (TFloat)(m12 * (TFloat2)m33 - m32 * (TFloat2)m13);
            TFloat num3 = (TFloat)(m12 * (TFloat2)m23 - m22 * (TFloat2)m13);
            TFloat num4 = (TFloat)(m02 * (TFloat2)m33 - m32 * (TFloat2)m03);
            TFloat num5 = (TFloat)(m02 * (TFloat2)m23 - m22 * (TFloat2)m03);
            TFloat num6 = (TFloat)(m02 * (TFloat2)m13 - m12 * (TFloat2)m03);
            return (TFloat)(m00 * (m11 * (TFloat2)num1 - m21 * (TFloat2)num2 + m31 * (TFloat2)num3) -
                m10 * (m01 * (TFloat2)num1 - m21 * (TFloat2)num4 + m31 * (TFloat2)num5) +
                m20 * (m01 * (TFloat2)num2 - m11 * (TFloat2)num4 + m31 * (TFloat2)num6) -
                m30 * (m01 * (TFloat2)num3 - m11 * (TFloat2)num5 + m21 * (TFloat2)num6));
        }

        public bool Equals(Matrix4x4 other)
        {
            return GetColumn(0).Equals(other.GetColumn(0)) && GetColumn(1).Equals(other.GetColumn(1)) && GetColumn(2).Equals(other.GetColumn(2)) && GetColumn(3).Equals(other.GetColumn(3));
        }

        public string ToString(string format)
        {
            return string.Format("{0},{1},{2},{3}|{4},{5},{6},{7}|{8},{9},{10},{11}|{12},{13},{14},{15}|", new object[]
            {
                m00.ToString(format),
                m01.ToString(format),
                m02.ToString(format),
                m03.ToString(format),
                m10.ToString(format),
                m11.ToString(format),
                m12.ToString(format),
                m13.ToString(format),
                m20.ToString(format),
                m21.ToString(format),
                m22.ToString(format),
                m23.ToString(format),
                m30.ToString(format),
                m31.ToString(format),
                m32.ToString(format),
                m33.ToString(format)
            });
        }

        public static Matrix4x4 Scale(Vector3 vector)
        {
            var result = new Matrix4x4()
            {
                m00 = vector.x,
                m11 = vector.y,
                m22 = vector.z,
                m33 = 1f
            };
            return result;
        }

        public static Matrix4x4 Translate(Vector3 vector)
        {
            var result = new Matrix4x4()
            {
                m00 = 1f,
                m03 = vector.x,
                m11 = 1f,
                m13 = vector.y,
                m22 = 1f,
                m23 = vector.z,
                m33 = 1f
            };
            return result;
        }

        public static Matrix4x4 Rotate(Quaternion q)
        {
            TFloat num = q.x * 2f;
            TFloat num2 = q.y * 2f;
            TFloat num3 = q.z * 2f;
            TFloat num4 = q.x * num;
            TFloat num5 = q.y * num2;
            TFloat num6 = q.z * num3;
            TFloat num7 = q.x * num2;
            TFloat num8 = q.x * num3;
            TFloat num9 = q.y * num3;
            TFloat num10 = q.w * num;
            TFloat num11 = q.w * num2;
            TFloat num12 = q.w * num3;
            Matrix4x4 result;
            result.m00 = 1f - (num5 + num6);
            result.m10 = num7 + num12;
            result.m20 = num8 - num11;
            result.m30 = 0f;
            result.m01 = num7 - num12;
            result.m11 = 1f - (num4 + num6);
            result.m21 = num9 + num10;
            result.m31 = 0f;
            result.m02 = num8 + num11;
            result.m12 = num9 - num10;
            result.m22 = 1f - (num4 + num5);
            result.m32 = 0f;
            result.m03 = 0f;
            result.m13 = 0f;
            result.m23 = 0f;
            result.m33 = 1f;
            return result;
        }

        public static Matrix4x4 CreateTranslation(Vector3 position)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = 1f;
            matrix44.m01 = 0.0f;
            matrix44.m02 = 0.0f;
            matrix44.m03 = position.x;
            matrix44.m10 = 0.0f;
            matrix44.m11 = 1f;
            matrix44.m12 = 0.0f;
            matrix44.m13 = position.y;
            matrix44.m20 = 0.0f;
            matrix44.m21 = 0.0f;
            matrix44.m22 = 1f;
            matrix44.m23 = position.z;
            matrix44.m30 = 0.0f;
            matrix44.m31 = 0.0f;
            matrix44.m32 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateTranslation(ref Vector3 position, out Matrix4x4 matrix)
        {
            matrix.m00 = 1f;
            matrix.m01 = 0.0f;
            matrix.m02 = 0.0f;
            matrix.m03 = position.x;
            matrix.m10 = 0.0f;
            matrix.m11 = 1f;
            matrix.m12 = 0.0f;
            matrix.m13 = position.y;
            matrix.m20 = 0.0f;
            matrix.m21 = 0.0f;
            matrix.m22 = 1f;
            matrix.m23 = position.z;
            matrix.m30 = 0.0f;
            matrix.m31 = 0.0f;
            matrix.m32 = 0.0f;
            matrix.m33 = 1f;
        }

        public static Matrix4x4 CreateScale(Vector3 scales)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = scales.x;
            matrix44.m01 = 0.0f;
            matrix44.m02 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m10 = 0.0f;
            matrix44.m11 = scales.y;
            matrix44.m12 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m20 = 0.0f;
            matrix44.m21 = 0.0f;
            matrix44.m22 = scales.z;
            matrix44.m23 = 0.0f;
            matrix44.m30 = 0.0f;
            matrix44.m31 = 0.0f;
            matrix44.m32 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s)
        {
            Matrix4x4 m1 = CreateTranslation(pos);
            Matrix4x4 m2 = CreateFromQuaternion(q);
            Matrix4x4 m3 = CreateScale(s);
            return m1 * m2 * m3;
        }

        public static void CreateScale(ref Vector3 scales, out Matrix4x4 matrix)
        {
            matrix.m00 = scales.x;
            matrix.m01 = 0.0f;
            matrix.m02 = 0.0f;
            matrix.m03 = 0.0f;
            matrix.m10 = 0.0f;
            matrix.m11 = scales.y;
            matrix.m12 = 0.0f;
            matrix.m13 = 0.0f;
            matrix.m20 = 0.0f;
            matrix.m21 = 0.0f;
            matrix.m22 = scales.z;
            matrix.m23 = 0.0f;
            matrix.m30 = 0.0f;
            matrix.m31 = 0.0f;
            matrix.m32 = 0.0f;
            matrix.m33 = 1f;
        }

        public static Matrix4x4 CreateOrthographic(TFloat width, TFloat height, TFloat zNearPlane, TFloat zFarPlane)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = 2f / width;
            matrix44.m10 = matrix44.m20 = matrix44.m30 = 0.0f;
            matrix44.m11 = 2f / height;
            matrix44.m01 = matrix44.m21 = matrix44.m31 = 0.0f;
            matrix44.m22 = (TFloat)(1.0 / (zNearPlane - (TFloat2)zFarPlane));
            matrix44.m02 = matrix44.m12 = matrix44.m32 = 0.0f;
            matrix44.m03 = matrix44.m13 = 0.0f;
            matrix44.m23 = zNearPlane / (zNearPlane - zFarPlane);
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateOrthographic(TFloat width, TFloat height, TFloat zNearPlane, TFloat zFarPlane, out Matrix4x4 matrix)
        {
            matrix.m00 = 2f / width;
            matrix.m10 = matrix.m20 = matrix.m30 = 0.0f;
            matrix.m11 = 2f / height;
            matrix.m01 = matrix.m21 = matrix.m31 = 0.0f;
            matrix.m22 = (TFloat)(1.0 / (zNearPlane - (TFloat2)zFarPlane));
            matrix.m02 = matrix.m12 = matrix.m32 = 0.0f;
            matrix.m03 = matrix.m13 = 0.0f;
            matrix.m23 = zNearPlane / (zNearPlane - zFarPlane);
            matrix.m33 = 1f;
        }

        public static Matrix4x4 CreateLookAt(Vector3 cameraPosition, Vector3 cameraTarget, Vector3 cameraUpVector)
        {
            var vector = Vector3.Normalize(cameraTarget - cameraPosition);
            var vector2 = Vector3.Normalize(Vector3.Cross(cameraUpVector, vector));
            var vector3 = Vector3.Cross(vector, vector2);
            Matrix4x4 result = default;
            result.m00 = vector2.x;
            result.m01 = vector3.x;
            result.m02 = vector.x;
            result.m03 = 0;
            result.m10 = vector2.y;
            result.m11 = vector3.y;
            result.m12 = vector.y;
            result.m13 = 0;
            result.m20 = vector2.z;
            result.m21 = vector3.z;
            result.m22 = vector.z;
            result.m23 = 0;
            result.m30 = 0f - Vector3.Dot(vector2, cameraPosition);
            result.m31 = 0f - Vector3.Dot(vector3, cameraPosition);
            result.m32 = 0f - Vector3.Dot(vector, cameraPosition);
            result.m33 = 1f;
            return result;
        }

        public static Matrix4x4 CreateFromQuaternion(Quaternion quaternion)
        {
            TFloat num1 = quaternion.x * quaternion.x;
            TFloat num2 = quaternion.y * quaternion.y;
            TFloat num3 = quaternion.z * quaternion.z;
            TFloat num4 = quaternion.x * quaternion.y;
            TFloat num5 = quaternion.z * quaternion.w;
            TFloat num6 = quaternion.z * quaternion.x;
            TFloat num7 = quaternion.y * quaternion.w;
            TFloat num8 = quaternion.y * quaternion.z;
            TFloat num9 = quaternion.x * quaternion.w;
            Matrix4x4 matrix44;
            matrix44.m00 = (TFloat)(1.0 - 2.0 * (num2 + (TFloat2)num3));
            matrix44.m10 = (TFloat)(2.0 * (num4 + (TFloat2)num5));
            matrix44.m20 = (TFloat)(2.0 * (num6 - (TFloat2)num7));
            matrix44.m30 = 0.0f;
            matrix44.m01 = (TFloat)(2.0 * (num4 - (TFloat2)num5));
            matrix44.m11 = (TFloat)(1.0 - 2.0 * (num3 + (TFloat2)num1));
            matrix44.m21 = (TFloat)(2.0 * (num8 + (TFloat2)num9));
            matrix44.m31 = 0.0f;
            matrix44.m02 = (TFloat)(2.0 * (num6 + (TFloat2)num7));
            matrix44.m12 = (TFloat)(2.0 * (num8 - (TFloat2)num9));
            matrix44.m22 = (TFloat)(1.0 - 2.0 * (num2 + (TFloat2)num1));
            matrix44.m32 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m23 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateFromQuaternion(ref Quaternion quaternion, out Matrix4x4 matrix)
        {
            TFloat num1 = quaternion.x * quaternion.x;
            TFloat num2 = quaternion.y * quaternion.y;
            TFloat num3 = quaternion.z * quaternion.z;
            TFloat num4 = quaternion.x * quaternion.y;
            TFloat num5 = quaternion.z * quaternion.w;
            TFloat num6 = quaternion.z * quaternion.x;
            TFloat num7 = quaternion.y * quaternion.w;
            TFloat num8 = quaternion.y * quaternion.z;
            TFloat num9 = quaternion.x * quaternion.w;
            matrix.m00 = (TFloat)(1.0 - 2.0 * (num2 + (TFloat2)num3));
            matrix.m10 = (TFloat)(2.0 * (num4 + (TFloat2)num5));
            matrix.m20 = (TFloat)(2.0 * (num6 - (TFloat2)num7));
            matrix.m30 = 0.0f;
            matrix.m01 = (TFloat)(2.0 * (num4 - (TFloat2)num5));
            matrix.m11 = (TFloat)(1.0 - 2.0 * (num3 + (TFloat2)num1));
            matrix.m21 = (TFloat)(2.0 * (num8 + (TFloat2)num9));
            matrix.m31 = 0.0f;
            matrix.m02 = (TFloat)(2.0 * (num6 + (TFloat2)num7));
            matrix.m12 = (TFloat)(2.0 * (num8 - (TFloat2)num9));
            matrix.m22 = (TFloat)(1.0 - 2.0 * (num2 + (TFloat2)num1));
            matrix.m32 = 0.0f;
            matrix.m03 = 0.0f;
            matrix.m13 = 0.0f;
            matrix.m23 = 0.0f;
            matrix.m33 = 1f;
        }

        public static Matrix4x4 CreateFromYawPitchRoll(TFloat yaw, TFloat pitch, TFloat roll)
        {
            Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll, out Quaternion result);
            return Matrix4x4.CreateFromQuaternion(result);
        }

        public static void CreateFromYawPitchRoll(TFloat yaw, TFloat pitch, TFloat roll, out Matrix4x4 result)
        {
            Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll, out Quaternion result1);
            result = Matrix4x4.CreateFromQuaternion(result1);
        }

        public static Matrix4x4 CreateRotationX(TFloat radians)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            Matrix4x4 matrix44;
            matrix44.m00 = 1f;
            matrix44.m10 = 0.0f;
            matrix44.m20 = 0.0f;
            matrix44.m30 = 0.0f;
            matrix44.m01 = 0.0f;
            matrix44.m11 = num1;
            matrix44.m21 = num2;
            matrix44.m31 = 0.0f;
            matrix44.m02 = 0.0f;
            matrix44.m12 = -num2;
            matrix44.m22 = num1;
            matrix44.m32 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m23 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateRotationX(TFloat radians, out Matrix4x4 result)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            result.m00 = 1f;
            result.m10 = 0.0f;
            result.m20 = 0.0f;
            result.m30 = 0.0f;
            result.m01 = 0.0f;
            result.m11 = num1;
            result.m21 = num2;
            result.m31 = 0.0f;
            result.m02 = 0.0f;
            result.m12 = -num2;
            result.m22 = num1;
            result.m32 = 0.0f;
            result.m03 = 0.0f;
            result.m13 = 0.0f;
            result.m23 = 0.0f;
            result.m33 = 1f;
        }

        public static Matrix4x4 CreateRotationY(TFloat radians)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            Matrix4x4 matrix44;
            matrix44.m00 = num1;
            matrix44.m10 = 0.0f;
            matrix44.m20 = -num2;
            matrix44.m30 = 0.0f;
            matrix44.m01 = 0.0f;
            matrix44.m11 = 1f;
            matrix44.m21 = 0.0f;
            matrix44.m31 = 0.0f;
            matrix44.m02 = num2;
            matrix44.m12 = 0.0f;
            matrix44.m22 = num1;
            matrix44.m32 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m23 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateRotationY(TFloat radians, out Matrix4x4 result)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            result.m00 = num1;
            result.m10 = 0.0f;
            result.m20 = -num2;
            result.m30 = 0.0f;
            result.m01 = 0.0f;
            result.m11 = 1f;
            result.m21 = 0.0f;
            result.m31 = 0.0f;
            result.m02 = num2;
            result.m12 = 0.0f;
            result.m22 = num1;
            result.m32 = 0.0f;
            result.m03 = 0.0f;
            result.m13 = 0.0f;
            result.m23 = 0.0f;
            result.m33 = 1f;
        }

        public static Matrix4x4 CreateRotationZ(TFloat radians)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            Matrix4x4 matrix44;
            matrix44.m00 = num1;
            matrix44.m10 = num2;
            matrix44.m20 = 0.0f;
            matrix44.m30 = 0.0f;
            matrix44.m01 = -num2;
            matrix44.m11 = num1;
            matrix44.m21 = 0.0f;
            matrix44.m31 = 0.0f;
            matrix44.m02 = 0.0f;
            matrix44.m12 = 0.0f;
            matrix44.m22 = 1f;
            matrix44.m32 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m23 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateRotationZ(TFloat radians, out Matrix4x4 result)
        {
            TFloat num1 = Mathf.Cos(radians);
            TFloat num2 = Mathf.Sin(radians);
            result.m00 = num1;
            result.m10 = num2;
            result.m20 = 0.0f;
            result.m30 = 0.0f;
            result.m01 = -num2;
            result.m11 = num1;
            result.m21 = 0.0f;
            result.m31 = 0.0f;
            result.m02 = 0.0f;
            result.m12 = 0.0f;
            result.m22 = 1f;
            result.m32 = 0.0f;
            result.m03 = 0.0f;
            result.m13 = 0.0f;
            result.m23 = 0.0f;
            result.m33 = 1f;
        }

        public static Matrix4x4 CreateFromAxisAngle(Vector3 axis, TFloat angle)
        {
            TFloat x = axis.x;
            TFloat y = axis.y;
            TFloat z = axis.z;
            TFloat num1 = Mathf.Sin(angle);
            TFloat num2 = Mathf.Cos(angle);
            TFloat num3 = x * x;
            TFloat num4 = y * y;
            TFloat num5 = z * z;
            TFloat num6 = x * y;
            TFloat num7 = x * z;
            TFloat num8 = y * z;
            Matrix4x4 matrix44;
            matrix44.m00 = num3 + num2 * (1f - num3);
            matrix44.m10 = (TFloat)(num6 - num2 * (TFloat2)num6 + num1 * (TFloat2)z);
            matrix44.m20 = (TFloat)(num7 - num2 * (TFloat2)num7 - num1 * (TFloat2)y);
            matrix44.m30 = 0.0f;
            matrix44.m01 = (TFloat)(num6 - num2 * (TFloat2)num6 - num1 * (TFloat2)z);
            matrix44.m11 = num4 + num2 * (1f - num4);
            matrix44.m21 = (TFloat)(num8 - num2 * (TFloat2)num8 + num1 * (TFloat2)x);
            matrix44.m31 = 0.0f;
            matrix44.m02 = (TFloat)(num7 - num2 * (TFloat2)num7 + num1 * (TFloat2)y);
            matrix44.m12 = (TFloat)(num8 - num2 * (TFloat2)num8 - num1 * (TFloat2)x);
            matrix44.m22 = num5 + num2 * (1f - num5);
            matrix44.m32 = 0.0f;
            matrix44.m03 = 0.0f;
            matrix44.m13 = 0.0f;
            matrix44.m23 = 0.0f;
            matrix44.m33 = 1f;
            return matrix44;
        }

        public static void CreateFromAxisAngle(ref Vector3 axis, TFloat angle, out Matrix4x4 result)
        {
            TFloat x = axis.x;
            TFloat y = axis.y;
            TFloat z = axis.z;
            TFloat num1 = Mathf.Sin(angle);
            TFloat num2 = Mathf.Cos(angle);
            TFloat num3 = x * x;
            TFloat num4 = y * y;
            TFloat num5 = z * z;
            TFloat num6 = x * y;
            TFloat num7 = x * z;
            TFloat num8 = y * z;
            result.m00 = num3 + num2 * (1f - num3);
            result.m10 = (TFloat)(num6 - num2 * (TFloat2)num6 + num1 * (TFloat2)z);
            result.m20 = (TFloat)(num7 - num2 * (TFloat2)num7 - num1 * (TFloat2)y);
            result.m30 = 0.0f;
            result.m01 = (TFloat)(num6 - num2 * (TFloat2)num6 - num1 * (TFloat2)z);
            result.m11 = num4 + num2 * (1f - num4);
            result.m21 = (TFloat)(num8 - num2 * (TFloat2)num8 + num1 * (TFloat2)x);
            result.m31 = 0.0f;
            result.m02 = (TFloat)(num7 - num2 * (TFloat2)num7 + num1 * (TFloat2)y);
            result.m12 = (TFloat)(num8 - num2 * (TFloat2)num8 - num1 * (TFloat2)x);
            result.m22 = num5 + num2 * (1f - num5);
            result.m32 = 0.0f;
            result.m03 = 0.0f;
            result.m13 = 0.0f;
            result.m23 = 0.0f;
            result.m33 = 1f;
        }

        public static Matrix4x4 Transpose(Matrix4x4 matrix)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = matrix.m00;
            matrix44.m01 = matrix.m10;
            matrix44.m02 = matrix.m20;
            matrix44.m03 = matrix.m30;
            matrix44.m10 = matrix.m01;
            matrix44.m11 = matrix.m11;
            matrix44.m12 = matrix.m21;
            matrix44.m13 = matrix.m31;
            matrix44.m20 = matrix.m02;
            matrix44.m21 = matrix.m12;
            matrix44.m22 = matrix.m22;
            matrix44.m23 = matrix.m32;
            matrix44.m30 = matrix.m03;
            matrix44.m31 = matrix.m13;
            matrix44.m32 = matrix.m23;
            matrix44.m33 = matrix.m33;
            return matrix44;
        }

        public static void Transpose(ref Matrix4x4 matrix, out Matrix4x4 result)
        {
            result.m00 = matrix.m00;
            result.m01 = matrix.m10;
            result.m02 = matrix.m20;
            result.m03 = matrix.m30;
            result.m10 = matrix.m01;
            result.m11 = matrix.m11;
            result.m12 = matrix.m21;
            result.m13 = matrix.m31;
            result.m20 = matrix.m02;
            result.m21 = matrix.m12;
            result.m22 = matrix.m22;
            result.m23 = matrix.m32;
            result.m30 = matrix.m03;
            result.m31 = matrix.m13;
            result.m32 = matrix.m23;
            result.m33 = matrix.m33;
        }

        public static Matrix4x4 Invert(Matrix4x4 matrix)
        {
            TFloat m00 = matrix.m00;
            TFloat m10 = matrix.m10;
            TFloat m20 = matrix.m20;
            TFloat m30 = matrix.m30;
            TFloat m01 = matrix.m01;
            TFloat m11 = matrix.m11;
            TFloat m21 = matrix.m21;
            TFloat m31 = matrix.m31;
            TFloat m02 = matrix.m02;
            TFloat m12 = matrix.m12;
            TFloat m22 = matrix.m22;
            TFloat m32 = matrix.m32;
            TFloat m03 = matrix.m03;
            TFloat m13 = matrix.m13;
            TFloat m23 = matrix.m23;
            TFloat m33 = matrix.m33;
            TFloat num1 = (TFloat)(m22 * (TFloat2)m33 - m32 * (TFloat2)m23);
            TFloat num2 = (TFloat)(m12 * (TFloat2)m33 - m32 * (TFloat2)m13);
            TFloat num3 = (TFloat)(m12 * (TFloat2)m23 - m22 * (TFloat2)m13);
            TFloat num4 = (TFloat)(m02 * (TFloat2)m33 - m32 * (TFloat2)m03);
            TFloat num5 = (TFloat)(m02 * (TFloat2)m23 - m22 * (TFloat2)m03);
            TFloat num6 = (TFloat)(m02 * (TFloat2)m13 - m12 * (TFloat2)m03);
            TFloat num7 = (TFloat)(m11 * (TFloat2)num1 - m21 * (TFloat2)num2 + m31 * (TFloat2)num3);
            TFloat num8 = -(TFloat)(m01 * (TFloat2)num1 - m21 * (TFloat2)num4 + m31 * (TFloat2)num5);
            TFloat num9 = (TFloat)(m01 * (TFloat2)num2 - m11 * (TFloat2)num4 + m31 * (TFloat2)num6);
            TFloat num10 = -(TFloat)(m01 * (TFloat2)num3 - m11 * (TFloat2)num5 + m21 * (TFloat2)num6);
            TFloat num11 = (TFloat)(1.0 / (m00 * (TFloat2)num7 + m10 * (TFloat2)num8 + m20 * (TFloat2)num9 +
                m30 * (TFloat2)num10));
            Matrix4x4 matrix44;
            matrix44.m00 = num7 * num11;
            matrix44.m01 = num8 * num11;
            matrix44.m02 = num9 * num11;
            matrix44.m03 = num10 * num11;
            matrix44.m10 = -(TFloat)(m10 * (TFloat2)num1 - m20 * (TFloat2)num2 + m30 * (TFloat2)num3) * num11;
            matrix44.m11 = (TFloat)(m00 * (TFloat2)num1 - m20 * (TFloat2)num4 + m30 * (TFloat2)num5) * num11;
            matrix44.m12 = -(TFloat)(m00 * (TFloat2)num2 - m10 * (TFloat2)num4 + m30 * (TFloat2)num6) * num11;
            matrix44.m13 = (TFloat)(m00 * (TFloat2)num3 - m10 * (TFloat2)num5 + m20 * (TFloat2)num6) * num11;
            TFloat num12 = (TFloat)(m21 * (TFloat2)m33 - m31 * (TFloat2)m23);
            TFloat num13 = (TFloat)(m11 * (TFloat2)m33 - m31 * (TFloat2)m13);
            TFloat num14 = (TFloat)(m11 * (TFloat2)m23 - m21 * (TFloat2)m13);
            TFloat num15 = (TFloat)(m01 * (TFloat2)m33 - m31 * (TFloat2)m03);
            TFloat num16 = (TFloat)(m01 * (TFloat2)m23 - m21 * (TFloat2)m03);
            TFloat num17 = (TFloat)(m01 * (TFloat2)m13 - m11 * (TFloat2)m03);
            matrix44.m20 = (TFloat)(m10 * (TFloat2)num12 - m20 * (TFloat2)num13 + m30 * (TFloat2)num14) * num11;
            matrix44.m21 = -(TFloat)(m00 * (TFloat2)num12 - m20 * (TFloat2)num15 + m30 * (TFloat2)num16) * num11;
            matrix44.m22 = (TFloat)(m00 * (TFloat2)num13 - m10 * (TFloat2)num15 + m30 * (TFloat2)num17) * num11;
            matrix44.m23 = -(TFloat)(m00 * (TFloat2)num14 - m10 * (TFloat2)num16 + m20 * (TFloat2)num17) * num11;
            TFloat num18 = (TFloat)(m21 * (TFloat2)m32 - m31 * (TFloat2)m22);
            TFloat num19 = (TFloat)(m11 * (TFloat2)m32 - m31 * (TFloat2)m12);
            TFloat num20 = (TFloat)(m11 * (TFloat2)m22 - m21 * (TFloat2)m12);
            TFloat num21 = (TFloat)(m01 * (TFloat2)m32 - m31 * (TFloat2)m02);
            TFloat num22 = (TFloat)(m01 * (TFloat2)m22 - m21 * (TFloat2)m02);
            TFloat num23 = (TFloat)(m01 * (TFloat2)m12 - m11 * (TFloat2)m02);
            matrix44.m30 = -(TFloat)(m10 * (TFloat2)num18 - m20 * (TFloat2)num19 + m30 * (TFloat2)num20) * num11;
            matrix44.m31 = (TFloat)(m00 * (TFloat2)num18 - m20 * (TFloat2)num21 + m30 * (TFloat2)num22) * num11;
            matrix44.m32 = -(TFloat)(m00 * (TFloat2)num19 - m10 * (TFloat2)num21 + m30 * (TFloat2)num23) * num11;
            matrix44.m33 = (TFloat)(m00 * (TFloat2)num20 - m10 * (TFloat2)num22 + m20 * (TFloat2)num23) * num11;
            return matrix44;
        }

        public static void Invert(ref Matrix4x4 matrix, out Matrix4x4 result)
        {
            TFloat m00 = matrix.m00;
            TFloat m10 = matrix.m10;
            TFloat m20 = matrix.m20;
            TFloat m30 = matrix.m30;
            TFloat m01 = matrix.m01;
            TFloat m11 = matrix.m11;
            TFloat m21 = matrix.m21;
            TFloat m31 = matrix.m31;
            TFloat m02 = matrix.m02;
            TFloat m12 = matrix.m12;
            TFloat m22 = matrix.m22;
            TFloat m32 = matrix.m32;
            TFloat m03 = matrix.m03;
            TFloat m13 = matrix.m13;
            TFloat m23 = matrix.m23;
            TFloat m33 = matrix.m33;
            TFloat num1 = (TFloat)(m22 * (TFloat2)m33 - m32 * (TFloat2)m23);
            TFloat num2 = (TFloat)(m12 * (TFloat2)m33 - m32 * (TFloat2)m13);
            TFloat num3 = (TFloat)(m12 * (TFloat2)m23 - m22 * (TFloat2)m13);
            TFloat num4 = (TFloat)(m02 * (TFloat2)m33 - m32 * (TFloat2)m03);
            TFloat num5 = (TFloat)(m02 * (TFloat2)m23 - m22 * (TFloat2)m03);
            TFloat num6 = (TFloat)(m02 * (TFloat2)m13 - m12 * (TFloat2)m03);
            TFloat num7 = (TFloat)(m11 * (TFloat2)num1 - m21 * (TFloat2)num2 + m31 * (TFloat2)num3);
            TFloat num8 = -(TFloat)(m01 * (TFloat2)num1 - m21 * (TFloat2)num4 + m31 * (TFloat2)num5);
            TFloat num9 = (TFloat)(m01 * (TFloat2)num2 - m11 * (TFloat2)num4 + m31 * (TFloat2)num6);
            TFloat num10 = -(TFloat)(m01 * (TFloat2)num3 - m11 * (TFloat2)num5 + m21 * (TFloat2)num6);
            TFloat num11 = (TFloat)(1.0 / (m00 * (TFloat2)num7 + m10 * (TFloat2)num8 + m20 * (TFloat2)num9 +
                m30 * (TFloat2)num10));
            result.m00 = num7 * num11;
            result.m01 = num8 * num11;
            result.m02 = num9 * num11;
            result.m03 = num10 * num11;
            result.m10 = -(TFloat)(m10 * (TFloat2)num1 - m20 * (TFloat2)num2 + m30 * (TFloat2)num3) * num11;
            result.m11 = (TFloat)(m00 * (TFloat2)num1 - m20 * (TFloat2)num4 + m30 * (TFloat2)num5) * num11;
            result.m12 = -(TFloat)(m00 * (TFloat2)num2 - m10 * (TFloat2)num4 + m30 * (TFloat2)num6) * num11;
            result.m13 = (TFloat)(m00 * (TFloat2)num3 - m10 * (TFloat2)num5 + m20 * (TFloat2)num6) * num11;
            TFloat num12 = (TFloat)(m21 * (TFloat2)m33 - m31 * (TFloat2)m23);
            TFloat num13 = (TFloat)(m11 * (TFloat2)m33 - m31 * (TFloat2)m13);
            TFloat num14 = (TFloat)(m11 * (TFloat2)m23 - m21 * (TFloat2)m13);
            TFloat num15 = (TFloat)(m01 * (TFloat2)m33 - m31 * (TFloat2)m03);
            TFloat num16 = (TFloat)(m01 * (TFloat2)m23 - m21 * (TFloat2)m03);
            TFloat num17 = (TFloat)(m01 * (TFloat2)m13 - m11 * (TFloat2)m03);
            result.m20 = (TFloat)(m10 * (TFloat2)num12 - m20 * (TFloat2)num13 + m30 * (TFloat2)num14) * num11;
            result.m21 = -(TFloat)(m00 * (TFloat2)num12 - m20 * (TFloat2)num15 + m30 * (TFloat2)num16) * num11;
            result.m22 = (TFloat)(m00 * (TFloat2)num13 - m10 * (TFloat2)num15 + m30 * (TFloat2)num17) * num11;
            result.m23 = -(TFloat)(m00 * (TFloat2)num14 - m10 * (TFloat2)num16 + m20 * (TFloat2)num17) * num11;
            TFloat num18 = (TFloat)(m21 * (TFloat2)m32 - m31 * (TFloat2)m22);
            TFloat num19 = (TFloat)(m11 * (TFloat2)m32 - m31 * (TFloat2)m12);
            TFloat num20 = (TFloat)(m11 * (TFloat2)m22 - m21 * (TFloat2)m12);
            TFloat num21 = (TFloat)(m01 * (TFloat2)m32 - m31 * (TFloat2)m02);
            TFloat num22 = (TFloat)(m01 * (TFloat2)m22 - m21 * (TFloat2)m02);
            TFloat num23 = (TFloat)(m01 * (TFloat2)m12 - m11 * (TFloat2)m02);
            result.m30 = -(TFloat)(m10 * (TFloat2)num18 - m20 * (TFloat2)num19 + m30 * (TFloat2)num20) * num11;
            result.m31 = (TFloat)(m00 * (TFloat2)num18 - m20 * (TFloat2)num21 + m30 * (TFloat2)num22) * num11;
            result.m32 = -(TFloat)(m00 * (TFloat2)num19 - m10 * (TFloat2)num21 + m30 * (TFloat2)num23) * num11;
            result.m33 = (TFloat)(m00 * (TFloat2)num20 - m10 * (TFloat2)num22 + m20 * (TFloat2)num23) * num11;
        }

        public static Matrix4x4 Add(Matrix4x4 matrix1, Matrix4x4 matrix2)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = matrix1.m00 + matrix2.m00;
            matrix44.m01 = matrix1.m01 + matrix2.m01;
            matrix44.m02 = matrix1.m02 + matrix2.m02;
            matrix44.m03 = matrix1.m03 + matrix2.m03;
            matrix44.m10 = matrix1.m10 + matrix2.m10;
            matrix44.m11 = matrix1.m11 + matrix2.m11;
            matrix44.m12 = matrix1.m12 + matrix2.m12;
            matrix44.m13 = matrix1.m13 + matrix2.m13;
            matrix44.m20 = matrix1.m20 + matrix2.m20;
            matrix44.m21 = matrix1.m21 + matrix2.m21;
            matrix44.m22 = matrix1.m22 + matrix2.m22;
            matrix44.m23 = matrix1.m23 + matrix2.m23;
            matrix44.m30 = matrix1.m30 + matrix2.m30;
            matrix44.m31 = matrix1.m31 + matrix2.m31;
            matrix44.m32 = matrix1.m32 + matrix2.m32;
            matrix44.m33 = matrix1.m33 + matrix2.m33;
            return matrix44;
        }

        public static void Add(ref Matrix4x4 matrix1, ref Matrix4x4 matrix2, out Matrix4x4 result)
        {
            result.m00 = matrix1.m00 + matrix2.m00;
            result.m01 = matrix1.m01 + matrix2.m01;
            result.m02 = matrix1.m02 + matrix2.m02;
            result.m03 = matrix1.m03 + matrix2.m03;
            result.m10 = matrix1.m10 + matrix2.m10;
            result.m11 = matrix1.m11 + matrix2.m11;
            result.m12 = matrix1.m12 + matrix2.m12;
            result.m13 = matrix1.m13 + matrix2.m13;
            result.m20 = matrix1.m20 + matrix2.m20;
            result.m21 = matrix1.m21 + matrix2.m21;
            result.m22 = matrix1.m22 + matrix2.m22;
            result.m23 = matrix1.m23 + matrix2.m23;
            result.m30 = matrix1.m30 + matrix2.m30;
            result.m31 = matrix1.m31 + matrix2.m31;
            result.m32 = matrix1.m32 + matrix2.m32;
            result.m33 = matrix1.m33 + matrix2.m33;
        }

        public static Matrix4x4 Sub(Matrix4x4 matrix1, Matrix4x4 matrix2)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = matrix1.m00 - matrix2.m00;
            matrix44.m01 = matrix1.m01 - matrix2.m01;
            matrix44.m02 = matrix1.m02 - matrix2.m02;
            matrix44.m03 = matrix1.m03 - matrix2.m03;
            matrix44.m10 = matrix1.m10 - matrix2.m10;
            matrix44.m11 = matrix1.m11 - matrix2.m11;
            matrix44.m12 = matrix1.m12 - matrix2.m12;
            matrix44.m13 = matrix1.m13 - matrix2.m13;
            matrix44.m20 = matrix1.m20 - matrix2.m20;
            matrix44.m21 = matrix1.m21 - matrix2.m21;
            matrix44.m22 = matrix1.m22 - matrix2.m22;
            matrix44.m23 = matrix1.m23 - matrix2.m23;
            matrix44.m30 = matrix1.m30 - matrix2.m30;
            matrix44.m31 = matrix1.m31 - matrix2.m31;
            matrix44.m32 = matrix1.m32 - matrix2.m32;
            matrix44.m33 = matrix1.m33 - matrix2.m33;
            return matrix44;
        }

        public static void Sub(ref Matrix4x4 matrix1, ref Matrix4x4 matrix2, out Matrix4x4 result)
        {
            result.m00 = matrix1.m00 - matrix2.m00;
            result.m01 = matrix1.m01 - matrix2.m01;
            result.m02 = matrix1.m02 - matrix2.m02;
            result.m03 = matrix1.m03 - matrix2.m03;
            result.m10 = matrix1.m10 - matrix2.m10;
            result.m11 = matrix1.m11 - matrix2.m11;
            result.m12 = matrix1.m12 - matrix2.m12;
            result.m13 = matrix1.m13 - matrix2.m13;
            result.m20 = matrix1.m20 - matrix2.m20;
            result.m21 = matrix1.m21 - matrix2.m21;
            result.m22 = matrix1.m22 - matrix2.m22;
            result.m23 = matrix1.m23 - matrix2.m23;
            result.m30 = matrix1.m30 - matrix2.m30;
            result.m31 = matrix1.m31 - matrix2.m31;
            result.m32 = matrix1.m32 - matrix2.m32;
            result.m33 = matrix1.m33 - matrix2.m33;
        }

        public static Matrix4x4 Multiply(Matrix4x4 matrix1, Matrix4x4 matrix2)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m00 + matrix1.m01 * (TFloat2)matrix2.m10 +
                matrix1.m02 * (TFloat2)matrix2.m20 + matrix1.m03 * (TFloat2)matrix2.m30);
            matrix44.m01 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m01 + matrix1.m01 * (TFloat2)matrix2.m11 +
                matrix1.m02 * (TFloat2)matrix2.m21 + matrix1.m03 * (TFloat2)matrix2.m31);
            matrix44.m02 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m02 + matrix1.m01 * (TFloat2)matrix2.m12 +
                matrix1.m02 * (TFloat2)matrix2.m22 + matrix1.m03 * (TFloat2)matrix2.m32);
            matrix44.m03 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m03 + matrix1.m01 * (TFloat2)matrix2.m13 +
                matrix1.m02 * (TFloat2)matrix2.m23 + matrix1.m03 * (TFloat2)matrix2.m33);
            matrix44.m10 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m00 + matrix1.m11 * (TFloat2)matrix2.m10 +
                matrix1.m12 * (TFloat2)matrix2.m20 + matrix1.m13 * (TFloat2)matrix2.m30);
            matrix44.m11 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m01 + matrix1.m11 * (TFloat2)matrix2.m11 +
                matrix1.m12 * (TFloat2)matrix2.m21 + matrix1.m13 * (TFloat2)matrix2.m31);
            matrix44.m12 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m02 + matrix1.m11 * (TFloat2)matrix2.m12 +
                matrix1.m12 * (TFloat2)matrix2.m22 + matrix1.m13 * (TFloat2)matrix2.m32);
            matrix44.m13 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m03 + matrix1.m11 * (TFloat2)matrix2.m13 +
                matrix1.m12 * (TFloat2)matrix2.m23 + matrix1.m13 * (TFloat2)matrix2.m33);
            matrix44.m20 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m00 + matrix1.m21 * (TFloat2)matrix2.m10 +
                matrix1.m22 * (TFloat2)matrix2.m20 + matrix1.m23 * (TFloat2)matrix2.m30);
            matrix44.m21 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m01 + matrix1.m21 * (TFloat2)matrix2.m11 +
                matrix1.m22 * (TFloat2)matrix2.m21 + matrix1.m23 * (TFloat2)matrix2.m31);
            matrix44.m22 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m02 + matrix1.m21 * (TFloat2)matrix2.m12 +
                matrix1.m22 * (TFloat2)matrix2.m22 + matrix1.m23 * (TFloat2)matrix2.m32);
            matrix44.m23 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m03 + matrix1.m21 * (TFloat2)matrix2.m13 +
                matrix1.m22 * (TFloat2)matrix2.m23 + matrix1.m23 * (TFloat2)matrix2.m33);
            matrix44.m30 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m00 + matrix1.m31 * (TFloat2)matrix2.m10 +
                matrix1.m32 * (TFloat2)matrix2.m20 + matrix1.m33 * (TFloat2)matrix2.m30);
            matrix44.m31 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m01 + matrix1.m31 * (TFloat2)matrix2.m11 +
                matrix1.m32 * (TFloat2)matrix2.m21 + matrix1.m33 * (TFloat2)matrix2.m31);
            matrix44.m32 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m02 + matrix1.m31 * (TFloat2)matrix2.m12 +
                matrix1.m32 * (TFloat2)matrix2.m22 + matrix1.m33 * (TFloat2)matrix2.m32);
            matrix44.m33 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m03 + matrix1.m31 * (TFloat2)matrix2.m13 +
                matrix1.m32 * (TFloat2)matrix2.m23 + matrix1.m33 * (TFloat2)matrix2.m33);
            return matrix44;
        }

        public static void Multiply(ref Matrix4x4 matrix1, ref Matrix4x4 matrix2, out Matrix4x4 result)
        {
            TFloat num1 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m00 + matrix1.m01 * (TFloat2)matrix2.m10 +
                matrix1.m02 * (TFloat2)matrix2.m20 + matrix1.m03 * (TFloat2)matrix2.m30);
            TFloat num2 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m01 + matrix1.m01 * (TFloat2)matrix2.m11 +
                matrix1.m02 * (TFloat2)matrix2.m21 + matrix1.m03 * (TFloat2)matrix2.m31);
            TFloat num3 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m02 + matrix1.m01 * (TFloat2)matrix2.m12 +
                matrix1.m02 * (TFloat2)matrix2.m22 + matrix1.m03 * (TFloat2)matrix2.m32);
            TFloat num4 = (TFloat)(matrix1.m00 * (TFloat2)matrix2.m03 + matrix1.m01 * (TFloat2)matrix2.m13 +
                matrix1.m02 * (TFloat2)matrix2.m23 + matrix1.m03 * (TFloat2)matrix2.m33);
            TFloat num5 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m00 + matrix1.m11 * (TFloat2)matrix2.m10 +
                matrix1.m12 * (TFloat2)matrix2.m20 + matrix1.m13 * (TFloat2)matrix2.m30);
            TFloat num6 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m01 + matrix1.m11 * (TFloat2)matrix2.m11 +
                matrix1.m12 * (TFloat2)matrix2.m21 + matrix1.m13 * (TFloat2)matrix2.m31);
            TFloat num7 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m02 + matrix1.m11 * (TFloat2)matrix2.m12 +
                matrix1.m12 * (TFloat2)matrix2.m22 + matrix1.m13 * (TFloat2)matrix2.m32);
            TFloat num8 = (TFloat)(matrix1.m10 * (TFloat2)matrix2.m03 + matrix1.m11 * (TFloat2)matrix2.m13 +
                matrix1.m12 * (TFloat2)matrix2.m23 + matrix1.m13 * (TFloat2)matrix2.m33);
            TFloat num9 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m00 + matrix1.m21 * (TFloat2)matrix2.m10 +
                matrix1.m22 * (TFloat2)matrix2.m20 + matrix1.m23 * (TFloat2)matrix2.m30);
            TFloat num10 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m01 + matrix1.m21 * (TFloat2)matrix2.m11 +
                matrix1.m22 * (TFloat2)matrix2.m21 + matrix1.m23 * (TFloat2)matrix2.m31);
            TFloat num11 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m02 + matrix1.m21 * (TFloat2)matrix2.m12 +
                matrix1.m22 * (TFloat2)matrix2.m22 + matrix1.m23 * (TFloat2)matrix2.m32);
            TFloat num12 = (TFloat)(matrix1.m20 * (TFloat2)matrix2.m03 + matrix1.m21 * (TFloat2)matrix2.m13 +
                matrix1.m22 * (TFloat2)matrix2.m23 + matrix1.m23 * (TFloat2)matrix2.m33);
            TFloat num13 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m00 + matrix1.m31 * (TFloat2)matrix2.m10 +
                matrix1.m32 * (TFloat2)matrix2.m20 + matrix1.m33 * (TFloat2)matrix2.m30);
            TFloat num14 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m01 + matrix1.m31 * (TFloat2)matrix2.m11 +
                matrix1.m32 * (TFloat2)matrix2.m21 + matrix1.m33 * (TFloat2)matrix2.m31);
            TFloat num15 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m02 + matrix1.m31 * (TFloat2)matrix2.m12 +
                matrix1.m32 * (TFloat2)matrix2.m22 + matrix1.m33 * (TFloat2)matrix2.m32);
            TFloat num16 = (TFloat)(matrix1.m30 * (TFloat2)matrix2.m03 + matrix1.m31 * (TFloat2)matrix2.m13 +
                matrix1.m32 * (TFloat2)matrix2.m23 + matrix1.m33 * (TFloat2)matrix2.m33);
            result.m00 = num1;
            result.m01 = num2;
            result.m02 = num3;
            result.m03 = num4;
            result.m10 = num5;
            result.m11 = num6;
            result.m12 = num7;
            result.m13 = num8;
            result.m20 = num9;
            result.m21 = num10;
            result.m22 = num11;
            result.m23 = num12;
            result.m30 = num13;
            result.m31 = num14;
            result.m32 = num15;
            result.m33 = num16;
        }

        public static Vector4 TransformVector4(Matrix4x4 matrix, Vector4 vector)
        {
            TFloat num1 = (TFloat)(vector.x * (TFloat2)matrix.m00 + vector.y * (TFloat2)matrix.m01 +
                vector.z * (TFloat2)matrix.m02 + vector.w * (TFloat2)matrix.m03);
            TFloat num2 = (TFloat)(vector.x * (TFloat2)matrix.m10 + vector.y * (TFloat2)matrix.m11 +
                vector.z * (TFloat2)matrix.m12 + vector.w * (TFloat2)matrix.m13);
            TFloat num3 = (TFloat)(vector.x * (TFloat2)matrix.m20 + vector.y * (TFloat2)matrix.m21 +
                vector.z * (TFloat2)matrix.m22 + vector.w * (TFloat2)matrix.m23);
            TFloat num4 = (TFloat)(vector.x * (TFloat2)matrix.m30 + vector.y * (TFloat2)matrix.m31 +
                vector.z * (TFloat2)matrix.m32 + vector.w * (TFloat2)matrix.m33);
            Vector4 vector4;
            vector4.x = num1;
            vector4.y = num2;
            vector4.z = num3;
            vector4.w = num4;
            return vector4;
        }

        public static void TransformVector4(ref Matrix4x4 matrix, ref Vector4 vector, out Vector4 result)
        {
            TFloat num1 = (TFloat)(vector.x * (TFloat2)matrix.m00 + vector.y * (TFloat2)matrix.m01 +
                vector.z * (TFloat2)matrix.m02 + vector.w * (TFloat2)matrix.m03);
            TFloat num2 = (TFloat)(vector.x * (TFloat2)matrix.m10 + vector.y * (TFloat2)matrix.m11 +
                vector.z * (TFloat2)matrix.m12 + vector.w * (TFloat2)matrix.m13);
            TFloat num3 = (TFloat)(vector.x * (TFloat2)matrix.m20 + vector.y * (TFloat2)matrix.m21 +
                vector.z * (TFloat2)matrix.m22 + vector.w * (TFloat2)matrix.m23);
            TFloat num4 = (TFloat)(vector.x * (TFloat2)matrix.m30 + vector.y * (TFloat2)matrix.m31 +
                vector.z * (TFloat2)matrix.m32 + vector.w * (TFloat2)matrix.m33);
            result.x = num1;
            result.y = num2;
            result.z = num3;
            result.w = num4;
        }

        public static Vector3 TransformPosition(Matrix4x4 matrix, Vector3 position)
        {
            TFloat num1 = (TFloat)(position.x * (TFloat2)matrix.m00 + position.y * (TFloat2)matrix.m01 +
                position.z * (TFloat2)matrix.m02) + matrix.m03;
            TFloat num2 = (TFloat)(position.x * (TFloat2)matrix.m10 + position.y * (TFloat2)matrix.m11 +
                position.z * (TFloat2)matrix.m12) + matrix.m13;
            TFloat num3 = (TFloat)(position.x * (TFloat2)matrix.m20 + position.y * (TFloat2)matrix.m21 +
                position.z * (TFloat2)matrix.m22) + matrix.m23;
            Vector3 vector3;
            vector3.x = num1;
            vector3.y = num2;
            vector3.z = num3;
            return vector3;
        }

        public static void TransformPosition(ref Matrix4x4 matrix, ref Vector3 position, out Vector3 result)
        {
            TFloat num1 = (TFloat)(position.x * (TFloat2)matrix.m00 + position.y * (TFloat2)matrix.m01 +
                position.z * (TFloat2)matrix.m02) + matrix.m03;
            TFloat num2 = (TFloat)(position.x * (TFloat2)matrix.m10 + position.y * (TFloat2)matrix.m11 +
                position.z * (TFloat2)matrix.m12) + matrix.m13;
            TFloat num3 = (TFloat)(position.x * (TFloat2)matrix.m20 + position.y * (TFloat2)matrix.m21 +
                position.z * (TFloat2)matrix.m22) + matrix.m23;
            result.x = num1;
            result.y = num2;
            result.z = num3;
        }

        public static Vector3 TransformDirection(Matrix4x4 matrix, Vector3 direction)
        {
            TFloat num1 = (TFloat)(direction.x * (TFloat2)matrix.m00 + direction.y * (TFloat2)matrix.m01 +
                direction.z * (TFloat2)matrix.m02);
            TFloat num2 = (TFloat)(direction.x * (TFloat2)matrix.m10 + direction.y * (TFloat2)matrix.m11 +
                direction.z * (TFloat2)matrix.m12);
            TFloat num3 = (TFloat)(direction.x * (TFloat2)matrix.m20 + direction.y * (TFloat2)matrix.m21 +
                direction.z * (TFloat2)matrix.m22);
            Vector3 vector3;
            vector3.x = num1;
            vector3.y = num2;
            vector3.z = num3;
            return vector3;
        }

        public static void TransformDirection(ref Matrix4x4 matrix, ref Vector3 direction, out Vector3 result)
        {
            TFloat num1 = (TFloat)(direction.x * (TFloat2)matrix.m00 + direction.y * (TFloat2)matrix.m01 +
                direction.z * (TFloat2)matrix.m02);
            TFloat num2 = (TFloat)(direction.x * (TFloat2)matrix.m10 + direction.y * (TFloat2)matrix.m11 +
                direction.z * (TFloat2)matrix.m12);
            TFloat num3 = (TFloat)(direction.x * (TFloat2)matrix.m20 + direction.y * (TFloat2)matrix.m21 +
                direction.z * (TFloat2)matrix.m22);
            result.x = num1;
            result.y = num2;
            result.z = num3;
        }

        // ===== 7. Override Methods =====

        public override int GetHashCode()
        {
            return GetColumn(0).GetHashCode() ^ GetColumn(1).GetHashCode() << 2 ^ GetColumn(2).GetHashCode() >> 2 ^ GetColumn(3).GetHashCode() >> 1;
        }

        public override bool Equals(object other)
        {
            return other is Matrix4x4 && Equals((Matrix4x4)other);
        }

        public override string ToString()
        {
            return string.Format("{0:F3},{1:F3},{2:F3},{3:F3}|{4:F3},{5:F3},{6:F3},{7:F3}|{8:F3},{9:F3},{10:F3},{11:F3}|{12:F3},{13:F3},{14:F3},{15:F3}|", new object[]
            {
                m00,
                m01,
                m02,
                m03,
                m10,
                m11,
                m12,
                m13,
                m20,
                m21,
                m22,
                m23,
                m30,
                m31,
                m32,
                m33
            });
        }

        // ===== 8. Operators =====

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix4x4 operator *(Matrix4x4 lhs, Matrix4x4 rhs)
        {
            Matrix4x4 result;
            result.m00 = (TFloat)(lhs.m00 * (TFloat2)rhs.m00 + lhs.m01 * (TFloat2)rhs.m10 + lhs.m02 * (TFloat2)rhs.m20 + lhs.m03 * (TFloat2)rhs.m30);
            result.m01 = (TFloat)(lhs.m00 * (TFloat2)rhs.m01 + lhs.m01 * (TFloat2)rhs.m11 + lhs.m02 * (TFloat2)rhs.m21 + lhs.m03 * (TFloat2)rhs.m31);
            result.m02 = (TFloat)(lhs.m00 * (TFloat2)rhs.m02 + lhs.m01 * (TFloat2)rhs.m12 + lhs.m02 * (TFloat2)rhs.m22 + lhs.m03 * (TFloat2)rhs.m32);
            result.m03 = (TFloat)(lhs.m00 * (TFloat2)rhs.m03 + lhs.m01 * (TFloat2)rhs.m13 + lhs.m02 * (TFloat2)rhs.m23 + lhs.m03 * (TFloat2)rhs.m33);
            result.m10 = (TFloat)(lhs.m10 * (TFloat2)rhs.m00 + lhs.m11 * (TFloat2)rhs.m10 + lhs.m12 * (TFloat2)rhs.m20 + lhs.m13 * (TFloat2)rhs.m30);
            result.m11 = (TFloat)(lhs.m10 * (TFloat2)rhs.m01 + lhs.m11 * (TFloat2)rhs.m11 + lhs.m12 * (TFloat2)rhs.m21 + lhs.m13 * (TFloat2)rhs.m31);
            result.m12 = (TFloat)(lhs.m10 * (TFloat2)rhs.m02 + lhs.m11 * (TFloat2)rhs.m12 + lhs.m12 * (TFloat2)rhs.m22 + lhs.m13 * (TFloat2)rhs.m32);
            result.m13 = (TFloat)(lhs.m10 * (TFloat2)rhs.m03 + lhs.m11 * (TFloat2)rhs.m13 + lhs.m12 * (TFloat2)rhs.m23 + lhs.m13 * (TFloat2)rhs.m33);
            result.m20 = (TFloat)(lhs.m20 * (TFloat2)rhs.m00 + lhs.m21 * (TFloat2)rhs.m10 + lhs.m22 * (TFloat2)rhs.m20 + lhs.m23 * (TFloat2)rhs.m30);
            result.m21 = (TFloat)(lhs.m20 * (TFloat2)rhs.m01 + lhs.m21 * (TFloat2)rhs.m11 + lhs.m22 * (TFloat2)rhs.m21 + lhs.m23 * (TFloat2)rhs.m31);
            result.m22 = (TFloat)(lhs.m20 * (TFloat2)rhs.m02 + lhs.m21 * (TFloat2)rhs.m12 + lhs.m22 * (TFloat2)rhs.m22 + lhs.m23 * (TFloat2)rhs.m32);
            result.m23 = (TFloat)(lhs.m20 * (TFloat2)rhs.m03 + lhs.m21 * (TFloat2)rhs.m13 + lhs.m22 * (TFloat2)rhs.m23 + lhs.m23 * (TFloat2)rhs.m33);
            result.m30 = (TFloat)(lhs.m30 * (TFloat2)rhs.m00 + lhs.m31 * (TFloat2)rhs.m10 + lhs.m32 * (TFloat2)rhs.m20 + lhs.m33 * (TFloat2)rhs.m30);
            result.m31 = (TFloat)(lhs.m30 * (TFloat2)rhs.m01 + lhs.m31 * (TFloat2)rhs.m11 + lhs.m32 * (TFloat2)rhs.m21 + lhs.m33 * (TFloat2)rhs.m31);
            result.m32 = (TFloat)(lhs.m30 * (TFloat2)rhs.m02 + lhs.m31 * (TFloat2)rhs.m12 + lhs.m32 * (TFloat2)rhs.m22 + lhs.m33 * (TFloat2)rhs.m32);
            result.m33 = (TFloat)(lhs.m30 * (TFloat2)rhs.m03 + lhs.m31 * (TFloat2)rhs.m13 + lhs.m32 * (TFloat2)rhs.m23 + lhs.m33 * (TFloat2)rhs.m33);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector4 operator *(Matrix4x4 lhs, Vector4 vector)
        {
            Vector4 result;
            result.x = lhs.m00 * vector.x + lhs.m01 * vector.y + lhs.m02 * vector.z + lhs.m03 * vector.w;
            result.y = lhs.m10 * vector.x + lhs.m11 * vector.y + lhs.m12 * vector.z + lhs.m13 * vector.w;
            result.z = lhs.m20 * vector.x + lhs.m21 * vector.y + lhs.m22 * vector.z + lhs.m23 * vector.w;
            result.w = lhs.m30 * vector.x + lhs.m31 * vector.y + lhs.m32 * vector.z + lhs.m33 * vector.w;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix4x4 operator -(Matrix4x4 matrix1)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = -matrix1.m00;
            matrix44.m01 = -matrix1.m01;
            matrix44.m02 = -matrix1.m02;
            matrix44.m03 = -matrix1.m03;
            matrix44.m10 = -matrix1.m10;
            matrix44.m11 = -matrix1.m11;
            matrix44.m12 = -matrix1.m12;
            matrix44.m13 = -matrix1.m13;
            matrix44.m20 = -matrix1.m20;
            matrix44.m21 = -matrix1.m21;
            matrix44.m22 = -matrix1.m22;
            matrix44.m23 = -matrix1.m23;
            matrix44.m30 = -matrix1.m30;
            matrix44.m31 = -matrix1.m31;
            matrix44.m32 = -matrix1.m32;
            matrix44.m33 = -matrix1.m33;
            return matrix44;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix4x4 operator +(Matrix4x4 matrix1, Matrix4x4 matrix2)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = matrix1.m00 + matrix2.m00;
            matrix44.m01 = matrix1.m01 + matrix2.m01;
            matrix44.m02 = matrix1.m02 + matrix2.m02;
            matrix44.m03 = matrix1.m03 + matrix2.m03;
            matrix44.m10 = matrix1.m10 + matrix2.m10;
            matrix44.m11 = matrix1.m11 + matrix2.m11;
            matrix44.m12 = matrix1.m12 + matrix2.m12;
            matrix44.m13 = matrix1.m13 + matrix2.m13;
            matrix44.m20 = matrix1.m20 + matrix2.m20;
            matrix44.m21 = matrix1.m21 + matrix2.m21;
            matrix44.m22 = matrix1.m22 + matrix2.m22;
            matrix44.m23 = matrix1.m23 + matrix2.m23;
            matrix44.m30 = matrix1.m30 + matrix2.m30;
            matrix44.m31 = matrix1.m31 + matrix2.m31;
            matrix44.m32 = matrix1.m32 + matrix2.m32;
            matrix44.m33 = matrix1.m33 + matrix2.m33;
            return matrix44;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix4x4 operator -(Matrix4x4 matrix1, Matrix4x4 matrix2)
        {
            Matrix4x4 matrix44;
            matrix44.m00 = matrix1.m00 - matrix2.m00;
            matrix44.m01 = matrix1.m01 - matrix2.m01;
            matrix44.m02 = matrix1.m02 - matrix2.m02;
            matrix44.m03 = matrix1.m03 - matrix2.m03;
            matrix44.m10 = matrix1.m10 - matrix2.m10;
            matrix44.m11 = matrix1.m11 - matrix2.m11;
            matrix44.m12 = matrix1.m12 - matrix2.m12;
            matrix44.m13 = matrix1.m13 - matrix2.m13;
            matrix44.m20 = matrix1.m20 - matrix2.m20;
            matrix44.m21 = matrix1.m21 - matrix2.m21;
            matrix44.m22 = matrix1.m22 - matrix2.m22;
            matrix44.m23 = matrix1.m23 - matrix2.m23;
            matrix44.m30 = matrix1.m30 - matrix2.m30;
            matrix44.m31 = matrix1.m31 - matrix2.m31;
            matrix44.m32 = matrix1.m32 - matrix2.m32;
            matrix44.m33 = matrix1.m33 - matrix2.m33;
            return matrix44;
        }

#if UNITY_5_3_OR_NEWER // Unity 侧互操作，服务端不编译
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator UnityEngine.Matrix4x4(Matrix4x4 v)
        {
            return new UnityEngine.Matrix4x4(new Vector4(v.m00, v.m10, v.m20, v.m30), new Vector4(v.m01, v.m11, v.m21, v.m31), new Vector4(v.m02, v.m12, v.m22, v.m32),new Vector4(v.m03, v.m13, v.m23,v.m33));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator Matrix4x4(UnityEngine.Matrix4x4 v)
        {
            return new Matrix4x4(new Vector4(v.m00, v.m10, v.m20, v.m30), new Vector4(v.m01, v.m11, v.m21, v.m31), new Vector4(v.m02, v.m12, v.m22, v.m32),new Vector4(v.m03, v.m13, v.m23,v.m33));
        }
#endif

        public static bool operator ==(Matrix4x4 lhs, Matrix4x4 rhs)
        {
            return lhs.GetColumn(0) == rhs.GetColumn(0) && lhs.GetColumn(1) == rhs.GetColumn(1) && lhs.GetColumn(2) == rhs.GetColumn(2) && lhs.GetColumn(3) == rhs.GetColumn(3);
        }

        public static bool operator !=(Matrix4x4 lhs, Matrix4x4 rhs)
        {
            return !(lhs == rhs);
        }

        // ===== 9. Nested types =====
        // (none)
    }
}
