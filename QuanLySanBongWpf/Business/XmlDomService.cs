using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.XPath;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class XmlDomService
    {
        private string SanBongXmlPath => AppPaths.GetXmlPath("SanBong");

        public XmlDocument LoadDocument(string filePath)
        {
            var doc = new XmlDocument();
            if (File.Exists(filePath))
            {
                using (var reader = XmlReader.Create(filePath)) doc.Load(reader);
            }
            else
            {
                doc.AppendChild(doc.CreateXmlDeclaration("1.0", "utf-8", null));
                doc.AppendChild(doc.CreateElement("QuanLySanBong"));
                SaveDocumentUtf8(doc, filePath);
            }
            return doc;
        }

        private static void SaveDocumentUtf8(XmlDocument doc, string filePath)
        {
            var settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true,
                IndentChars = "  "
            };
            using (var writer = XmlWriter.Create(filePath, settings))
            {
                doc.Save(writer);
            }
        }

        public DataTable DocDanhSachSanBongXml()
        {
            var dt = new DataTable("SanBong");
            dt.Columns.Add("MaSan", typeof(int));
            dt.Columns.Add("TenSan", typeof(string));
            dt.Columns.Add("LoaiSan", typeof(string));
            dt.Columns.Add("DonGiaTheoGio", typeof(decimal));
            dt.Columns.Add("TrangThai", typeof(string));
            dt.Columns.Add("GhiChu", typeof(string));

            if (!File.Exists(SanBongXmlPath)) return dt;
            XmlDocument doc = LoadDocument(SanBongXmlPath);
            XmlNodeList nodes = doc.SelectNodes("/QuanLySanBong/SanBong");
            if (nodes == null) return dt;

            foreach (XmlNode n in nodes)
            {
                int ma = int.TryParse(n["MaSan"]?.InnerText, out int m) ? m : 0;
                decimal gia = decimal.TryParse(n["DonGiaTheoGio"]?.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal g) ? g : 0;
                dt.Rows.Add(ma, n["TenSan"]?.InnerText ?? "", n["LoaiSan"]?.InnerText ?? "", gia, n["TrangThai"]?.InnerText ?? "", n["GhiChu"]?.InnerText ?? "");
            }
            return dt;
        }

        private static void EnsureDomWriteAccess()
        {
            if (SessionContext.CurrentUser != null && !SessionContext.CanEditXmlDom)
                throw new UnauthorizedAccessException("Chỉ tài khoản 'Admin' hoặc 'Quản lý' mới được phép thêm/sửa/xóa node DOM trên tệp XML.");
        }

        public void ThemSanBongXml(SanBong san)
        {
            EnsureDomWriteAccess();
            XmlDocument doc = LoadDocument(SanBongXmlPath);
            if (doc.SelectSingleNode($"/QuanLySanBong/SanBong[MaSan='{san.MaSan}']") != null)
                throw new InvalidOperationException($"Mã sân {san.MaSan} đã tồn tại trong SanBong.xml.");

            XmlElement el = doc.CreateElement("SanBong");
            AppendElement(doc, el, "MaSan", san.MaSan.ToString(CultureInfo.InvariantCulture));
            AppendElement(doc, el, "TenSan", san.TenSan.Trim());
            AppendElement(doc, el, "LoaiSan", san.LoaiSan);
            AppendElement(doc, el, "DonGiaTheoGio", san.DonGiaTheoGio.ToString("0", CultureInfo.InvariantCulture));
            AppendElement(doc, el, "TrangThai", san.TrangThai);
            if (!string.IsNullOrWhiteSpace(san.GhiChu)) AppendElement(doc, el, "GhiChu", san.GhiChu.Trim());
            doc.DocumentElement.AppendChild(el);
            SaveDocumentUtf8(doc, SanBongXmlPath);
        }

        public void SuaSanBongXml(SanBong san)
        {
            EnsureDomWriteAccess();
            XmlDocument doc = LoadDocument(SanBongXmlPath);
            XmlNode target = doc.SelectSingleNode($"/QuanLySanBong/SanBong[MaSan='{san.MaSan}']");
            if (target == null) throw new InvalidOperationException($"Không tìm thấy MaSan={san.MaSan} trong SanBong.xml.");

            SetChildText(doc, target, "TenSan", san.TenSan.Trim());
            SetChildText(doc, target, "LoaiSan", san.LoaiSan);
            SetChildText(doc, target, "DonGiaTheoGio", san.DonGiaTheoGio.ToString("0", CultureInfo.InvariantCulture));
            SetChildText(doc, target, "TrangThai", san.TrangThai);
            SetChildText(doc, target, "GhiChu", san.GhiChu?.Trim() ?? "");
            SaveDocumentUtf8(doc, SanBongXmlPath);
        }

        public void XoaSanBongXml(int maSan)
        {
            EnsureDomWriteAccess();
            XmlDocument doc = LoadDocument(SanBongXmlPath);
            XmlNode target = doc.SelectSingleNode($"/QuanLySanBong/SanBong[MaSan='{maSan}']");
            if (target == null) throw new InvalidOperationException($"Không tìm thấy MaSan={maSan} để xóa.");
            doc.DocumentElement.RemoveChild(target);
            SaveDocumentUtf8(doc, SanBongXmlPath);
        }

        /// <summary>
        /// Thực thi truy vấn XPath 1.0: hỗ trợ cả tập nút (NodeSet) lẫn biểu thức hàm vô hướng
        /// như count(//SanBong), sum(//SanBong/DonGiaTheoGio), string(...), boolean(...).
        /// </summary>
        public DataTable TimKiemXPath(string xmlFilePath, string xpathExpression)
        {
            if (!File.Exists(xmlFilePath)) throw new FileNotFoundException("Không tìm thấy file XML.", xmlFilePath);
            if (string.IsNullOrWhiteSpace(xpathExpression)) throw new ArgumentException("Vui lòng nhập biểu thức XPath.");

            XmlDocument doc = LoadDocument(xmlFilePath);
            XPathNavigator nav = doc.CreateNavigator();
            object evalResult = nav.Evaluate(xpathExpression);

            var dt = new DataTable("KetQuaXPath");

            if (evalResult is XPathNodeIterator iter)
            {
                var nodes = new List<XmlNode>();
                while (iter.MoveNext())
                {
                    if (iter.Current is IHasXmlNode hasNode)
                    {
                        XmlNode node = hasNode.GetNode();
                        if (node != null) nodes.Add(node);
                    }
                }
                if (nodes.Count == 0) return dt;

                var cols = new List<string>();
                foreach (XmlNode n in nodes)
                {
                    if (n.NodeType == XmlNodeType.Attribute)
                    {
                        if (!cols.Contains("ThuocTinh")) cols.Add("ThuocTinh");
                        if (!cols.Contains("GiaTri")) cols.Add("GiaTri");
                    }
                    else if (HasElementChildren(n) || (n.Attributes != null && n.Attributes.Count > 0))
                    {
                        if (n.Attributes != null)
                        {
                            foreach (XmlAttribute a in n.Attributes)
                            {
                                string attrCol = "@" + a.Name;
                                if (!cols.Contains(attrCol)) cols.Add(attrCol);
                            }
                        }
                        foreach (XmlNode c in n.ChildNodes)
                            if (c.NodeType == XmlNodeType.Element && !cols.Contains(c.Name)) cols.Add(c.Name);
                    }
                    else
                    {
                        if (!cols.Contains("TenPhanTu")) cols.Add("TenPhanTu");
                        if (!cols.Contains("GiaTri")) cols.Add("GiaTri");
                    }
                }
                foreach (string col in cols) dt.Columns.Add(col, typeof(string));

                foreach (XmlNode n in nodes)
                {
                    DataRow dr = dt.NewRow();
                    if (n.NodeType == XmlNodeType.Attribute)
                    {
                        dr["ThuocTinh"] = "@" + n.Name;
                        dr["GiaTri"] = n.Value;
                    }
                    else if (HasElementChildren(n) || (n.Attributes != null && n.Attributes.Count > 0))
                    {
                        foreach (string col in cols)
                        {
                            if (col.StartsWith("@"))
                                dr[col] = n.Attributes?[col.Substring(1)]?.Value ?? "";
                            else
                                dr[col] = n[col]?.InnerText ?? "";
                        }
                    }
                    else
                    {
                        dr["TenPhanTu"] = n.Name;
                        dr["GiaTri"] = n.InnerText;
                    }
                    dt.Rows.Add(dr);
                }
                return dt;
            }

            // Kết quả vô hướng (double, bool, string) từ count(), sum(), string(), ...
            dt.Columns.Add("BieuThucXPath", typeof(string));
            dt.Columns.Add("KieuKetQua", typeof(string));
            dt.Columns.Add("GiaTri", typeof(string));

            string typeName = evalResult is double ? "Số (Number)"
                : evalResult is bool ? "Logic (Boolean)"
                : "Chuỗi (String)";
            string formatted = evalResult is double d
                ? (Math.Abs(d - Math.Round(d)) < 1e-9 ? d.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) : d.ToString("G", CultureInfo.InvariantCulture))
                : Convert.ToString(evalResult, CultureInfo.InvariantCulture) ?? "";

            dt.Rows.Add(xpathExpression.Trim(), typeName, formatted);
            return dt;
        }

        private static bool HasElementChildren(XmlNode node)
        {
            if (node == null || !node.HasChildNodes) return false;
            return node.ChildNodes.OfType<XmlElement>().Any();
        }

        private static void AppendElement(XmlDocument doc, XmlElement parent, string name, string value)
        {
            XmlElement c = doc.CreateElement(name);
            c.InnerText = value ?? "";
            parent.AppendChild(c);
        }

        private static void SetChildText(XmlDocument doc, XmlNode parent, string name, string value)
        {
            XmlNode c = parent[name];
            if (c == null) { c = doc.CreateElement(name); parent.AppendChild(c); }
            c.InnerText = value ?? "";
        }

        // ============================================================
        // BÀI THỰC HÀNH 1 & 2 (CHƯƠNG 2): GetElementsByTagName, GetAttribute, SetAttribute
        // ============================================================
        public DataTable DocSanBongThuocTinh(string xmlFilePath = null)
        {
            string path = string.IsNullOrWhiteSpace(xmlFilePath) ? AppPaths.GetXmlPath("SanBong_Attr") : xmlFilePath;
            var dt = new DataTable("SanBong_Attr");
            dt.Columns.Add("@maSan", typeof(string));
            dt.Columns.Add("TenSan", typeof(string));
            dt.Columns.Add("@loaiSan", typeof(string));
            dt.Columns.Add("DonGia", typeof(string));
            dt.Columns.Add("@donVi", typeof(string));
            dt.Columns.Add("@trangThai", typeof(string));
            dt.Columns.Add("GhiChu", typeof(string));

            if (!File.Exists(path)) return dt;

            XmlDocument doc = LoadDocument(path);
            XmlNodeList list = doc.GetElementsByTagName("SanBong");
            foreach (XmlElement el in list)
            {
                string ma = el.GetAttribute("maSan");
                string loai = el.GetAttribute("loaiSan");
                string tt = el.GetAttribute("trangThai");
                string ten = el["TenSan"]?.InnerText ?? "";
                XmlElement donGiaEl = el["DonGia"];
                string gia = donGiaEl?.InnerText ?? "";
                string donVi = donGiaEl != null ? donGiaEl.GetAttribute("donVi") : "";
                string ghiChu = el["GhiChu"]?.InnerText ?? "";
                dt.Rows.Add(ma, ten, loai, gia, donVi, tt, ghiChu);
            }
            return dt;
        }

        public void CapNhatThuocTinhSanBong(string maSan, string loaiSan, string trangThai, string xmlFilePath = null)
        {
            EnsureDomWriteAccess();
            string path = string.IsNullOrWhiteSpace(xmlFilePath) ? AppPaths.GetXmlPath("SanBong_Attr") : xmlFilePath;
            if (!File.Exists(path))
                throw new FileNotFoundException("Không tìm thấy tập tin SanBong_Attr.xml.", path);

            XmlDocument doc = LoadDocument(path);
            XmlNodeList list = doc.GetElementsByTagName("SanBong");
            XmlElement matched = null;
            foreach (XmlElement el in list)
            {
                if (string.Equals(el.GetAttribute("maSan"), maSan?.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matched = el;
                    break;
                }
            }
            if (matched == null)
                throw new InvalidOperationException($"Không tìm thấy phần tử <SanBong maSan=\"{maSan}\"> trong SanBong_Attr.xml.");

            if (!string.IsNullOrWhiteSpace(loaiSan)) matched.SetAttribute("loaiSan", loaiSan.Trim());
            if (!string.IsNullOrWhiteSpace(trangThai)) matched.SetAttribute("trangThai", trangThai.Trim());
            SaveDocumentUtf8(doc, path);
        }
    }
}
