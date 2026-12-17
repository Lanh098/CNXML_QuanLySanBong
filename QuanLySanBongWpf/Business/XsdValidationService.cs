using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Schema;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class XsdValidationResult
    {
        public bool IsValid { get; set; }
        public string Mode { get; set; } = "XSD";
        public string XmlSource { get; set; }
        public string SchemaSource { get; set; }
        public List<string> Errors { get; } = new List<string>();

        public string Summary => IsValid
            ? $"HỢP LỆ ({Mode}): '{XmlSource}' tuân thủ đầy đủ lược đồ '{SchemaSource}' (0 lỗi)."
            : $"KHÔNG HỢP LỆ ({Mode}): Phát hiện {Errors.Count} lỗi khi kiểm tra '{XmlSource}'.";
    }

    public class XsdValidationService
    {
        private static readonly ConcurrentDictionary<string, Tuple<DateTime, XmlSchemaSet>> _schemaCache
            = new ConcurrentDictionary<string, Tuple<DateTime, XmlSchemaSet>>(StringComparer.OrdinalIgnoreCase);

        public XsdValidationResult KiemTraHopLe(string xmlFilePath, string xsdFilePath)
        {
            var result = new XsdValidationResult
            {
                Mode = "XSD",
                XmlSource = Path.GetFileName(xmlFilePath ?? ""),
                SchemaSource = Path.GetFileName(xsdFilePath ?? ""),
                IsValid = false
            };

            if (string.IsNullOrWhiteSpace(xmlFilePath) || !File.Exists(xmlFilePath))
            {
                result.Errors.Add("Không tìm thấy tập tin XML: " + xmlFilePath);
                return result;
            }
            if (string.IsNullOrWhiteSpace(xsdFilePath) || !File.Exists(xsdFilePath))
            {
                result.Errors.Add("Không tìm thấy tập tin XSD: " + xsdFilePath);
                return result;
            }

            try
            {
                var settings = BuildXsdSettings(xsdFilePath, result);
                using (var reader = XmlReader.Create(xmlFilePath, settings))
                {
                    while (reader.Read()) { }
                }
                result.IsValid = result.Errors.Count == 0;
            }
            catch (XmlException xex)
            {
                result.Errors.Add($"[Lỗi cú pháp XML] Dòng {xex.LineNumber}, Cột {xex.LinePosition}: {xex.Message}");
            }
            catch (XmlSchemaException sex)
            {
                result.Errors.Add($"[Lỗi lược đồ XSD] Dòng {sex.LineNumber}, Cột {sex.LinePosition}: {sex.Message}");
            }
            catch (Exception ex)
            {
                result.Errors.Add("[Lỗi hệ thống] " + ex.Message);
            }
            return result;
        }

        /// <summary>
        /// Kiểm tra trực tiếp chuỗi XML đang chỉnh sửa trong Live Sandbox với lược đồ XSD.
        /// Không bao giờ crash khi người dùng gõ sai cú pháp hoặc thiếu thẻ đóng.
        /// </summary>
        public XsdValidationResult KiemTraNoiDungXml(string xmlText, string xsdFilePath)
        {
            var result = new XsdValidationResult
            {
                Mode = "XSD (Live Sandbox)",
                XmlSource = "Nội dung đang chỉnh sửa",
                SchemaSource = Path.GetFileName(xsdFilePath ?? ""),
                IsValid = false
            };

            if (string.IsNullOrWhiteSpace(xmlText))
            {
                result.Errors.Add("Nội dung XML đang trống.");
                return result;
            }
            if (string.IsNullOrWhiteSpace(xsdFilePath) || !File.Exists(xsdFilePath))
            {
                result.Errors.Add("Không tìm thấy tập tin XSD: " + xsdFilePath);
                return result;
            }

            try
            {
                var settings = BuildXsdSettings(xsdFilePath, result);
                using (var sr = new StringReader(xmlText))
                using (var reader = XmlReader.Create(sr, settings))
                {
                    while (reader.Read()) { }
                }
                result.IsValid = result.Errors.Count == 0;
            }
            catch (XmlException xex)
            {
                result.Errors.Add($"[Lỗi cú pháp XML] Dòng {xex.LineNumber}, Cột {xex.LinePosition}: {xex.Message}");
            }
            catch (XmlSchemaException sex)
            {
                result.Errors.Add($"[Lỗi lược đồ XSD] Dòng {sex.LineNumber}, Cột {sex.LinePosition}: {sex.Message}");
            }
            catch (Exception ex)
            {
                result.Errors.Add("[Lỗi hệ thống] " + ex.Message);
            }
            return result;
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ XML bằng DTD (Chương 1 - Document Type Definition) qua ValidationType.DTD.
        /// </summary>
        public XsdValidationResult KiemTraDtd(string xmlFileOrContent, bool isFilePath, string dtdBaseFolder)
        {
            string baseDir = !string.IsNullOrWhiteSpace(dtdBaseFolder) && Directory.Exists(dtdBaseFolder)
                ? dtdBaseFolder
                : AppPaths.XmlFolder;

            var result = new XsdValidationResult
            {
                Mode = "DTD",
                XmlSource = isFilePath ? Path.GetFileName(xmlFileOrContent ?? "") : "Nội dung DTD Live Sandbox",
                SchemaSource = "SanBong.dtd",
                IsValid = false
            };

            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Parse,
                    ValidationType = ValidationType.DTD,
                    XmlResolver = new RestrictedLocalDtdResolver(AppPaths.XsdFolder)
                };
                settings.ValidationEventHandler += (s, args) =>
                {
                    int line = args.Exception != null ? args.Exception.LineNumber : 0;
                    int pos = args.Exception != null ? args.Exception.LinePosition : 0;
                    result.Errors.Add($"[DTD {args.Severity}] Dòng {line}, Cột {pos}: {args.Message}");
                };

                if (isFilePath)
                {
                    if (!File.Exists(xmlFileOrContent))
                    {
                        result.Errors.Add("Không tìm thấy file XML: " + xmlFileOrContent);
                        return result;
                    }
                    using (var fs = File.OpenRead(xmlFileOrContent))
                    using (var reader = XmlReader.Create(fs, settings, new Uri(Path.GetFullPath(xmlFileOrContent)).AbsoluteUri))
                    {
                        while (reader.Read()) { }
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(xmlFileOrContent))
                    {
                        result.Errors.Add("Nội dung XML đang trống.");
                        return result;
                    }
                    string baseUri = new Uri(Path.Combine(baseDir, "dummy.xml")).AbsoluteUri;
                    using (var sr = new StringReader(xmlFileOrContent))
                    using (var reader = XmlReader.Create(sr, settings, baseUri))
                    {
                        while (reader.Read()) { }
                    }
                }

                result.IsValid = result.Errors.Count == 0;
            }
            catch (XmlException xex)
            {
                result.Errors.Add($"[Lỗi cú pháp XML/DTD] Dòng {xex.LineNumber}, Cột {xex.LinePosition}: {xex.Message}");
            }
            catch (Exception ex)
            {
                result.Errors.Add("[Lỗi kiểm tra DTD] " + ex.Message);
            }
            return result;
        }

        private static XmlSchemaSet GetCachedSchemaSet(string xsdFilePath)
        {
            string fullPath = Path.GetFullPath(xsdFilePath);
            DateTime lastWrite = File.GetLastWriteTimeUtc(fullPath);

            if (_schemaCache.TryGetValue(fullPath, out var cached) && cached.Item1 == lastWrite)
                return cached.Item2;

            var set = new XmlSchemaSet();
            set.Add(null, fullPath);
            set.Compile();
            _schemaCache[fullPath] = Tuple.Create(lastWrite, set);
            return set;
        }

        private static XmlReaderSettings BuildXsdSettings(string xsdFilePath, XsdValidationResult result)
        {
            var settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings,
                Schemas = GetCachedSchemaSet(xsdFilePath)
            };
            settings.ValidationEventHandler += (sender, args) =>
            {
                int line = args.Exception != null ? args.Exception.LineNumber : 0;
                int pos = args.Exception != null ? args.Exception.LinePosition : 0;
                result.Errors.Add($"[{args.Severity}] Dòng {line}, Cột {pos}: {args.Message}");
            };
            return settings;
        }

        /// <summary>
        /// Chỉ cho phép nạp các tập tin .dtd nằm trong thư mục XSD của ứng dụng (chặn XXE).
        /// </summary>
        private sealed class RestrictedLocalDtdResolver : XmlUrlResolver
        {
            private readonly string _allowedRoot;

            public RestrictedLocalDtdResolver(string allowedRoot)
            {
                _allowedRoot = Path.GetFullPath(allowedRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            }

            public override object GetEntity(Uri absoluteUri, string role, Type ofObjectToReturn)
            {
                if (absoluteUri == null || !absoluteUri.IsFile)
                    throw new XmlException("Chỉ cho phép nạp lược đồ DTD cục bộ trong thư mục XSD của ứng dụng.");

                string fullPath = Path.GetFullPath(absoluteUri.LocalPath);
                if (!fullPath.StartsWith(_allowedRoot, StringComparison.OrdinalIgnoreCase) ||
                    !fullPath.EndsWith(".dtd", StringComparison.OrdinalIgnoreCase))
                {
                    throw new XmlException("Truy cập DTD bị từ chối vì nằm ngoài thư mục XSD cho phép.");
                }
                return base.GetEntity(absoluteUri, role, ofObjectToReturn);
            }
        }
    }
}
