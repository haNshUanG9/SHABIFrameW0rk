using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Common
{
    public class NetTool
    {
        /// <summary>
        /// 获取本机IP
        /// </summary>
        public static string GetSingleLocalIP
        {
            get
            {
                string hostName = Dns.GetHostName();   //获取本机名
                IPHostEntry localhost = Dns.GetHostEntry(hostName);
                for (int i = 0; i < localhost.AddressList.Length; i++)
                {
                    if (localhost.AddressList[i].AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        return localhost.AddressList[i].ToString();
                }
                return "";
            }
        }
        /// <summary>
        /// 获取所有本机ip
        /// </summary>
        /// <returns></returns>
        public static string[] GetAllLocalIP()
        {
            try
            {
                List<string> ipv4List = new List<string>();

                string HostName = Dns.GetHostName(); //得到主机名
                IPHostEntry IpEntry = Dns.GetHostEntry(HostName);
                for (int i = 0; i < IpEntry.AddressList.Length; i++)
                {
                    //从IP地址列表中筛选出IPv4类型的IP地址
                    //AddressFamily.InterNetwork表示此IP为IPv4,
                    //AddressFamily.InterNetworkV6表示此地址为IPv6类型
                    if (IpEntry.AddressList[i].AddressFamily == AddressFamily.InterNetwork)
                    {
                        ipv4List.Add(IpEntry.AddressList[i].ToString());
                    }
                }

                //string wlanIP = GetIPFromHtml();
                //if (!string.IsNullOrEmpty(wlanIP))
                //    ipv4List.Add(wlanIP);

                return ipv4List.ToArray();
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        /// <summary>
        /// 获取本机所有IPAddress
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public static IPAddress[] GetAllIpAddress(string name)
        {
            IPHostEntry host = Dns.GetHostEntry(name);
            return host.AddressList;
        }
        /// <summary>
        /// 从html中通过正则找到外网ip信息(只支持ipv4地址)
        /// </summary>
        private static string GetIPFromHtml()
        {
            string pageHtml = string.Empty;
            string ip = string.Empty;
            try
            {
                using (WebClient MyWebClient = new WebClient())
                {
                    Encoding encode = Encoding.GetEncoding("utf-8");
                    MyWebClient.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; WOW64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/68.0.3440.84 Safari/537.36");
                    MyWebClient.Credentials = CredentialCache.DefaultCredentials;//获取或设置用于向Internet资源的请求进行身份验证的网络凭据
                    Byte[] pageData = MyWebClient.DownloadData("https://www.ip.cn"); //从指定网站下载数据
                    pageHtml = encode.GetString(pageData);

                    //验证ipv4地址
                    string reg = @"(?:(?:(25[0-5])|(2[0-4]\d)|((1\d{2})|([1-9]?\d)))\.){3}(?:(25[0-5])|(2[0-4]\d)|((1\d{2})|([1-9]?\d)))";
                    Match m = Regex.Match(pageHtml, reg);
                    if (m.Success)
                    {
                        ip = m.Value;
                    }
                }
            }
            catch (Exception e)
            {
                ip = string.Empty;
            }

            return ip;
        }
    }
}