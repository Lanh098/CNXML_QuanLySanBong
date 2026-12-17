using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class RssFeedItem
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string PubDate { get; set; }
        public string Link { get; set; }
        public bool HasCData { get; set; }
        public string CDataBadge => HasCData ? "CDATA" : "Text";
    }

    public class RssFeedResult
    {
        public string ChannelTitle { get; set; }
        public string ChannelDescription { get; set; }
        public string ChannelLink { get; set; }
        public string SourceUrl { get; set; }
        public bool IsOfflineFallback { get; set; }
        public string StatusMessage { get; set; }
        public string RawXml { get; set; }
        public List<RssFeedItem> Items { get; } = new List<RssFeedItem>();
    }

    /// <summary>
    /// Chương 7 — Ứng dụng XML: Đọc và phân tích nguồn tin RSS 2.0 (hỗ trợ cả trực tuyến lẫn mẫu ngoại tuyến và nhận diện thẻ CDATA).
    /// </summary>
    public class RssFootballService
    {
        public const string ThanhNienSportsRss = "https://thanhnien.vn/rss/the-thao.rss";
        public const string VnExpressSportsRss = "https://vnexpress.net/rss/the-thao.rss";
        public const string OfflinePresetKey = "OFFLINE_SAMPLE";

        private static readonly HttpClient _http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; QuanLySanBongXmlStudio/1.0)");
            return client;
        }

        public async Task<RssFeedResult> LayTinRssAsync(string sourceUrlOrKey, int maxItems = 15)
        {
            if (string.IsNullOrWhiteSpace(sourceUrlOrKey) ||
                string.Equals(sourceUrlOrKey.Trim(), OfflinePresetKey, StringComparison.OrdinalIgnoreCase))
            {
                return LoadOfflineSample(maxItems, "Đang hiển thị nguồn tin mẫu RSS 2.0 cục bộ (RssTheThao_Mau.xml) có chứa <![CDATA[...]]>.");
            }

            string url = sourceUrlOrKey.Trim();
            try
            {
                string xmlText = await _http.GetStringAsync(url).ConfigureAwait(false);
                RssFeedResult parsed = ParseRssXml(xmlText, url, maxItems);
                parsed.IsOfflineFallback = false;
                parsed.StatusMessage = $"Đã tải thành công {parsed.Items.Count} tin RSS 2.0 trực tuyến từ {url}.";
                return parsed;
            }
            catch (Exception ex)
            {
                RssFeedResult fallback = LoadOfflineSample(
                    maxItems,
                    $"Không tải được trực tuyến ({ex.Message}) — tự động chuyển sang mẫu RSS 2.0 cục bộ (RssTheThao_Mau.xml).");
                fallback.IsOfflineFallback = true;
                return fallback;
            }
        }

        private RssFeedResult LoadOfflineSample(int maxItems, string note)
        {
            string localPath = AppPaths.GetXmlPath("RssTheThao_Mau");
            if (!File.Exists(localPath))
            {
                throw new FileNotFoundException("Không tìm thấy tập tin mẫu RSS ngoại tuyến RssTheThao_Mau.xml.", localPath);
            }
            string xmlText = File.ReadAllText(localPath);
            RssFeedResult res = ParseRssXml(xmlText, localPath, maxItems);
            res.IsOfflineFallback = true;
            res.StatusMessage = note;
            return res;
        }

        public static RssFeedResult ParseRssXml(string xmlText, string sourceUrl, int maxItems = 15)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Ignore,
                IgnoreComments = false
            };

            XDocument doc;
            using (var sr = new StringReader(xmlText))
            using (var reader = XmlReader.Create(sr, settings))
            {
                doc = XDocument.Load(reader);
            }

            XElement channel = doc.Root?.Element("channel") ?? doc.Descendants("channel").FirstOrDefault();
            if (channel == null)
            {
                throw new InvalidDataException("Tài liệu XML không đúng cấu trúc chuẩn RSS 2.0 (thiếu phần tử <channel>).");
            }

            var result = new RssFeedResult
            {
                ChannelTitle = (string)channel.Element("title") ?? "Kênh RSS 2.0",
                ChannelDescription = CleanHtml((string)channel.Element("description")),
                ChannelLink = (string)channel.Element("link") ?? "",
                SourceUrl = sourceUrl,
                RawXml = xmlText
            };

            foreach (XElement item in channel.Elements("item").Take(maxItems))
            {
                XElement descEl = item.Element("description");
                bool hasCData = descEl != null && descEl.Nodes().OfType<XCData>().Any();

                result.Items.Add(new RssFeedItem
                {
                    Title = WebUtility.HtmlDecode(((string)item.Element("title") ?? "").Trim()),
                    Description = CleanHtml((string)descEl),
                    PubDate = ((string)item.Element("pubDate") ?? "").Trim(),
                    Link = ((string)item.Element("link") ?? "").Trim(),
                    HasCData = hasCData
                });
            }

            return result;
        }

        private static string CleanHtml(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string noTags = Regex.Replace(raw, "<.*?>", " ");
            string decoded = WebUtility.HtmlDecode(noTags);
            return Regex.Replace(decoded, @"\s+", " ").Trim();
        }
    }
}
