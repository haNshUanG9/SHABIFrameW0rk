using System;
using System.Globalization;
using System.Runtime.CompilerServices;
#if ENABLE_SFLOAT
using SoftFloat;
using TFloat = SoftFloat.sfloat;
#else
using TFloat = System.Single;
#endif

namespace Net
{
    [Serializable]
    public struct Color : IEquatable<Color>, IFormattable
    {
        // Instance Fields
        public TFloat r;
        public TFloat g;
        public TFloat b;
        public TFloat a;

        // Instance Properties
        public TFloat grayscale => 0.299f * r + 0.587f * g + 0.114f * b;

        public TFloat this[int index]
        {
            get => index switch
            {
                0 => r,
                1 => g,
                2 => b,
                3 => a,
                _ => throw new IndexOutOfRangeException("Invalid Color index(" + index + ")!"),
            };
            set
            {
                switch (index)
                {
                    case 0: r = value; break;
                    case 1: g = value; break;
                    case 2: b = value; break;
                    case 3: a = value; break;
                    default: throw new IndexOutOfRangeException("Invalid Color index(" + index + ")!");
                }
            }
        }

        // Static Properties
        public static Color gray => gray5;
        public static Color grey => gray5;
        public static Color aliceBlue => new Color(0.9411765f, 0.9725491f, 1f, 1f);
        public static Color antiqueWhite => new Color(0.9803922f, 0.9215687f, 0.8431373f, 1f);
        public static Color aquamarine => new Color(0.4980392f, 1f, 0.8313726f, 1f);
        public static Color azure => new Color(0.9411765f, 1f, 1f, 1f);
        public static Color beige => new Color(0.9607844f, 0.9607844f, 0.8627452f, 1f);
        public static Color bisque => new Color(1f, 0.8941177f, 0.7686275f, 1f);
        public static Color black => new Color(0f, 0f, 0f, 1f);
        public static Color blanchedAlmond => new Color(1f, 0.9215687f, 41f / 51f, 1f);
        public static Color blue => new Color(0f, 0f, 1f, 1f);
        public static Color blueViolet => new Color(46f / 85f, 0.1686275f, 0.8862746f, 1f);
        public static Color brown => new Color(0.6470588f, 0.1647059f, 0.1647059f, 1f);
        public static Color burlywood => new Color(0.8705883f, 0.7215686f, 0.5294118f, 1f);
        public static Color cadetBlue => new Color(0.372549f, 0.6196079f, 32f / 51f, 1f);
        public static Color chartreuse => new Color(0.4980392f, 1f, 0f, 1f);
        public static Color chocolate => new Color(0.8235295f, 0.4117647f, 0.1176471f, 1f);
        public static Color clear => new Color(0f, 0f, 0f, 0f);
        public static Color coral => new Color(1f, 0.4980392f, 16f / 51f, 1f);
        public static Color cornflowerBlue => new Color(0.3921569f, 0.5843138f, 0.9294118f, 1f);
        public static Color cornsilk => new Color(1f, 0.9725491f, 0.8627452f, 1f);
        public static Color crimson => new Color(0.8627452f, 0.07843138f, 0.2352941f, 1f);
        public static Color cyan => new Color(0f, 1f, 1f, 1f);
        public static Color darkBlue => new Color(0f, 0f, 0.5450981f, 1f);
        public static Color darkCyan => new Color(0f, 0.5450981f, 0.5450981f, 1f);
        public static Color darkGoldenRod => new Color(0.7215686f, 0.5254902f, 0.04313726f, 1f);
        public static Color darkGray => new Color(0.6627451f, 0.6627451f, 0.6627451f, 1f);
        public static Color darkGreen => new Color(0f, 0.3921569f, 0f, 1f);
        public static Color darkKhaki => new Color(63f / 85f, 61f / 85f, 0.4196079f, 1f);
        public static Color darkMagenta => new Color(0.5450981f, 0f, 0.5450981f, 1f);
        public static Color darkOliveGreen => new Color(0.3333333f, 0.4196079f, 0.1843137f, 1f);
        public static Color darkOrange => new Color(1f, 0.5490196f, 0f, 1f);
        public static Color darkOrchid => new Color(0.6f, 0.1960784f, 0.8000001f, 1f);
        public static Color darkRed => new Color(0.5450981f, 0f, 0f, 1f);
        public static Color darkSalmon => new Color(0.9137256f, 0.5882353f, 0.4784314f, 1f);
        public static Color darkSeaGreen => new Color(0.5607843f, 0.7372549f, 0.5607843f, 1f);
        public static Color darkSlateBlue => new Color(0.282353f, 0.2392157f, 0.5450981f, 1f);
        public static Color darkSlateGray => new Color(0.1843137f, 0.3098039f, 0.3098039f, 1f);
        public static Color darkTurquoise => new Color(0f, 0.8078432f, 0.8196079f, 1f);
        public static Color darkViolet => new Color(0.5803922f, 0f, 0.8274511f, 1f);
        public static Color deepPink => new Color(1f, 0.07843138f, 49f / 85f, 1f);
        public static Color deepSkyBlue => new Color(0f, 0.7490196f, 1f, 1f);
        public static Color dimGray => new Color(0.4117647f, 0.4117647f, 0.4117647f, 1f);
        public static Color dodgerBlue => new Color(0.1176471f, 48f / 85f, 1f, 1f);
        public static Color firebrick => new Color(0.6980392f, 0.1333333f, 0.1333333f, 1f);
        public static Color floralWhite => new Color(1f, 0.9803922f, 0.9411765f, 1f);
        public static Color forestGreen => new Color(0.1333333f, 0.5450981f, 0.1333333f, 1f);
        public static Color gainsboro => new Color(0.8627452f, 0.8627452f, 0.8627452f, 1f);
        public static Color ghostWhite => new Color(0.9725491f, 0.9725491f, 1f, 1f);
        public static Color gold => new Color(1f, 0.8431373f, 0f, 1f);
        public static Color goldenRod => new Color(0.854902f, 0.6470588f, 0.1254902f, 1f);
        public static Color gray1 => new Color(0.1f, 0.1f, 0.1f, 1f);
        public static Color gray2 => new Color(0.2f, 0.2f, 0.2f, 1f);
        public static Color gray3 => new Color(0.3f, 0.3f, 0.3f, 1f);
        public static Color gray4 => new Color(0.4f, 0.4f, 0.4f, 1f);
        public static Color gray5 => new Color(0.5f, 0.5f, 0.5f, 1f);
        public static Color gray6 => new Color(0.6f, 0.6f, 0.6f, 1f);
        public static Color gray7 => new Color(0.7f, 0.7f, 0.7f, 1f);
        public static Color gray8 => new Color(0.8f, 0.8f, 0.8f, 1f);
        public static Color gray9 => new Color(0.9f, 0.9f, 0.9f, 1f);
        public static Color green => new Color(0f, 1f, 0f, 1f);
        public static Color greenYellow => new Color(0.6784314f, 1f, 0.1843137f, 1f);
        public static Color honeydew => new Color(0.9411765f, 1f, 0.9411765f, 1f);
        public static Color hotPink => new Color(1f, 0.4117647f, 0.7058824f, 1f);
        public static Color indianRed => new Color(41f / 51f, 0.3607843f, 0.3607843f, 1f);
        public static Color indigo => new Color(0.2941177f, 0f, 0.509804f, 1f);
        public static Color ivory => new Color(1f, 1f, 0.9411765f, 1f);
        public static Color khaki => new Color(0.9411765f, 46f / 51f, 0.5490196f, 1f);
        public static Color lavender => new Color(46f / 51f, 46f / 51f, 0.9803922f, 1f);
        public static Color lavenderBlush => new Color(1f, 0.9411765f, 0.9607844f, 1f);
        public static Color lawnGreen => new Color(0.4862745f, 0.9882354f, 0f, 1f);
        public static Color lemonChiffon => new Color(1f, 0.9803922f, 41f / 51f, 1f);
        public static Color lightBlue => new Color(0.6784314f, 0.8470589f, 46f / 51f, 1f);
        public static Color lightCoral => new Color(0.9411765f, 0.5019608f, 0.5019608f, 1f);
        public static Color lightCyan => new Color(0.8784314f, 1f, 1f, 1f);
        public static Color lightGoldenRod => new Color(0.9333334f, 13f / 15f, 0.509804f, 1f);
        public static Color lightGoldenRodYellow => new Color(0.9803922f, 0.9803922f, 0.8235295f, 1f);
        public static Color lightGray => new Color(0.8274511f, 0.8274511f, 0.8274511f, 1f);
        public static Color lightGreen => new Color(48f / 85f, 0.9333334f, 48f / 85f, 1f);
        public static Color lightPink => new Color(1f, 0.7137255f, 0.7568628f, 1f);
        public static Color lightSalmon => new Color(1f, 32f / 51f, 0.4784314f, 1f);
        public static Color lightSeaGreen => new Color(0.1254902f, 0.6980392f, 2f / 3f, 1f);
        public static Color lightSkyBlue => new Color(0.5294118f, 0.8078432f, 0.9803922f, 1f);
        public static Color lightSlateBlue => new Color(44f / 85f, 0.4392157f, 1f, 1f);
        public static Color lightSlateGray => new Color(0.4666667f, 0.5333334f, 0.6f, 1f);
        public static Color lightSteelBlue => new Color(0.6901961f, 0.7686275f, 0.8705883f, 1f);
        public static Color lightYellow => new Color(1f, 1f, 0.8784314f, 1f);
        public static Color limeGreen => new Color(0.1960784f, 41f / 51f, 0.1960784f, 1f);
        public static Color linen => new Color(0.9803922f, 0.9411765f, 46f / 51f, 1f);
        public static Color magenta => new Color(1f, 0f, 1f, 1f);
        public static Color maroon => new Color(0.6901961f, 16f / 85f, 32f / 85f, 1f);
        public static Color mediumAquamarine => new Color(0.4f, 41f / 51f, 2f / 3f, 1f);
        public static Color mediumBlue => new Color(0f, 0f, 41f / 51f, 1f);
        public static Color mediumOrchid => new Color(62f / 85f, 0.3333333f, 0.8274511f, 1f);
        public static Color mediumPurple => new Color(49f / 85f, 0.4392157f, 0.8588236f, 1f);
        public static Color mediumSeaGreen => new Color(0.2352941f, 0.7019608f, 0.4431373f, 1f);
        public static Color mediumSlateBlue => new Color(0.482353f, 0.4078432f, 0.9333334f, 1f);
        public static Color mediumSpringGreen => new Color(0f, 0.9803922f, 0.6039216f, 1f);
        public static Color mediumTurquoise => new Color(0.282353f, 0.8196079f, 0.8000001f, 1f);
        public static Color mediumVioletRed => new Color(0.7803922f, 7f / 85f, 0.5215687f, 1f);
        public static Color midnightBlue => new Color(5f / 51f, 5f / 51f, 0.4392157f, 1f);
        public static Color mintCream => new Color(0.9607844f, 1f, 0.9803922f, 1f);
        public static Color mistyRose => new Color(1f, 0.8941177f, 0.882353f, 1f);
        public static Color moccasin => new Color(1f, 0.8941177f, 0.7098039f, 1f);
        public static Color navajoWhite => new Color(1f, 0.8705883f, 0.6784314f, 1f);
        public static Color navyBlue => new Color(0f, 0f, 0.5019608f, 1f);
        public static Color oldLace => new Color(0.9921569f, 0.9607844f, 46f / 51f, 1f);
        public static Color olive => new Color(0.5019608f, 0.5019608f, 0f, 1f);
        public static Color oliveDrab => new Color(0.4196079f, 0.5568628f, 0.1372549f, 1f);
        public static Color orange => new Color(1f, 0.6470588f, 0f, 1f);
        public static Color orangeRed => new Color(1f, 0.2705882f, 0f, 1f);
        public static Color orchid => new Color(0.854902f, 0.4392157f, 0.8392158f, 1f);
        public static Color paleGoldenRod => new Color(0.9333334f, 0.909804f, 2f / 3f, 1f);
        public static Color paleGreen => new Color(0.5960785f, 0.9843138f, 0.5960785f, 1f);
        public static Color paleTurquoise => new Color(35f / 51f, 0.9333334f, 0.9333334f, 1f);
        public static Color paleVioletRed => new Color(0.8588236f, 0.4392157f, 49f / 85f, 1f);
        public static Color papayaWhip => new Color(1f, 0.937255f, 0.8352942f, 1f);
        public static Color peachPuff => new Color(1f, 0.854902f, 37f / 51f, 1f);
        public static Color peru => new Color(41f / 51f, 0.5215687f, 0.2470588f, 1f);
        public static Color pink => new Color(1f, 0.7529413f, 0.7960785f, 1f);
        public static Color plum => new Color(13f / 15f, 32f / 51f, 13f / 15f, 1f);
        public static Color powderBlue => new Color(0.6901961f, 0.8784314f, 46f / 51f, 1f);
        public static Color purple => new Color(32f / 51f, 0.1254902f, 0.9411765f, 1f);
        public static Color rebeccaPurple => new Color(0.4f, 0.2f, 0.6f, 1f);
        public static Color red => new Color(1f, 0f, 0f, 1f);
        public static Color rosyBrown => new Color(0.7372549f, 0.5607843f, 0.5607843f, 1f);
        public static Color royalBlue => new Color(0.254902f, 0.4117647f, 0.882353f, 1f);
        public static Color saddleBrown => new Color(0.5450981f, 0.2705882f, 0.07450981f, 1f);
        public static Color salmon => new Color(0.9803922f, 0.5019608f, 0.4470589f, 1f);
        public static Color sandyBrown => new Color(0.9568628f, 0.6431373f, 32f / 85f, 1f);
        public static Color seaGreen => new Color(0.1803922f, 0.5450981f, 0.3411765f, 1f);
        public static Color seashell => new Color(1f, 0.9607844f, 0.9333334f, 1f);
        public static Color sienna => new Color(32f / 51f, 0.3215686f, 0.1764706f, 1f);
        public static Color silver => new Color(0.7529413f, 0.7529413f, 0.7529413f, 1f);
        public static Color skyBlue => new Color(0.5294118f, 0.8078432f, 0.9215687f, 1f);
        public static Color slateBlue => new Color(0.4156863f, 0.3529412f, 41f / 51f, 1f);
        public static Color slateGray => new Color(0.4392157f, 0.5019608f, 48f / 85f, 1f);
        public static Color snow => new Color(1f, 0.9803922f, 0.9803922f, 1f);
        public static Color softRed => new Color(0.8627452f, 0.1921569f, 0.1960784f, 1f);
        public static Color softBlue => new Color(16f / 85f, 0.682353f, 0.7490196f, 1f);
        public static Color softGreen => new Color(0.5490196f, 0.7882354f, 0.1411765f, 1f);
        public static Color softYellow => new Color(1f, 0.9333334f, 0.5490196f, 1f);
        public static Color springGreen => new Color(0f, 1f, 0.4980392f, 1f);
        public static Color steelBlue => new Color(0.2745098f, 0.509804f, 0.7058824f, 1f);
        public static Color tan => new Color(0.8235295f, 0.7058824f, 0.5490196f, 1f);
        public static Color teal => new Color(0f, 0.5019608f, 0.5019608f, 1f);
        public static Color thistle => new Color(0.8470589f, 0.7490196f, 0.8470589f, 1f);
        public static Color tomato => new Color(1f, 33f / 85f, 0.2784314f, 1f);
        public static Color turquoise => new Color(0.2509804f, 0.8784314f, 0.8156863f, 1f);
        public static Color violet => new Color(0.9333334f, 0.509804f, 0.9333334f, 1f);
        public static Color violetRed => new Color(0.8156863f, 0.1254902f, 48f / 85f, 1f);
        public static Color wheat => new Color(0.9607844f, 0.8705883f, 0.7019608f, 1f);
        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color whiteSmoke => new Color(0.9607844f, 0.9607844f, 0.9607844f, 1f);
        public static Color yellow => new Color(1f, 47f / 51f, 0.015686275f, 1f);
        public static Color yellowGreen => new Color(0.6039216f, 41f / 51f, 0.1960784f, 1f);
        public static Color yellowNice => new Color(1f, 47f / 51f, 0.015686275f, 1f);

        // Instance Methods
        public Color(TFloat r, TFloat g, TFloat b, TFloat a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public Color(TFloat r, TFloat g, TFloat b) : this(r, g, b, 1f) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToString(string format) => ToString(format, null);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToString(string format, IFormatProvider formatProvider)
        {
            if (string.IsNullOrEmpty(format)) format = "F3";
            formatProvider ??= CultureInfo.InvariantCulture.NumberFormat;
            return $"RGBA({r.ToString(format, formatProvider)}, {g.ToString(format, formatProvider)}, {b.ToString(format, formatProvider)}, {a.ToString(format, formatProvider)})";
        }

        public bool Equals(Color other) => r.Equals(other.r) && g.Equals(other.g) && b.Equals(other.b) && a.Equals(other.a);

        // Static Methods
        public static Color Lerp(Color a, Color b, TFloat t)
        {
            t = Mathf.Clamp01(t);
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }

        public static Color LerpUnclamped(Color a, Color b, TFloat t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);

        public static void RGBToHSV(Color rgbColor, out TFloat H, out TFloat S, out TFloat V)
        {
            if (rgbColor.b > rgbColor.g && rgbColor.b > rgbColor.r)
                RGBToHSVHelper(4f, rgbColor.b, rgbColor.r, rgbColor.g, out H, out S, out V);
            else if (rgbColor.g > rgbColor.r)
                RGBToHSVHelper(2f, rgbColor.g, rgbColor.b, rgbColor.r, out H, out S, out V);
            else
                RGBToHSVHelper(0f, rgbColor.r, rgbColor.g, rgbColor.b, out H, out S, out V);
        }

        private static void RGBToHSVHelper(TFloat offset, TFloat dominantcolor, TFloat colorone, TFloat colortwo, out TFloat H, out TFloat S, out TFloat V)
        {
            V = dominantcolor;
            if (V != 0f)
            {
                TFloat num = (colorone > colortwo) ? colorone : colortwo;
                TFloat num2 = V - num;
                if (num2 != 0f)
                {
                    S = num2 / V;
                    H = offset + (colorone - colortwo) / num2;
                }
                else
                {
                    S = 0f;
                    H = offset + (colorone - colortwo);
                }
                H /= 6f;
                if (H < 0f) H += 1f;
            }
            else
            {
                S = 0f;
                H = 0f;
            }
        }

        public static Color HSVToRGB(TFloat H, TFloat S, TFloat V) => HSVToRGB(H, S, V, hdr: true);

        public static Color HSVToRGB(TFloat H, TFloat S, TFloat V, bool hdr)
        {
            Color result = white;
            if (S == 0f)
            {
                result.r = V;
                result.g = V;
                result.b = V;
            }
            else if (V == 0f)
            {
                result.r = 0f;
                result.g = 0f;
                result.b = 0f;
            }
            else
            {
                result.r = 0f;
                result.g = 0f;
                result.b = 0f;
                TFloat num = H * 6f;
                int num2 = (int)Mathf.Floor(num);
                TFloat num3 = num - (TFloat)num2;
                TFloat num4 = V * (1f - S);
                TFloat num5 = V * (1f - S * num3);
                TFloat num6 = V * (1f - S * (1f - num3));
                switch (num2)
                {
                    case 0: result.r = V; result.g = num6; result.b = num4; break;
                    case 1: result.r = num5; result.g = V; result.b = num4; break;
                    case 2: result.r = num4; result.g = V; result.b = num6; break;
                    case 3: result.r = num4; result.g = num5; result.b = V; break;
                    case 4: result.r = num6; result.g = num4; result.b = V; break;
                    case 5: result.r = V; result.g = num4; result.b = num5; break;
                    case 6: result.r = V; result.g = num6; result.b = num4; break;
                    case -1: result.r = V; result.g = num4; result.b = num5; break;
                }
                if (!hdr)
                {
                    result.r = Mathf.Clamp(result.r, 0f, 1f);
                    result.g = Mathf.Clamp(result.g, 0f, 1f);
                    result.b = Mathf.Clamp(result.b, 0f, 1f);
                }
            }
            return result;
        }

        // Override Methods
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override string ToString() => ToString(null, null);

        public override int GetHashCode() => ((Vector4)this).GetHashCode();

        public override bool Equals(object other) => (other is Color other2) && Equals(other2);

        // Operators
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color operator -(Color a, Color b) => new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static Color operator *(Color a, TFloat b) => new Color(a.r * b, a.g * b, a.b * b, a.a * b);
        public static Color operator *(TFloat b, Color a) => new Color(a.r * b, a.g * b, a.b * b, a.a * b);
        public static Color operator /(Color a, TFloat b) => new Color(a.r / b, a.g / b, a.b / b, a.a / b);
        public static bool operator ==(Color lhs, Color rhs) => (Vector4)lhs == (Vector4)rhs;
        public static bool operator !=(Color lhs, Color rhs) => !(lhs == rhs);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w);
#if UNITY_5_3_OR_NEWER // Unity 侧互操作，服务端不编译
        public static implicit operator UnityEngine.Vector4(Color c) => new UnityEngine.Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(UnityEngine.Vector4 v) => new Color(v.x, v.y, v.z, v.w);
        public static implicit operator UnityEngine.Color(Color c) => new UnityEngine.Color(c.r, c.g, c.b, c.a);
        public static implicit operator Color(UnityEngine.Color c) => new Color(c.r, c.g, c.b, c.a);
        public static implicit operator Color32(Color c) => new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        public static implicit operator UnityEngine.Color32(Color c) => new UnityEngine.Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255));
        public static implicit operator Color(UnityEngine.Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
#endif
    }
}