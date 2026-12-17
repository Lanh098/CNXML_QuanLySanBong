using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.Business
{
    public class RssFetchResult
    {
        public List<RssTinTuc> Items { get; set; } = new List<RssTinTuc>();
        public string RawXml { get; set; } = "";
        public string ChannelTitle { get; set; } = "";
    }

    public class RssFootballService
    {
        public string DefaultFeedUrl =>
            ConfigurationManager.AppSettings["RssFeedUrl"] ?? "https://vnexpress.net/rss/the-thao.rss";

        public static bool IsSafeHttpUrl(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        public RssFetchResult DocTinRssThucTe(string rssUrl = null, int maxItems = 15)
        {
            string url = string.IsNullOrWhiteSpace(rssUrl) ? DefaultFeedUrl : rssUrl.Trim();
            if (!IsSafeHttpUrl(url))
                throw new ArgumentException("Địa chỉ RSS phải là liên kết HTTP hoặc HTTPS hợp lệ.");

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            string xmlContent;
            using (var wc = new TimeoutWebClient(15000) { Encoding = Encoding.UTF8 })
            {
                wc.Headers.Add("User-Agent", "QuanLySanBong-WPF-XML/2.0");
                xmlContent = wc.DownloadString(url);
            }

            XDocument doc = XDocument.Parse(xmlContent);
            string channelTitle = (string)doc.Descendants("channel").FirstOrDefault()?.Element("title") ?? "RSS Thể thao";

            var items = doc.Descendants("item")
                .Take(maxItems)
                .Select(item => new RssTinTuc
                {
                    TieuDe = (string)item.Element("title") ?? "",
                    MoTa = StripHtml((string)item.Element("description") ?? ""),
                    NgayDang = (string)item.Element("pubDate") ?? "",
                    DuongDan = (string)item.Element("link") ?? ""
                })
                .ToList();

            return new RssFetchResult
            {
                Items = items,
                ChannelTitle = channelTitle,
                RawXml = doc.ToString()
            };
        }

        private static string StripHtml(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string decoded = WebUtility.HtmlDecode(raw);
            string plain = Regex.Replace(decoded, "<.*?>", " ", RegexOptions.Singleline);
            return Regex.Replace(plain, @"\s+", " ").Trim();
        }

        private sealed class TimeoutWebClient : WebClient
        {
            private readonly int _timeoutMs;
            public TimeoutWebClient(int timeoutMs) { _timeoutMs = timeoutMs; }

            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest req = base.GetWebRequest(address);
                if (req != null) req.Timeout = _timeoutMs;
                return req;
            }
        }
    }
}
