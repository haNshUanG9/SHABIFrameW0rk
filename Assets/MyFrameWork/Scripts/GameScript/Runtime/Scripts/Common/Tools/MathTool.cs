using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Common
{
    /// <summary>
    /// 数学工具类
    /// </summary>
    static public class MathTool
    {
        /// <summary>
        /// 交换两个数据
        /// </summary>
        /// <typeparam name="T">交换的数据类型</typeparam>
        /// <param name="x">第一个数据</param>
        /// <param name="y">第二个数据</param>
        static public void Swap<T>(ref T x, ref T y)
        {
            T temp;
            temp = x;
            x = y;
            y = temp;
        }
    }

    /// <summary>
    /// 双Vector3
    /// 可用于前后两帧数据操作，或两点比较计算
    /// </summary>
    public struct DoubleVector3
    {
        /// <summary>
        /// 第一个Vector3
        /// </summary>
        public Vector3 First;
        /// <summary>
        /// 第二个Vector3
        /// </summary>
        public Vector3 Second;
    }
    /// <summary>
    /// 双Vector2
    /// 可用于前后两帧数据操作，或两点比较计算
    /// </summary>
    public struct DoubleVector2
    {
        /// <summary>
        /// 第一个Vector2
        /// </summary>
        public Vector2 First;
        /// <summary>
        /// 第二个Vector2
        /// </summary>
        public Vector2 Second;

        /// <summary>
        /// 差（Second - First）
        /// </summary>
        /// <returns></returns>
        public Vector2 Difference()
        {
            return Second - First;
        }

        /// <summary>
        /// 模长最大
        /// </summary>
        public Vector2 Max()
        {
            return (First.x * First.x + First.y * First.y > Second.x * Second.x + Second.y * Second.y) ? First : Second;
        }

        /// <summary>
        /// 模长最小
        /// </summary>
        public Vector2 Min()
        {
            return (First.x * First.x + First.y * First.y < Second.x * Second.x + Second.y * Second.y) ? First : Second;
        }

        /// <summary>
        /// 整理两Vector2数据
        /// <para>mode1:fx&lt;=sx fy&lt;=sy</para>
        /// <para>2:fx&lt;=sx fy&gt;=sy</para>
        /// <para>3:fx&gt;=sx fy&lt;=sy</para>
        /// <para>4:fx&gt;=sx fy&gt;=sy</para>
        /// </summary>
        /// <param name="mode">整理模式</param>
        public void ApplyOrder(int mode=1)
        {
            switch (mode)
            {
                case 1:
                    {
                        if (First.x > Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y > Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 2:
                    {
                        if (First.x > Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y < Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 3:
                    {
                        if (First.x < Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y > Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 4:
                    {
                        if (First.x < Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y < Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                default:break;
            }
        }
        
        /// <summary>
        /// 模长最大
        /// </summary>
        static public Vector2 Max(Vector2 First, Vector2 Second)
        {
            return (First.x* First.x+ First.y* First.y> Second.x * Second.x + Second.y * Second.y)?First: Second;
        }

        /// <summary>
        /// 模长最小
        /// </summary>
        static public Vector2 Min(Vector2 First, Vector2 Second)
        {
            return (First.x * First.x + First.y * First.y < Second.x * Second.x + Second.y * Second.y) ? First : Second;
        }
        /// <summary>
        /// 整理两Vector2数据
        /// <para>mode1:fx&lt;=sx fy&lt;=sy</para>
        /// <para>2:fx&lt;=sx fy&gt;=sy</para>
        /// <para>3:fx&gt;=sx fy&lt;=sy</para>
        /// <para>4:fx&gt;=sx fy&gt;=sy</para>
        /// </summary>
        /// <param name="mode">整理模式</param>
        static public void ApplyOrder(ref Vector2 First, ref Vector2 Second,int mode = 1)
        {
            switch (mode)
            {
                case 1:
                    {
                        if (First.x > Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y > Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 2:
                    {
                        if (First.x > Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y < Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 3:
                    {
                        if (First.x < Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y > Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                case 4:
                    {
                        if (First.x < Second.x)
                            MathTool.Swap<float>(ref First.x, ref Second.x);
                        if (First.y < Second.y)
                            MathTool.Swap<float>(ref First.y, ref Second.y);
                        break;
                    }
                default: break;
            }
        }
    }
}
