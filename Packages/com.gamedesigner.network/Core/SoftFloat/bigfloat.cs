// Inspired by https://github.com/CodesInChaos/SoftFloat (MIT License)
// bigfloat: IEEE 754 binary64 deterministic soft-float

using System;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace SoftFloat
{
    /// <summary>
    /// Deterministic 64-bit floating point (IEEE 754 binary64).
    /// Internal representation is identical to IEEE binary64, stored in a ulong.
    /// All arithmetic is implemented in software for cross-platform determinism.
    /// </summary>
    [DebuggerDisplay("{ToStringInv()}")]
    [Serializable]
    public struct bigfloat : IEquatable<bigfloat>, IComparable<bigfloat>, IComparable, IFormattable
    {
        public ulong RawValue;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bigfloat(ulong raw)
        {
            RawValue = raw;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat FromRaw(ulong raw) => new bigfloat(raw);

        public ulong RawMantissa => RawValue & 0x000FFFFFFFFFFFFFUL;

        private long Mantissa
        {
            get
            {
                if (RawExponent != 0)
                {
                    ulong sign = (ulong)((long)RawValue >> 63);
                    return (long)(((RawMantissa | 0x0010000000000000UL) ^ sign) - sign);
                }
                else
                {
                    ulong sign = (ulong)((long)RawValue >> 63);
                    return (long)((RawMantissa ^ sign) - sign);
                }
            }
        }

        private short Exponent => (short)((short)RawExponent - ExponentBias);
        public ushort RawExponent => (ushort)((RawValue >> MantissaBits) & 0x7FF);

        public const ulong SignMask = 0x8000000000000000UL;
        public const int MantissaBits = 52;
        private const int ExponentBits = 11;
        public const int ExponentBias = 1023;

        private const ulong RawZero = 0;
        private const ulong RawNaN = 0xFFF8000000000000UL;
        public const ulong RawPositiveInfinity = 0x7FF0000000000000UL;
        public const ulong RawNegativeInfinity = RawPositiveInfinity ^ SignMask;
        private const ulong RawOne = 0x3FF0000000000000UL;
        private const ulong RawMinusOne = RawOne ^ SignMask;
        private const ulong RawMaxValue = 0x7FEFFFFFFFFFFFFFUL;
        private const ulong RawMinValue = 0x7FEFFFFFFFFFFFFFUL ^ SignMask;
        private const ulong RawEpsilon = 0x0000000000000001UL;

        public static bigfloat Pi = (bigfloat)3.14159265358979323846d;
        public static bigfloat E = (bigfloat)2.71828182845904523536d;

        public static bigfloat Zero => new bigfloat(0);
        public static bigfloat One => new bigfloat(RawOne);
        public static bigfloat MinusOne => new bigfloat(RawMinusOne);
        public static bigfloat NaN => new bigfloat(RawNaN);
        public static bigfloat PositiveInfinity => new bigfloat(RawPositiveInfinity);
        public static bigfloat NegativeInfinity => new bigfloat(RawNegativeInfinity);
        public static bigfloat MaxValue => new bigfloat(RawMaxValue);
        public static bigfloat MinValue => new bigfloat(RawMinValue);
        public static bigfloat Epsilon => new bigfloat(RawEpsilon);

        public override string ToString() => ((double)this).ToString();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat FromParts(bool sign, uint exponent, ulong mantissa)
        {
            return FromRaw((sign ? SignMask : 0) | ((ulong)(exponent & 0x7FF) << MantissaBits) | (mantissa & ((1UL << MantissaBits) - 1)));
        }

        #region Conversions

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(float f)
        {
            uint raw = ReinterpretFloatToInt32(f);
            return FromRaw(ConvertFloatToDouble(raw));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float(bigfloat f)
        {
            return (float)ReinterpretInt64ToDouble(f.RawValue);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(double d)
        {
            return new bigfloat(ReinterpretDoubleToInt64(d));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double(bigfloat f)
        {
            return ReinterpretInt64ToDouble(f.RawValue);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(decimal f)
        {
            return (bigfloat)(double)f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator decimal(bigfloat f)
        {
            return (decimal)(double)f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(long v)
        {
            if (v == 0) return Zero;
            if (v == long.MinValue) return FromRaw(0xC3E0000000000000UL);

            bool negative = v < 0;
            ulong u = (ulong)(negative ? -v : v);

            int lzcnt = clz(u);
            int shifts;
            if (lzcnt < 11)
            {
                int count = 11 - lzcnt;
                u >>= count;
                shifts = -count;
            }
            else
            {
                int count = lzcnt - 11;
                u <<= count;
                shifts = count;
            }

            uint exponent = (uint)(ExponentBias + MantissaBits - shifts);
            return FromParts(negative, exponent, u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator long(bigfloat f)
        {
            if (f.Exponent < 0) return 0;

            int shift = MantissaBits - f.Exponent;
            long mantissa = (long)(f.RawMantissa | (1UL << MantissaBits));
            long value = shift < 0 ? mantissa << -shift : mantissa >> shift;
            return f.IsPositive() ? value : -value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(int value)
        {
            return (bigfloat)(long)value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator int(bigfloat f)
        {
            return (int)(long)f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator bigfloat(sfloat f)
        {
            return FromRaw(ConvertFloatToDouble(f.RawValue));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator sfloat(bigfloat f)
        {
            return sfloat.FromRaw(ConvertDoubleToFloat(f.RawValue));
        }

        /// <summary>Convert binary32 raw bits to binary64 raw bits.</summary>
        private static ulong ConvertFloatToDouble(uint rawFloat)
        {
            uint sign = rawFloat & 0x80000000;
            uint exp = (rawFloat >> 23) & 0xFF;
            uint man = rawFloat & 0x007FFFFF;

            if (exp == 0xFF)
            {
                // NaN or Infinity
                return (ulong)sign << 32 | 0x7FF0000000000000UL | ((ulong)man << 29);
            }
            if (exp == 0)
            {
                // Zero or subnormal
                if (man == 0) return (ulong)sign << 32;
                // Normalize subnormal
                int shift = sfloat.clz((int)man) - 8;
                man <<= shift;
                exp = 1 - (uint)shift;
            }

            uint newExp = exp - 127u + 1023u;
            return ((ulong)sign << 32) | ((ulong)newExp << 52) | ((ulong)man << 29);
        }

        /// <summary>Convert binary64 raw bits to binary32 raw bits.</summary>
        private static uint ConvertDoubleToFloat(ulong rawDouble)
        {
            ulong sign = rawDouble >> 32 & 0x80000000;
            ulong exp = (rawDouble >> 52) & 0x7FF;
            ulong man = rawDouble & 0x000FFFFFFFFFFFFFUL;

            if (exp == 0x7FF)
            {
                return (uint)(sign | 0x7F800000 | (man >> 29));
            }
            if (exp == 0)
            {
                if (man == 0) return (uint)sign;
                return (uint)sign; // Subnormal underflows to zero
            }

            long newExp = (long)exp - 1023L + 127L;
            if (newExp >= 255) return (uint)(sign | 0x7F800000); // Overflow
            if (newExp <= 0) return (uint)sign; // Underflow

            return (uint)(sign | ((ulong)newExp << 23) | (man >> 29));
        }

        #endregion

        #region Bit utilities

        /// <summary>Count leading zeros for a 64-bit value. Returns 0..64.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int clz(ulong x)
        {
            if (x == 0) return 64;
            int n = 0;
            if ((x & 0xFFFFFFFF00000000UL) == 0) { n += 32; x <<= 32; }
            if ((x & 0xFFFF000000000000UL) == 0) { n += 16; x <<= 16; }
            if ((x & 0xFF00000000000000UL) == 0) { n += 8;  x <<= 8;  }
            if ((x & 0xF000000000000000UL) == 0) { n += 4;  x <<= 4;  }
            if ((x & 0xC000000000000000UL) == 0) { n += 2;  x <<= 2;  }
            if ((x & 0x8000000000000000UL) == 0) { n += 1;  }
            return n;
        }

        /// <summary>Count leading zeros for a 32-bit value. Returns 0..32.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int clz(uint x)
        {
            return clz((ulong)x << 32);
        }

        // Pre-computed shift amounts for InternalAdd normalization.
        // With 6 guard bits, we pre-shift absMan by a multiple of 8 so that
        // (absMan >> MantissaBits) fits in a byte for BitScanReverse8 lookup.
        // amount = ((clz - 1) / 8) * 8  (with C# truncation toward zero)
        private static readonly int[] normalizeAmounts = new int[64]
        {
            0,  0,  0,  0,  0,  0,  0,  0,  0,  8,  8,  8,  8,  8,  8,  8,
            8, 16, 16, 16, 16, 16, 16, 16, 16, 24, 24, 24, 24, 24, 24, 24,
           24, 32, 32, 32, 32, 32, 32, 32, 32, 40, 40, 40, 40, 40, 40, 40,
           40, 48, 48, 48, 48, 48, 48, 48, 48, 56, 56, 56, 56, 56, 56, 56
        };

        private static readonly byte[] msb = new byte[256]
        {
            0, 0, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3,
            4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
            5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7
        };

        // 64-bit × 64-bit → 128-bit signed multiply (Math.BigMul fallback)
        private static long BigMul(long a, long b, out long low)
        {
            bool neg = (a < 0) != (b < 0);
            ulong ua = a < 0 ? (ulong)(-a) : (ulong)a;
            ulong ub = b < 0 ? (ulong)(-b) : (ulong)b;

            ulong aLo = ua & 0xFFFFFFFF;
            ulong aHi = ua >> 32;
            ulong bLo = ub & 0xFFFFFFFF;
            ulong bHi = ub >> 32;

            ulong lo = aLo * bLo;
            ulong mid1 = aLo * bHi;
            ulong mid2 = aHi * bLo;
            ulong hi = aHi * bHi;

            ulong mid = mid1 + mid2;
            if (mid < mid1) hi += 1UL;

            ulong loMid = (lo >> 32) + (mid & 0xFFFFFFFF);
            hi += loMid >> 32;
            lo = (lo & 0xFFFFFFFF) | ((loMid & 0xFFFFFFFF) << 32);
            hi += mid >> 32;

            if (neg)
            {
                lo = ~lo + 1;
                hi = ~hi + (lo == 0 ? 1UL : 0UL);
            }

            low = (long)lo;
            return (long)hi;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int BitScanReverse8(int b) => msb[b];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe uint ReinterpretFloatToInt32(float f) => *(uint*)&f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe float ReinterpretIntToFloat32(uint i) => *(float*)&i;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe ulong ReinterpretDoubleToInt64(double d) => *(ulong*)&d;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe double ReinterpretInt64ToDouble(ulong i) => *(double*)&i;

        #endregion

        #region Addition

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator +(bigfloat f) => f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator -(bigfloat f) => new bigfloat(f.RawValue ^ SignMask);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bigfloat InternalAdd(bigfloat f1, bigfloat f2)
        {
            ushort rawExp1 = f1.RawExponent;
            ushort rawExp2 = f2.RawExponent;
            int deltaExp = rawExp1 - rawExp2;

            if (rawExp1 != 0x7FF)
            {
                // Finite
                if (deltaExp > 58)
                    return f1;

                long man1;
                long man2;
                if (rawExp2 != 0)
                {
                    ulong sign1 = (ulong)((long)f1.RawValue >> 63);
                    man1 = (long)(((f1.RawMantissa | 0x0010000000000000UL) ^ sign1) - sign1);
                    ulong sign2 = (ulong)((long)f2.RawValue >> 63);
                    man2 = (long)(((f2.RawMantissa | 0x0010000000000000UL) ^ sign2) - sign2);
                }
                else
                {
                    ulong sign2 = (ulong)((long)f2.RawValue >> 63);
                    man2 = (long)((f2.RawMantissa ^ sign2) - sign2);

                    man1 = f1.Mantissa;

                    rawExp2 = 1;
                    if (rawExp1 == 0)
                        rawExp1 = 1;

                    deltaExp = rawExp1 - rawExp2;
                }

                long man = (man1 << 6) + ((man2 << 6) >> deltaExp);
                long absMan = Math.Abs(man);
                if (absMan == 0)
                    return Zero;

                int rawExp = rawExp1 - 6;

                int amount = normalizeAmounts[clz((ulong)absMan)];
                rawExp -= amount;
                absMan <<= amount;

                int msbIndex = BitScanReverse8((int)((ulong)absMan >> 56)) + 4;
                rawExp += msbIndex;
                absMan >>= msbIndex;

                if ((uint)(rawExp - 1) < 0x7FE)
                {
                    ulong raw = (ulong)man & SignMask | (ulong)(uint)rawExp << MantissaBits | ((ulong)absMan & 0x000FFFFFFFFFFFFFUL);
                    return new bigfloat(raw);
                }
                else
                {
                    if (rawExp >= 0x7FF)
                        return man >= 0 ? PositiveInfinity : NegativeInfinity;

                    if (rawExp >= -52)
                    {
                        ulong raw = (ulong)man & SignMask | (ulong)(absMan >> (-rawExp + 1));
                        return new bigfloat(raw);
                    }

                    return Zero;
                }
            }
            else
            {
                // Special
                if (rawExp2 != 0x7FF)
                    return f1;

                return f1.RawValue == f2.RawValue ? f1 : NaN;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator +(bigfloat f1, bigfloat f2)
        {
            return (int)f1.RawExponent - (int)f2.RawExponent >= 0 ? InternalAdd(f1, f2) : InternalAdd(f2, f1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator -(bigfloat f1, bigfloat f2) => f1 + (-f2);

        #endregion

        #region Multiplication

        /// <summary>Bit that should contain the implied leading 1 after multiplication.</summary>
        private const ulong MantissaMsbMask = 1UL << (MantissaBits + 1); // bit 53

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator *(bigfloat f1, bigfloat f2)
        {
            long man1;
            int rawExp1 = f1.RawExponent;
            ulong sign1;
            ulong sign2;

            if (rawExp1 == 0)
            {
                sign1 = (ulong)((long)f1.RawValue >> 63);
                long rawMan1 = (long)f1.RawMantissa;
                if (rawMan1 == 0)
                {
                    if (f2.IsFinite())
                        return new bigfloat((f1.RawValue ^ f2.RawValue) & SignMask);
                    return NaN;
                }

                int shift = clz((ulong)rawMan1 & 0x000FFFFFFFFFFFFFUL) - 11;
                rawMan1 <<= shift;
                rawExp1 = 1 - shift;
                man1 = (long)(((ulong)rawMan1 ^ sign1) - sign1);
            }
            else if (rawExp1 != 0x7FF)
            {
                sign1 = (ulong)((long)f1.RawValue >> 63);
                man1 = (long)(((f1.RawMantissa | 0x0010000000000000UL) ^ sign1) - sign1);
            }
            else
            {
                if (f1.RawValue == RawPositiveInfinity)
                {
                    if (f2.IsZero() || f2.IsNaN()) return NaN;
                    return ((long)f2.RawValue >= 0) ? PositiveInfinity : NegativeInfinity;
                }
                if (f1.RawValue == RawNegativeInfinity)
                {
                    if (f2.IsZero() || f2.IsNaN()) return NaN;
                    return ((long)f2.RawValue < 0) ? PositiveInfinity : NegativeInfinity;
                }
                return f1;
            }

            long man2;
            int rawExp2 = f2.RawExponent;
            if (rawExp2 == 0)
            {
                sign2 = (ulong)((long)f2.RawValue >> 63);
                long rawMan2 = (long)f2.RawMantissa;
                if (rawMan2 == 0)
                {
                    if (f1.IsFinite())
                        return new bigfloat((f1.RawValue ^ f2.RawValue) & SignMask);
                    return NaN;
                }

                int shift = clz((ulong)rawMan2 & 0x000FFFFFFFFFFFFFUL) - 11;
                rawMan2 <<= shift;
                rawExp2 = 1 - shift;
                man2 = (long)(((ulong)rawMan2 ^ sign2) - sign2);
            }
            else if (rawExp2 != 0x7FF)
            {
                sign2 = (ulong)((long)f2.RawValue >> 63);
                man2 = (long)(((f2.RawMantissa | 0x0010000000000000UL) ^ sign2) - sign2);
            }
            else
            {
                if (f2.RawValue == RawPositiveInfinity)
                {
                    if (f1.IsZero()) return NaN;
                    return ((long)f1.RawValue >= 0) ? PositiveInfinity : NegativeInfinity;
                }
                if (f2.RawValue == RawNegativeInfinity)
                {
                    if (f1.IsZero()) return NaN;
                    return ((long)f1.RawValue < 0) ? PositiveInfinity : NegativeInfinity;
                }
                return f2;
            }

            // 53-bit * 53-bit = 106-bit product.
            // Math.BigMul gives the full 128-bit signed product of two 64-bit values.
            long high = BigMul(man1, man2, out long low);
            // Extract product bits [105:52]: (high << 12) takes upper bits, (low >> 52) takes lower bits
            long man = (long)(((ulong)high << 12) | ((ulong)low >> 52));
            ulong absMan = (ulong)Math.Abs(man);
            int rawExp = rawExp1 + rawExp2 - ExponentBias;
            ulong sign = (ulong)man & SignMask;

            // If bit 53 is set, the product's msb is one position too high; shift right to normalize
            if ((absMan & MantissaMsbMask) != 0)
            {
                absMan >>= 1;
                rawExp++;
            }

            if (rawExp >= 0x7FF)
                return new bigfloat(sign | RawPositiveInfinity);

            if (rawExp <= 0)
            {
                if (rawExp <= -52)
                    return new bigfloat(sign);
                absMan >>= -rawExp + 1;
                rawExp = 0;
            }

            ulong raw = sign | (ulong)(uint)rawExp << MantissaBits | (absMan & 0x000FFFFFFFFFFFFFUL);
            return new bigfloat(raw);
        }

        #endregion

        #region Division

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator /(bigfloat f1, bigfloat f2)
        {
            if (f1.IsNaN() || f2.IsNaN())
                return NaN;

            long man1;
            int rawExp1 = f1.RawExponent;
            ulong sign1;
            ulong sign2;

            if (rawExp1 == 0)
            {
                sign1 = (ulong)((long)f1.RawValue >> 63);
                long rawMan1 = (long)f1.RawMantissa;
                if (rawMan1 == 0)
                {
                    if (f2.IsZero()) return NaN;
                    return new bigfloat((f1.RawValue ^ f2.RawValue) & SignMask);
                }

                int shift = clz((ulong)rawMan1 & 0x000FFFFFFFFFFFFFUL) - 11;
                rawMan1 <<= shift;
                rawExp1 = 1 - shift;
                man1 = (long)(((ulong)rawMan1 ^ sign1) - sign1);
            }
            else if (rawExp1 != 0x7FF)
            {
                sign1 = (ulong)((long)f1.RawValue >> 63);
                man1 = (long)(((f1.RawMantissa | 0x0010000000000000UL) ^ sign1) - sign1);
            }
            else
            {
                if (f1.RawValue == RawPositiveInfinity)
                {
                    if (f2.IsZero()) return PositiveInfinity;
                    return NaN;
                }
                if (f1.RawValue == RawNegativeInfinity)
                {
                    if (f2.IsZero()) return NegativeInfinity;
                    return NaN;
                }
                return f1;
            }

            long man2;
            int rawExp2 = f2.RawExponent;
            if (rawExp2 == 0)
            {
                sign2 = (ulong)((long)f2.RawValue >> 63);
                long rawMan2 = (long)f2.RawMantissa;
                if (rawMan2 == 0)
                    return new bigfloat(((f1.RawValue ^ f2.RawValue) & SignMask) | RawPositiveInfinity);

                int shift = clz((ulong)rawMan2 & 0x000FFFFFFFFFFFFFUL) - 11;
                rawMan2 <<= shift;
                rawExp2 = 1 - shift;
                man2 = (long)(((ulong)rawMan2 ^ sign2) - sign2);
            }
            else if (rawExp2 != 0x7FF)
            {
                sign2 = (ulong)((long)f2.RawValue >> 63);
                man2 = (long)(((f2.RawMantissa | 0x0010000000000000UL) ^ sign2) - sign2);
            }
            else
            {
                if (f2.RawValue == RawPositiveInfinity)
                {
                    if (f1.IsZero()) return Zero;
                    return ((long)f1.RawValue >= 0) ? PositiveInfinity : NegativeInfinity;
                }
                if (f2.RawValue == RawNegativeInfinity)
                {
                    if (f1.IsZero()) return new bigfloat(SignMask);
                    return ((long)f1.RawValue < 0) ? PositiveInfinity : NegativeInfinity;
                }
                return f2;
            }

            // (man1 << MantissaBits) / man2 — uses BigInteger for deterministic 105/53-bit division
            BigInteger dividend = new BigInteger(man1) << MantissaBits;
            BigInteger divisor = new BigInteger(man2);
            long man = (long)(dividend / divisor);
            ulong absMan = (ulong)Math.Abs(man);
            int rawExp = rawExp1 - rawExp2 + ExponentBias;
            ulong sign = (ulong)man & SignMask;

            // Ensure msb is at bit MantissaBits
            if ((absMan & (1UL << MantissaBits)) == 0)
            {
                absMan <<= 1;
                --rawExp;
            }

            if (rawExp >= 0x7FF)
                return new bigfloat(sign | RawPositiveInfinity);

            if (rawExp <= 0)
            {
                if (rawExp <= -52)
                    return new bigfloat(sign);
                absMan >>= -rawExp + 1;
                rawExp = 0;
            }

            ulong raw = sign | (ulong)(uint)rawExp << MantissaBits | (absMan & 0x000FFFFFFFFFFFFFUL);
            return new bigfloat(raw);
        }

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat operator %(bigfloat f1, bigfloat f2)
        {
            bigfloat q = f1 / f2;
            long truncated = (long)q;
            return f1 - f2 * (bigfloat)truncated;
        }

        #region Comparison

        public int CompareTo(bigfloat other)
        {
            if (IsNaN() && other.IsNaN()) return 0;

            ulong sign1 = RawValue >> 63;
            long val1 = (long)((RawValue ^ (sign1 & 0x7FFFFFFFFFFFFFFFUL)) - sign1);

            ulong sign2 = other.RawValue >> 63;
            long val2 = (long)((other.RawValue ^ (sign2 & 0x7FFFFFFFFFFFFFFFUL)) - sign2);
            return val1.CompareTo(val2);
        }

        public int CompareTo(object obj) => obj is bigfloat f ? CompareTo(f) : throw new ArgumentException("obj");

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(bigfloat f1, bigfloat f2)
        {
            if (f1.RawExponent != 0x7FF)
                return (f1.RawValue == f2.RawValue) || ((f1.RawValue & 0x7FFFFFFFFFFFFFFFUL) == 0 && (f2.RawValue & 0x7FFFFFFFFFFFFFFFUL) == 0);
            if (f1.RawMantissa == 0)
                return f1.RawValue == f2.RawValue;
            return false; // NaN != NaN
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(bigfloat f1, bigfloat f2) => !(f1 == f2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <(bigfloat f1, bigfloat f2) => !f1.IsNaN() && !f2.IsNaN() && f1.CompareTo(f2) < 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >(bigfloat f1, bigfloat f2) => !f1.IsNaN() && !f2.IsNaN() && f1.CompareTo(f2) > 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(bigfloat f1, bigfloat f2) => !f1.IsNaN() && !f2.IsNaN() && f1.CompareTo(f2) <= 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(bigfloat f1, bigfloat f2) => !f1.IsNaN() && !f2.IsNaN() && f1.CompareTo(f2) >= 0;

        #endregion

        #region Equality

        public override bool Equals(object obj) => obj is bigfloat other && Equals(other);

        public bool Equals(bigfloat other)
        {
            if (RawExponent != 0x7FF)
                return (RawValue == other.RawValue) || ((RawValue & 0x7FFFFFFFFFFFFFFFUL) == 0 && (other.RawValue & 0x7FFFFFFFFFFFFFFFUL) == 0);
            if (RawMantissa == 0)
                return RawValue == other.RawValue;
            return other.RawMantissa != 0; // NaNs equal for Equals
        }

        public override int GetHashCode()
        {
            if (RawValue == SignMask) return 0; // +0 equals -0
            if (!IsNaN()) return RawValue.GetHashCode();
            return unchecked((int)RawNaN);
        }

        #endregion

        #region Classification

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsInfinity() => (RawValue & 0x7FFFFFFFFFFFFFFFUL) == RawPositiveInfinity;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegativeInfinity() => RawValue == RawNegativeInfinity;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositiveInfinity() => RawValue == RawPositiveInfinity;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNaN() => RawExponent == 0x7FF && !IsInfinity();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsFinite() => RawExponent != 0x7FF;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => (RawValue & 0x7FFFFFFFFFFFFFFFUL) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositive() => (RawValue & SignMask) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegative() => (RawValue & SignMask) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Sign()
        {
            if (IsNaN() || IsZero()) return 0;
            return IsPositive() ? 1 : -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNaN(bigfloat f) => f.IsNaN();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsInfinity(bigfloat f) => f.IsInfinity();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsFinite(bigfloat f) => f.IsFinite();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsNormal(bigfloat f) => f.RawValue != 0;

        #endregion

        #region Math operations

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat Abs(bigfloat f)
        {
            if (f.RawExponent != 0x7FF || f.IsInfinity())
                return new bigfloat(f.RawValue & 0x7FFFFFFFFFFFFFFFUL);
            return f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat Max(bigfloat val1, bigfloat val2)
        {
            if (val1 > val2) return val1;
            if (val1.IsNaN()) return val1;
            return val2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bigfloat Min(bigfloat val1, bigfloat val2)
        {
            if (val1 < val2) return val1;
            if (val1.IsNaN()) return val1;
            return val2;
        }

        /// <summary>
        /// Deterministic square root using bit-by-bit restoring algorithm.
        /// Mirrors libm.sqrtf for sfloat — no platform-dependent Math.Sqrt call.
        /// </summary>
        public static bigfloat Sqrt(bigfloat x)
        {
            const ulong RawSignMask = 0x8000000000000000UL;
            const ulong RawExpMask = 0x7FF0000000000000UL;
            const int MantissaBits = 52;
            const int ExponentBias = 1023;

            // take care of Inf and NaN
            if ((x.RawValue & RawExpMask) == RawExpMask)
            {
                if (x.IsNaN() || x.IsNegativeInfinity())
                    return NaN;
                return PositiveInfinity;
            }

            // take care of zero and negative
            if ((long)x.RawValue <= 0)
            {
                if ((x.RawValue & ~RawSignMask) == 0)
                    return x; // sqrt(+-0) = +-0
                if ((long)x.RawValue < 0)
                    return NaN;
            }

            long ix = (long)x.RawValue;
            long m = ix >> MantissaBits;
            long i;

            // normalize subnormal x
            if (m == 0)
            {
                i = 0;
                while ((ix & 0x0010000000000000L) == 0)
                {
                    ix <<= 1;
                    i += 1;
                }

                m -= i - 1;
            }

            m -= ExponentBias; // unbias exponent
            ix = (ix & 0x000FFFFFFFFFFFFFL) | 0x0010000000000000L;
            if ((m & 1) == 1)
            {
                // odd m, double x to make it even
                ix += ix;
            }

            m >>= 1; // m = [m/2]

            // generate sqrt(x) bit by bit
            ix += ix;
            long q = 0;
            long s = 0;
            ulong r = 0x0020000000000000UL; // r = moving bit from right to left

            while (r != 0)
            {
                long t = s + (long)r;
                if (t <= ix)
                {
                    s = t + (long)r;
                    ix -= t;
                    q += (long)r;
                }

                ix += ix;
                r >>= 1;
            }

            // round to nearest even if remainder exists
            if (ix != 0)
            {
                q += q & 1;
            }

            ix = (q >> 1) + 0x3FE0000000000000L;
            ix += m << MantissaBits;
            return new bigfloat((ulong)ix);
        }

        #endregion

        #region Transcendental functions

        private static readonly bigfloat _piHalf = Pi * (bigfloat)0.5d;
        private static readonly bigfloat _piQuarter = Pi * (bigfloat)0.25d;
        private static readonly bigfloat _twoPi = Pi * (bigfloat)2d;
        private static readonly bigfloat _ln2 = (bigfloat)0.69314718055994530942d;
        private static readonly bigfloat _invLn2 = (bigfloat)1.44269504088896340736d;
        private static readonly bigfloat _sqrt3 = (bigfloat)1.73205080756887729353d;
        private static readonly bigfloat _tanPi12 = (bigfloat)0.26794919243112270647d;

        // Sin Taylor coefficients: sin(x) = x * P(x²)
        private static readonly bigfloat S1 = (bigfloat)(-1.0 / 6.0);
        private static readonly bigfloat S2 = (bigfloat)(1.0 / 120.0);
        private static readonly bigfloat S3 = (bigfloat)(-1.0 / 5040.0);
        private static readonly bigfloat S4 = (bigfloat)(1.0 / 362880.0);
        private static readonly bigfloat S5 = (bigfloat)(-1.0 / 39916800.0);
        private static readonly bigfloat S6 = (bigfloat)(1.0 / 6227020800.0);
        private static readonly bigfloat S7 = (bigfloat)(-1.0 / 1307674368000.0);
        private static readonly bigfloat S8 = (bigfloat)(1.0 / 355687428096000.0);
        private static readonly bigfloat S9 = (bigfloat)(-1.0 / 121645100408832000.0);

        // Cos Taylor coefficients: cos(x) = P(x²)
        private static readonly bigfloat C1 = (bigfloat)(-1.0 / 2.0);
        private static readonly bigfloat C2 = (bigfloat)(1.0 / 24.0);
        private static readonly bigfloat C3 = (bigfloat)(-1.0 / 720.0);
        private static readonly bigfloat C4 = (bigfloat)(1.0 / 40320.0);
        private static readonly bigfloat C5 = (bigfloat)(-1.0 / 3628800.0);
        private static readonly bigfloat C6 = (bigfloat)(1.0 / 479001600.0);
        private static readonly bigfloat C7 = (bigfloat)(-1.0 / 87178291200.0);
        private static readonly bigfloat C8 = (bigfloat)(1.0 / 20922789888000.0);
        private static readonly bigfloat C9 = (bigfloat)(-1.0 / 6402373705728000.0);

        // Atan Taylor coefficients: atan(x) = x * P(x²) for |x| ≤ tan(π/12)
        private static readonly bigfloat A1 = (bigfloat)(1.0 / 3.0);
        private static readonly bigfloat A2 = (bigfloat)(-1.0 / 5.0);
        private static readonly bigfloat A3 = (bigfloat)(1.0 / 7.0);
        private static readonly bigfloat A4 = (bigfloat)(-1.0 / 9.0);
        private static readonly bigfloat A5 = (bigfloat)(1.0 / 11.0);
        private static readonly bigfloat A6 = (bigfloat)(-1.0 / 13.0);
        private static readonly bigfloat A7 = (bigfloat)(1.0 / 15.0);
        private static readonly bigfloat A8 = (bigfloat)(-1.0 / 17.0);
        private static readonly bigfloat A9 = (bigfloat)(1.0 / 19.0);
        private static readonly bigfloat A10 = (bigfloat)(-1.0 / 21.0);

        /// <summary>Deterministic sine via range reduction and Taylor series.</summary>
        public static bigfloat Sin(bigfloat x)
        {
            if (x.IsNaN() || x.IsInfinity()) return NaN;
            if (x.IsZero()) return x;

            bool negate = x.IsNegative();
            if (negate) x = -x;

            // Range reduce to [0, 2PI)
            x = x - (bigfloat)(long)(x / _twoPi + (bigfloat)0.5d) * _twoPi;
            if (x.IsNegative()) x += _twoPi;

            // Reduce to [0, PI/2]
            if (x > Pi) { x -= Pi; negate = !negate; }
            if (x > _piHalf) x = Pi - x;

            // Reduce to [0, PI/4] for faster convergence
            bool useCos = x > _piQuarter;
            if (useCos) x = _piHalf - x;

            bigfloat x2 = x * x;
            bigfloat result = useCos
                ? One + x2 * (C1 + x2 * (C2 + x2 * (C3 + x2 * (C4 + x2 * (C5 + x2 * (C6 + x2 * (C7 + x2 * (C8 + x2 * C9))))))))
                : x * (One + x2 * (S1 + x2 * (S2 + x2 * (S3 + x2 * (S4 + x2 * (S5 + x2 * (S6 + x2 * (S7 + x2 * (S8 + x2 * S9)))))))));

            return negate ? -result : result;
        }

        /// <summary>Deterministic cosine: cos(x) = sin(x + π/2).</summary>
        public static bigfloat Cos(bigfloat x) => Sin(x + _piHalf);

        /// <summary>Deterministic tangent: tan(x) = sin(x) / cos(x).</summary>
        public static bigfloat Tan(bigfloat x)
        {
            bigfloat s = Sin(x);
            bigfloat c = Cos(x);
            if (c.IsZero()) return s.IsPositive() ? PositiveInfinity : NegativeInfinity;
            return s / c;
        }

        /// <summary>Deterministic arcsine via Newton iteration.</summary>
        public static bigfloat Asin(bigfloat x)
        {
            if (x.IsNaN()) return NaN;
            if (x > One || x < MinusOne) return NaN;
            if (x.IsZero()) return x;

            bool negate = x.IsNegative();
            if (negate) x = -x;

            // Initial guess good for full range
            bigfloat y = (x >= (bigfloat)0.5d)
                ? _piHalf - Sqrt(One - x) * (One + (One - x) * (bigfloat)(1.0 / 6.0))
                : x + x * x * x * (bigfloat)(1.0 / 6.0);

            // Newton: y = y - (sin(y) - x) / cos(y)
            // But cos(y) = sqrt(1 - sin²(y)), safer to use:
            // y = y + (x - sin(y)) / sqrt(1 - y²)
            for (int i = 0; i < 4; i++)
            {
                bigfloat sinY = Sin(y);
                bigfloat cosY = Cos(y);
                y = y + (x - sinY) / cosY;
            }

            return negate ? -y : y;
        }

        /// <summary>Deterministic arccosine: acos(x) = π/2 - asin(x).</summary>
        public static bigfloat Acos(bigfloat x) => _piHalf - Asin(x);

        /// <summary>Deterministic arctangent via range reduction and Taylor series.</summary>
        public static bigfloat Atan(bigfloat x)
        {
            if (x.IsNaN()) return NaN;
            if (x.IsZero()) return x;
            if (x.IsInfinity()) return x.IsPositive() ? _piHalf : -_piHalf;

            bool negate = x.IsNegative();
            if (negate) x = -x;

            bigfloat result;
            if (x > One)
            {
                // atan(x) = π/2 - atan(1/x) for x > 1
                result = _piHalf - Atan(One / x);
            }
            else if (x > _tanPi12)
            {
                // Reduce: if f > tan(π/12), use f = (f*√3 - 1)/(f + √3), add π/6
                x = (x * _sqrt3 - One) / (x + _sqrt3);
                bigfloat x2 = x * x;
                result = Pi * (bigfloat)(1.0 / 6.0) + x * (One + x2 * (A1 + x2 * (A2 + x2 * (A3 + x2 * (
                    A4 + x2 * (A5 + x2 * (A6 + x2 * (A7 + x2 * (A8 + x2 * (A9 + x2 * A10))))))))));
            }
            else
            {
                // Direct series for |x| ≤ tan(π/12) ≈ 0.268
                bigfloat x2 = x * x;
                result = x * (One + x2 * (A1 + x2 * (A2 + x2 * (A3 + x2 * (
                    A4 + x2 * (A5 + x2 * (A6 + x2 * (A7 + x2 * (A8 + x2 * (A9 + x2 * A10))))))))));
            }

            return negate ? -result : result;
        }

        /// <summary>Deterministic 2-argument arctangent.</summary>
        public static bigfloat Atan2(bigfloat y, bigfloat x)
        {
            if (y.IsNaN() || x.IsNaN()) return NaN;

            if (x.IsZero())
            {
                if (y.IsZero()) return y.IsNegative() ? -Pi : Zero;
                return y.IsPositive() ? _piHalf : -_piHalf;
            }

            if (x.IsPositive())
                return Atan(y / x);

            // x < 0
            if (y.IsPositive())
                return Atan(y / x) + Pi;
            if (y.IsNegative())
                return Atan(y / x) - Pi;
            return Pi; // y == 0, x < 0
        }

        /// <summary>Deterministic exponential via range reduction and Taylor series.</summary>
        public static bigfloat Exp(bigfloat power)
        {
            if (power.IsNaN()) return NaN;
            if (power.IsInfinity()) return power.IsPositive() ? PositiveInfinity : Zero;
            if (power.IsZero()) return One;

            // k = round(power / ln(2)), r = power - k*ln(2)
            long k = (long)(power * _invLn2 + (power.IsPositive() ? (bigfloat)0.5d : (bigfloat)(-0.5d)));
            bigfloat r = power - (bigfloat)k * _ln2;

            // Taylor series for exp(r) where |r| ≤ ln(2)/2 ≈ 0.347
            bigfloat term = One;
            bigfloat sum = One;
            for (int i = 1; i <= 18; i++)
            {
                term = term * r / (bigfloat)i;
                sum += term;
                if (Abs(term) < Epsilon) break;
            }

            // Multiply by 2^k via raw exponent construction
            long newExp = k + ExponentBias;
            if (newExp >= 0x7FF) return PositiveInfinity;
            if (newExp <= 0) return Zero;

            return sum * new bigfloat((ulong)newExp << MantissaBits);
        }

        /// <summary>Deterministic natural logarithm via range reduction and atanh-series.</summary>
        public static bigfloat Log(bigfloat f)
        {
            if (f.IsNaN()) return NaN;
            if (f.IsNegative()) return NaN;
            if (f.IsZero()) return NegativeInfinity;
            if (f.IsInfinity()) return PositiveInfinity;

            long exp = (long)((f.RawValue >> MantissaBits) & 0x7FF);

            if (exp == 0)
            {
                // Subnormal: normalize mantissa
                ulong man = f.RawValue & 0x000FFFFFFFFFFFFFUL;
                if (man == 0) return NegativeInfinity;
                int shift = clz(man) - 11;
                man = (man << shift) & 0x000FFFFFFFFFFFFFUL;
                exp = 1 - shift;
                f = new bigfloat(man | (ulong)ExponentBias << MantissaBits);
            }
            else
            {
                f = new bigfloat((f.RawValue & 0x000FFFFFFFFFFFFFUL) | (ulong)ExponentBias << MantissaBits);
            }

            long k = exp - ExponentBias;

            // log(f) = k*ln(2) + log(m) where m = f ∈ [1, 2)
            // atanh-based series: log(m) = 2 * atanh((m-1)/(m+1))
            bigfloat s = (f - One) / (f + One);
            bigfloat s2 = s * s;
            bigfloat term = s;
            bigfloat sum = s;
            for (int i = 3; i <= 31; i += 2)
            {
                term *= s2;
                sum += term / (bigfloat)i;
                if (Abs(term) < Epsilon) break;
            }

            return (bigfloat)k * _ln2 + (bigfloat)2d * sum;
        }

        /// <summary>Deterministic base-10 logarithm: log10(f) = log(f) / log(10).</summary>
        public static bigfloat Log10(bigfloat f) => Log(f) / Log((bigfloat)10d);

        /// <summary>Deterministic logarithm with custom base: log(f, p) = log(f) / log(p).</summary>
        public static bigfloat Log(bigfloat f, bigfloat p) => Log(f) / Log(p);

        /// <summary>Deterministic power: x^y = exp(y * log(x)).</summary>
        public static bigfloat Pow(bigfloat f, bigfloat p)
        {
            if (f.IsNaN() || p.IsNaN()) return NaN;
            if (p.IsZero()) return One;
            if (f.IsZero()) return p.IsPositive() ? Zero : PositiveInfinity;
            if (f.IsNegative()) return NaN; // No support for complex results
            return Exp(p * Log(f));
        }

        #endregion

        #region Formatting

        public string ToString(string format, IFormatProvider formatProvider) => ((double)this).ToString(format, formatProvider);
        public string ToString(string format) => ((double)this).ToString(format);
        public string ToString(IFormatProvider provider) => ((double)this).ToString(provider);
        public string ToStringInv() => ((double)this).ToString(CultureInfo.InvariantCulture);

        #endregion
    }
}
