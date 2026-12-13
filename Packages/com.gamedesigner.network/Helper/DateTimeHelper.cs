using System;
using System.Runtime.CompilerServices;

namespace Net.Helper
{
    /// <summary>
    /// 日期时间辅助类
    /// </summary>
    public class DateTimeHelper
    {
        /// <summary>
        /// 获取从当前时间到指定日期时间的总毫秒数
        /// </summary>
        /// <param name="day">相对当前时间的偏移天数</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从当前时间到目标时间的总毫秒数（向上取整）</returns>
        public static long GetNextTime(int day, int hour, int minute, int second)
        {
            return GetNextTime(DateTime.Now, day, hour, minute, second);
        }

        /// <summary>
        /// 获取从指定起始时间到目标日期时间的总毫秒数
        /// </summary>
        /// <param name="now">起始时间</param>
        /// <param name="day">相对起始时间的偏移天数</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从起始时间到目标时间的总毫秒数（向上取整）</returns>
        public static long GetNextTime(in DateTime now, int day, int hour, int minute, int second)
        {
            var dayTime = now.AddDays(day);
            dayTime = new DateTime(dayTime.Year, dayTime.Month, dayTime.Day, hour, minute, second);
            var time = (dayTime - now).TotalMilliseconds;
            var seconds = (long)Math.Ceiling(time);
            return seconds;
        }

        /// <summary>
        /// 获取从当前时间到指定目标时间的总毫秒数
        /// </summary>
        /// <param name="dateTime">目标时间</param>
        /// <returns>从当前时间到目标时间的总毫秒数（向上取整）</returns>
        public static long GetNextTime(in DateTime dateTime)
        {
            return GetNextTime(DateTime.Now, dateTime);
        }

        /// <summary>
        /// 获取从起始时间到结束时间的总毫秒数
        /// </summary>
        /// <param name="from">起始时间</param>
        /// <param name="to">结束时间</param>
        /// <returns>从起始时间到结束时间的总毫秒数（向上取整）</returns>
        public static long GetNextTime(in DateTime from, in DateTime to)
        {
            var time = (to - from).TotalMilliseconds;
            var seconds = (long)Math.Ceiling(time); // 使用int类型时，30天的倒计时可能溢出
            return seconds;
        }

        /// <summary>
        /// 获取从当前时间到下一个指定星期几的目标时间的总毫秒数
        /// </summary>
        /// <param name="day">目标星期几</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从当前时间到下一个目标星期几指定时间的总毫秒数（向上取整）</returns>
        public static long GetNextWeekday(DayOfWeek day, int hour, int minute, int second)
        {
            return GetNextWeekday(DateTime.Now, day, hour, minute, second);
        }

        /// <summary>
        /// 获取从指定起始时间到下一个指定星期几的目标时间的总毫秒数
        /// </summary>
        /// <param name="now">起始时间</param>
        /// <param name="day">目标星期几</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从起始时间到下一个目标星期几指定时间的总毫秒数（向上取整）</returns>
        public static long GetNextWeekday(in DateTime now, DayOfWeek day, int hour, int minute, int second)
        {
            var dayTime = GetNextWeekday(now, day);
            dayTime = new DateTime(dayTime.Year, dayTime.Month, dayTime.Day, hour, minute, second);
            var time = (dayTime - now).TotalMilliseconds;
            var seconds = (long)Math.Ceiling(time);
            return seconds;
        }

        /// <summary>
        /// 获取从指定起始时间之后的下一个目标星期几的日期
        /// </summary>
        /// <param name="startDate">起始日期</param>
        /// <param name="day">目标星期几</param>
        /// <returns>起始时间之后的下一个目标星期几的日期（如果起始日期的星期几与目标相同，则返回7天后的日期）</returns>
        private static DateTime GetNextWeekday(in DateTime startDate, DayOfWeek day)
        {
            int daysUntilNext = ((int)day - (int)startDate.DayOfWeek + 7) % 7;
            return startDate.AddDays(daysUntilNext);
        }

        /// <summary>
        /// 获取系统启动后经过的毫秒数
        /// 根据运行平台自动选择最佳实现方式
        /// </summary>
        /// <returns>系统启动后经过的毫秒数</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long GetTickCount64()
        {
#if CORE
            var tick = Environment.TickCount64;
#elif UNITY_STANDALONE || UNITY_ANDROID || UNITY_IOS || UNITY_WSA || UNITY_WEBGL
            // 在Unity平台下使用Environment.TickCount（在安卓平台下必须使用此方法，否则会报kernel32错误）
            var tick = (uint)Environment.TickCount;
#else
            var tick = Share.Win32KernelAPI.GetTickCount64();
#endif
            return tick;
        }

        /// <summary>
        /// 格式化DateTime时间为可读字符串
        /// 根据时间长度自动选择合适的格式：
        /// - 当小时数大于0时，显示"时:分:秒"
        /// - 当分钟数大于0时，显示"分:秒"
        /// - 否则只显示"秒"
        /// </summary>
        /// <param name="dateTime">要格式化的时间</param>
        /// <param name="ch">是否使用中文格式（true：中文单位，false：英文冒号分隔）</param>
        /// <returns>格式化后的时间字符串</returns>
        public static string FormatDateTime(in DateTime dateTime, bool ch = true)
        {
            if (dateTime.Hour > 0)
            {
                if (ch) return dateTime.ToString("H时m分s秒");
                return dateTime.ToString("H:mm:ss");
            }
            else if (dateTime.Minute > 0)
            {
                if (ch) return dateTime.ToString("m分s秒");
                return dateTime.ToString("mm:ss");
            }
            else
            {
                if (ch) return dateTime.ToString("s秒");
                return dateTime.ToString("ss");
            }
        }

        /// <summary>
        /// 格式化TimeSpan时间为可读字符串
        /// 根据时间长度自动选择合适的格式：
        /// - 当小时数大于0时，显示"时:分:秒"
        /// - 当分钟数大于0时，显示"分:秒"
        /// - 否则只显示"秒"
        /// </summary>
        /// <param name="timeSpan">要格式化的时间间隔</param>
        /// <param name="ch">是否使用中文格式（true：中文单位，false：英文冒号分隔）</param>
        /// <returns>格式化后的时间间隔字符串</returns>
        public static string FormatTimeSpan(in TimeSpan timeSpan, bool ch = true)
        {
            if (timeSpan.Hours > 0)
            {
                if (ch) return $"{timeSpan.Hours}时{timeSpan.Minutes}分{timeSpan.Seconds}秒";
                return $"{timeSpan.Hours}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
            }
            else if (timeSpan.Minutes > 0)
            {
                if (ch) return $"{timeSpan.Minutes}分{timeSpan.Seconds}秒";
                return $"{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
            }
            else
            {
                if (ch) return $"{timeSpan.Seconds}秒";
                return $"{timeSpan.Seconds}";
            }
        }

        /// <summary>
        /// 获取从当前时间到下一个月指定时间的总毫秒数
        /// </summary>
        /// <param name="dayOfMonth">目标日期（1-31），如果目标日期超过目标月份的天数，则取该月最后一天</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从当前时间到下一个月目标时间的总毫秒数（向上取整）</returns>
        /// <exception cref="ArgumentOutOfRangeException">当dayOfMonth参数不在1-31范围内时抛出</exception>
        public static long GetNextMonth(int dayOfMonth, int hour, int minute, int second)
        {
            return GetNextMonth(DateTime.Now, dayOfMonth, hour, minute, second);
        }

        /// <summary>
        /// 获取从指定起始时间到下一个月指定时间的总毫秒数
        /// </summary>
        /// <param name="startTime">起始时间</param>
        /// <param name="dayOfMonth">目标日期（1-31），如果目标日期超过目标月份的天数，则取该月最后一天</param>
        /// <param name="hour">目标时间的小时数（0-23）</param>
        /// <param name="minute">目标时间的分钟数（0-59）</param>
        /// <param name="second">目标时间的秒数（0-59）</param>
        /// <returns>从起始时间到下一个月目标时间的总毫秒数（向上取整）</returns>
        /// <exception cref="ArgumentOutOfRangeException">当dayOfMonth参数不在1-31范围内时抛出</exception>
        public static long GetNextMonth(in DateTime startTime, int dayOfMonth, int hour, int minute, int second)
        {
            if (dayOfMonth < 1 || dayOfMonth > 31)
                throw new ArgumentOutOfRangeException(nameof(dayOfMonth), "日期必须在1-31范围内");

            // 计算目标月份
            int targetYear = startTime.Year;
            int targetMonth = startTime.Month + 1;

            // 处理跨年
            if (targetMonth > 12)
            {
                targetMonth = 1;
                targetYear++;
            }

            // 获取目标月份的实际天数
            int daysInTargetMonth = DateTime.DaysInMonth(targetYear, targetMonth);

            // 如果指定日期超过目标月份的实际天数，则取该月最后一天
            int actualDay = Math.Min(dayOfMonth, daysInTargetMonth);

            // 创建目标时间
            var targetDateTime = new DateTime(targetYear, targetMonth, actualDay, hour, minute, second);

            // 如果目标时间已经过去（比如现在是本月最后一天，计算下个月的某一天，但该天可能已经过去），
            // 则跳到下下个月
            if (targetDateTime <= startTime)
            {
                targetMonth++;
                if (targetMonth > 12)
                {
                    targetMonth = 1;
                    targetYear++;
                }

                daysInTargetMonth = DateTime.DaysInMonth(targetYear, targetMonth);
                actualDay = Math.Min(dayOfMonth, daysInTargetMonth);
                targetDateTime = new DateTime(targetYear, targetMonth, actualDay, hour, minute, second);
            }

            var time = (targetDateTime - startTime).TotalMilliseconds;
            var milliseconds = (long)Math.Ceiling(time);
            return milliseconds;
        }
    }
}