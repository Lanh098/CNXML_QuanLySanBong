using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using Microsoft.Win32;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class XmlStudioView : UserControl
    {
        private readonly XmlSyncService _syncService = new XmlSyncService();
        private readonly XmlDomService _domService = new XmlDomService();
        private readonly LinqToXmlService _linqService = new LinqToXmlService();
        private readonly XsdValidationService _xsdService = new XsdValidationService();
        private readonly XsltTransformService _xsltService = new XsltTransformService();
        private readonly RssFootballService _rssService = new RssFootballService();
        private readonly HoaDonDal _hoaDonDal = new HoaDonDal();
        private readonly object _initialAction;

        private string _lastSyncXmlContent = "";
        private string _lastDomXmlContent = "";
        private string _lastSchemaContent = "";
        private string _lastXsltSource = "";
        private string _lastXsltHtml = "";
        private string _lastGeneratedHtmlPath = "";
        private bool _isCssPreviewMode;
        private bool _isLoaded;

        public XmlStudioView(object initialAction = null)
        {
            InitializeComponent();
            _initialAction = initialAction;
            Loaded += XmlStudioView_Loaded;
        }

        public void SelectTab(int index)
        {
            if (index >= 0 && index < XmlStudioTabs.Items.Count)
            {
                XmlStudioTabs.SelectedIndex = index;
            }
        }

        private void XmlStudioView_Loaded(object sender, RoutedEventArgs e)
        {
            // Populate table selectors (ẩn TaiKhoan đối với vai trò không phải Admin)
            CboDomFile.Items.Clear();
            CboValTable.Items.Clear();
            foreach (string t in XmlSyncService.DanhSachBang)
            {
                if (!XmlSyncService.CanAccessTable(t)) continue;
                CboDomFile.Items.Add(t + ".xml");
                CboValTable.Items.Add(t);
            }
            // Bổ sung các mẫu chuẩn giáo trình (Attribute XML + CSS XML)
            CboDomFile.Items.Add("SanBong_Attr.xml");
            CboDomFile.Items.Add("SanBong_Css.xml");
            CboValTable.Items.Add("SanBong_Attr");

            CboDomFile.SelectedItem = "SanBong.xml";
            CboValTable.SelectedItem = "SanBong";

            // Invoice dropdown for XSLT Tab
            try
            {
                DataTable dtHd = _hoaDonDal.GetDanhSachDayDu();
                CboXsltInvoiceId.ItemsSource = dtHd.AsEnumerable().Select(r => new ComboOption
                {
                    Value = Convert.ToInt32(r["MaHoaDon"]),
                    Display = $"HĐ #{r["MaHoaDon"]} — {r["TenKhachHang"]}"
                }).ToList();
                if (CboXsltInvoiceId.Items.Count > 0) CboXsltInvoiceId.SelectedIndex = 0;
            }
            catch { }

            ApplyXmlRolePermissions();
            PopulateRoleMatrix();
            _isLoaded = true;

            RefreshSyncGrid();
            LoadDomView("SanBong.xml");
            LoadValidationSample("SanBong", false);
            LoadSelectedXsltSource();
            RunSelectedXslt(false);
            LoadOfflineRssInitial();
            ApplyInitialAction();
        }

        private void ApplyXmlRolePermissions()
        {
            // Tab 0: Nhập XML -> SQL chỉ Admin / Quản lý
            bool canImport = SessionContext.CanImportXmlToSql;
            BannerImportLocked.Visibility = canImport ? Visibility.Collapsed : Visibility.Visible;
            GridImportControls.IsEnabled = canImport;
            GridImportControls.Opacity = canImport ? 1.0 : 0.55;

            // Tab 1: DOM CRUD chỉ Admin / Quản lý (Nhân viên chỉ xem cây DOM & chạy XPath)
            bool canEditDom = SessionContext.CanEditXmlDom;
            BadgeDomReadOnly.Visibility = canEditDom ? Visibility.Collapsed : Visibility.Visible;
            BtnDomAdd.IsEnabled = canEditDom;
            BtnDomEdit.IsEnabled = canEditDom;
            BtnDomDelete.IsEnabled = canEditDom;
            TxtDomMa.IsReadOnly = !canEditDom;
            TxtDomTen.IsReadOnly = !canEditDom;
            TxtDomGia.IsReadOnly = !canEditDom;
            TxtDomGhiChu.IsReadOnly = !canEditDom;
            CboDomLoai.IsEnabled = canEditDom;
            CboDomTrangThai.IsEnabled = canEditDom;

            // Tab 0 & Tab 2: Số lượng bảng theo quyền truy cập (Admin: 7, Quản lý/Nhân viên: 6)
            int allowedCount = XmlSyncService.DanhSachBang.Count(XmlSyncService.CanAccessTable);
            TxtSyncTableHeader.Text = $"Trạng thái đồng bộ {allowedCount} bảng SQL Server ↔ XML";
            BtnExportAllTables.Content = $"Xuất tất cả {allowedCount} bảng";
            BtnValidateAllXsd.Content = $"Kiểm tra tất cả {allowedCount} bảng XSD";

            // Tab 4: Demo banner
            string user = SessionContext.CurrentUser != null
                ? $"{SessionContext.CurrentUser.HoTen} ({SessionContext.CurrentUser.TenDangNhap})"
                : "Chưa đăng nhập";
            TxtDemoRoleBanner.Text = $"Đang đăng nhập: {user} — {SessionContext.RoleScopeDescription}";
        }

        private void ApplyInitialAction()
        {
            if (_initialAction is int tabIdx)
            {
                SelectTab(tabIdx);
                return;
            }
            string action = _initialAction as string;
            if (string.IsNullOrWhiteSpace(action)) return;
            switch (action)
            {
                case "Tab0": SelectTab(0); break;
                case "Tab1": SelectTab(1); break;
                case "Tab2": SelectTab(2); break;
                case "Tab3": SelectTab(3); break;
                case "Tab4": SelectTab(4); break;
                case "Tab5": SelectTab(5); break;
            }
        }

        private static void RenderHighlighted(RichTextBox rtb, string content)
        {
            rtb.Document = XmlSyntaxHighlighter.BuildHighlightedDocument(content ?? "", false);
        }

        // ============================================================
        // TAB 0: SQL <-> XML SYNC & FOR XML AUTO
        // ============================================================
        private void RefreshSyncGrid()
        {
            try
            {
                string previousTable = (DgSyncStatus.SelectedItem as XmlTableSyncInfo)?.TableName;
                List<XmlTableSyncInfo> infos = _syncService.LayTrangThaiDongBoTatCaBang()
                    .Where(x => XmlSyncService.CanAccessTable(x.TableName))
                    .ToList();
                DgSyncStatus.ItemsSource = infos;

                XmlTableSyncInfo toSelect = !string.IsNullOrEmpty(previousTable)
                    ? infos.FirstOrDefault(x => x.TableName == previousTable)
                    : null;
                if (toSelect == null)
                    toSelect = infos.FirstOrDefault(x => x.TableName == "SanBong") ?? infos.FirstOrDefault();

                if (toSelect != null)
                {
                    DgSyncStatus.SelectedItem = toSelect;
                    PreviewSyncFile(AppPaths.GetXmlPath(toSelect.TableName));
                }
            }
            catch (Exception ex)
            {
                TxtSyncLog.Text = "Lỗi kiểm tra trạng thái: " + ex.Message;
            }
        }

        private void PreviewSyncFile(string filePath)
        {
            string tableName = Path.GetFileNameWithoutExtension(filePath ?? "");
            if (!XmlSyncService.CanAccessTable(tableName))
            {
                TxtSyncPreviewTitle.Text = "Truy cập bị giới hạn (Chỉ Admin)";
                _lastSyncXmlContent = "<!-- Chỉ tài khoản vai trò Admin mới được xem nội dung TaiKhoan.xml -->";
                TxtSyncPreviewMeta.Text = "Đã khóa theo phân quyền 3 cấp";
                RenderHighlighted(RtbSyncPreview, _lastSyncXmlContent);
                return;
            }
            TxtSyncPreviewTitle.Text = $"Xem trước XML ({Path.GetFileName(filePath)})";
            if (!File.Exists(filePath))
            {
                _lastSyncXmlContent = "<!-- Tập tin chưa tồn tại. Hãy bấm 'Xuất bảng đang chọn' để tạo mới. -->";
                TxtSyncPreviewMeta.Text = "Chưa có tập tin trên đĩa";
            }
            else
            {
                _lastSyncXmlContent = File.ReadAllText(filePath);
                var fi = new FileInfo(filePath);
                TxtSyncPreviewMeta.Text = $"{fi.Length:N0} bytes • Cập nhật lúc {fi.LastWriteTime:dd/MM/yyyy HH:mm:ss}";
            }
            RenderHighlighted(RtbSyncPreview, _lastSyncXmlContent);
        }

        private string SelectedSyncTable => (DgSyncStatus.SelectedItem as XmlTableSyncInfo)?.TableName ?? "SanBong";

        private void DgSyncStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded && DgSyncStatus.SelectedItem is XmlTableSyncInfo info)
            {
                PreviewSyncFile(AppPaths.GetXmlPath(info.TableName));
            }
        }

        private void BtnRefreshSyncStatus_Click(object sender, RoutedEventArgs e)
        {
            RefreshSyncGrid();
            AppEvents.RaiseXmlStateChanged();
        }

        private void BtnExportSelectedTable_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string tbl = SelectedSyncTable;
                bool kemSchema = ChkWriteSchema.IsChecked == true;
                var res = _syncService.XuatBangSangXml(tbl, kemSchema);
                TxtSyncLog.Text = res.Message;
                PreviewSyncFile(res.FilePath);
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();

                var filesToOpen = new List<string> { res.FilePath };
                if (kemSchema)
                {
                    string autoXsd = Path.Combine(AppPaths.XmlFolder, tbl + "_AutoSchema.xsd");
                    if (File.Exists(autoXsd)) filesToOpen.Add(autoXsd);
                }
                EdgeLauncher.OpenManyInEdge(filesToOpen);

                AppEvents.ShowToast("Xuất SQL → XML thành công", res.Message + " Đang mở trên Microsoft Edge.");
            }
            catch (Exception ex)
            {
                TxtSyncLog.Text = "Lỗi xuất XML: " + ex.Message;
                AppEvents.ShowToast("Lỗi xuất XML", ex.Message, ToastKind.Error);
            }
        }

        private void BtnExportAllTables_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var results = _syncService.XuatTatCaBangSangXml(ChkWriteSchema.IsChecked == true);
                int total = results.Sum(r => r.ExportedCount);
                TxtSyncLog.Text = $"Đã xuất {results.Count} bảng ({total} bản ghi) sang thư mục XML bằng DataSet.WriteXml.";
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                EdgeLauncher.OpenManyInEdge(results.Select(r => r.FilePath));
                AppEvents.ShowToast($"Xuất {results.Count} bảng thành công", TxtSyncLog.Text + " Đang mở trên Microsoft Edge.");
            }
            catch (Exception ex)
            {
                TxtSyncLog.Text = "Lỗi xuất tất cả bảng: " + ex.Message;
                AppEvents.ShowToast("Lỗi xuất XML", ex.Message, ToastKind.Error);
            }
        }

        private void BtnExportForXmlAuto_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string tbl = SelectedSyncTable;
                var res = _syncService.XuatBangForXmlAuto(tbl, overwriteActive: false);
                var xsdCheck = _xsdService.KiemTraHopLe(res.FilePath, AppPaths.GetXsdPath(tbl));
                TxtSyncLog.Text = res.Message + (xsdCheck.IsValid ? " • Đã xác thực XSD HỢP LỆ (0 lỗi)." : $" • XSD báo {xsdCheck.Errors.Count} cảnh báo.");
                PreviewSyncFile(res.FilePath);
                EdgeLauncher.OpenInEdge(res.FilePath);
                AppEvents.ShowToast("SQL FOR XML AUTO thành công", TxtSyncLog.Text + " Đang mở trên Microsoft Edge.", ToastKind.Info);
            }
            catch (Exception ex)
            {
                TxtSyncLog.Text = "Lỗi FOR XML AUTO: " + ex.Message;
                AppEvents.ShowToast("Lỗi FOR XML AUTO", ex.Message, ToastKind.Error);
            }
        }

        private void BtnImportSelectedXml_Click(object sender, RoutedEventArgs e)
        {
            string tbl = SelectedSyncTable;
            RunImportXml(tbl, AppPaths.GetXmlPath(tbl));
        }

        private void BtnImportBrowseXml_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                InitialDirectory = AppPaths.XmlFolder,
                Filter = "Tập tin XML (*.xml)|*.xml"
            };
            if (dlg.ShowDialog() == true)
            {
                RunImportXml(SelectedSyncTable, dlg.FileName);
            }
        }

        private void RunImportXml(string tbl, string xmlPath)
        {
            if (!SessionContext.CanImportXmlToSql)
            {
                AppEvents.ShowToast("Hạn chế phân quyền", "Chỉ tài khoản Admin hoặc Quản lý mới được nhập XML vào SQL Server.", ToastKind.Warning);
                return;
            }
            try
            {
                bool updateOnExists = CboImportMode.SelectedIndex == 0;
                var res = _syncService.NhapXmlVaoSql(tbl, xmlPath, updateOnExists);
                TxtSyncLog.Text = res.Message;
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast(res.Success ? "Nhập XML → SQL thành công" : "Từ chối nhập XML",
                    res.Message, res.Success ? ToastKind.Success : ToastKind.Warning);
            }
            catch (Exception ex)
            {
                TxtSyncLog.Text = "Lỗi nhập SQL: " + ex.Message;
                AppEvents.ShowToast("Lỗi nhập SQL", ex.Message, ToastKind.Error);
            }
        }

        // ============================================================
        // TAB 1: DOM TREEVIEW, XMLDOCUMENT CRUD & XPATH PLAYGROUND
        // ============================================================
        private string CurrentDomFilePath => AppPaths.GetXmlPath(CboDomFile.SelectedItem?.ToString() ?? "SanBong.xml");

        private void LoadDomView(string fileName)
        {
            string tbl = Path.GetFileNameWithoutExtension(fileName ?? "");
            if (!XmlSyncService.CanAccessTable(tbl))
            {
                AppEvents.ShowToast("Không có quyền truy cập", "Chỉ tài khoản Admin mới được xem TaiKhoan.xml.", ToastKind.Warning);
                return;
            }
            string path = AppPaths.GetXmlPath(fileName);
            TxtDomSourceTitle.Text = $"Nội dung XML — {Path.GetFileName(path)}";
            TvDomTree.Items.Clear();

            if (!File.Exists(path))
            {
                _lastDomXmlContent = "<!-- Không tìm thấy tập tin XML -->";
                RenderHighlighted(RtbDomXml, _lastDomXmlContent);
                return;
            }

            try
            {
                _lastDomXmlContent = File.ReadAllText(path);
                RenderHighlighted(RtbDomXml, _lastDomXmlContent);

                XmlDocument doc = _domService.LoadDocument(path);
                if (doc.DocumentElement != null)
                {
                    TreeViewItem rootItem = BuildTreeItem(doc.DocumentElement, 0);
                    TvDomTree.Items.Add(rootItem);
                }

                // Auto run current XPath on active file if valid
                string fileOnly = Path.GetFileName(path);
                if (string.Equals(fileOnly, "SanBong.xml", StringComparison.OrdinalIgnoreCase))
                {
                    ExecuteXPath(TxtXPathQuery.Text);
                }
                else if (string.Equals(fileOnly, "SanBong_Attr.xml", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(fileOnly, "SanBong_Css.xml", StringComparison.OrdinalIgnoreCase))
                {
                    TxtXPathQuery.Text = "/QuanLySanBong/SanBong";
                    ExecuteXPath(TxtXPathQuery.Text);
                }
                else
                {
                    string tag = Path.GetFileNameWithoutExtension(path);
                    TxtXPathQuery.Text = $"/QuanLySanBong/{tag}";
                    ExecuteXPath(TxtXPathQuery.Text);
                }
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi đọc cây DOM", ex.Message, ToastKind.Error);
            }
        }

        private TreeViewItem BuildTreeItem(XmlNode node, int depth)
        {
            string attrSummary = "";
            if (node.Attributes != null && node.Attributes.Count > 0)
            {
                var pairs = node.Attributes.Cast<XmlAttribute>()
                    .Where(a => !a.Name.StartsWith("xmlns") && !a.Name.StartsWith("xsi:"))
                    .Select(a => $"{a.Name}=\"{a.Value}\"")
                    .ToList();
                if (pairs.Count > 0) attrSummary = " " + string.Join(" ", pairs);
            }

            string header;
            bool isLeafElement = node.ChildNodes.Count == 1 &&
                (node.FirstChild.NodeType == XmlNodeType.Text || node.FirstChild.NodeType == XmlNodeType.CDATA);
            if (isLeafElement)
            {
                string cdataTag = node.FirstChild.NodeType == XmlNodeType.CDATA ? " [CDATA]" : "";
                header = $"<{node.Name}{attrSummary}>{cdataTag} {node.InnerText}";
            }
            else if (node.Name == "SanBong" && node["MaSan"] != null && node["TenSan"] != null)
            {
                header = $"<SanBong{attrSummary}> #{node["MaSan"].InnerText} — {node["TenSan"].InnerText} ({node["TrangThai"]?.InnerText})";
            }
            else if (node.Name == "SanBong" && node.Attributes?["maSan"] != null)
            {
                header = $"<SanBong{attrSummary}> — {node["TenSan"]?.InnerText}";
            }
            else
            {
                int childElements = node.ChildNodes.Cast<XmlNode>().Count(n => n.NodeType == XmlNodeType.Element);
                header = childElements > 0 ? $"<{node.Name}{attrSummary}> ({childElements} phần tử)" : $"<{node.Name}{attrSummary}/>";
            }

            var item = new TreeViewItem
            {
                Header = header,
                Tag = node,
                IsExpanded = depth < 1
            };
            item.SetResourceReference(Control.ForegroundProperty, depth == 0 ? "PrimaryBrush" : "TextPrimaryBrush");

            if (!isLeafElement)
            {
                foreach (XmlNode child in node.ChildNodes)
                {
                    if (child.NodeType == XmlNodeType.Element)
                    {
                        item.Items.Add(BuildTreeItem(child, depth + 1));
                    }
                }
            }
            return item;
        }

        private void TvDomTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (TvDomTree.SelectedItem is TreeViewItem tvi && tvi.Tag is XmlNode node)
            {
                XmlNode sanNode = node.Name == "SanBong" ? node : (node.ParentNode != null && node.ParentNode.Name == "SanBong" ? node.ParentNode : null);
                if (sanNode != null)
                {
                    if (sanNode.Attributes?["maSan"] != null)
                    {
                        TxtDomMa.Text = sanNode.Attributes["maSan"]?.Value ?? "";
                        TxtDomTen.Text = sanNode["TenSan"]?.InnerText ?? "";
                        SelectCombo(CboDomLoai, sanNode.Attributes["loaiSan"]?.Value ?? "Sân 5 người");
                        TxtDomGia.Text = sanNode["DonGia"]?.InnerText ?? "";
                        SelectCombo(CboDomTrangThai, sanNode.Attributes["trangThai"]?.Value ?? "Sẵn sàng");
                        TxtDomGhiChu.Text = sanNode["GhiChu"]?.InnerText ?? "";
                    }
                    else
                    {
                        TxtDomMa.Text = sanNode["MaSan"]?.InnerText ?? "";
                        TxtDomTen.Text = sanNode["TenSan"]?.InnerText ?? "";
                        SelectCombo(CboDomLoai, sanNode["LoaiSan"]?.InnerText ?? "Sân 5 người");
                        TxtDomGia.Text = sanNode["DonGiaTheoGio"]?.InnerText ?? "";
                        SelectCombo(CboDomTrangThai, sanNode["TrangThai"]?.InnerText ?? "Sẵn sàng");
                        TxtDomGhiChu.Text = sanNode["GhiChu"]?.InnerText ?? "";
                    }
                }
            }
        }

        private void CboDomFile_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded && CboDomFile.SelectedItem != null)
            {
                LoadDomView(CboDomFile.SelectedItem.ToString());
            }
        }

        private void BtnReloadDom_Click(object sender, RoutedEventArgs e)
        {
            if (CboDomFile.SelectedItem != null) LoadDomView(CboDomFile.SelectedItem.ToString());
        }

        private int SelectedCrudEngine => CboCrudEngine?.SelectedIndex ?? 0;

        private void CboCrudEngine_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            bool canEdit = SessionContext.CanEditXmlDom;
            int engine = SelectedCrudEngine;
            if (engine == 0)
            {
                TxtCrudEngineHint.Text = "Động cơ DOM (XmlDocument): CreateElement / SelectSingleNode / RemoveChild trên SanBong.xml";
                BtnDomAdd.IsEnabled = canEdit;
                BtnDomEdit.IsEnabled = canEdit;
                BtnDomDelete.IsEnabled = canEdit;
                if (CboDomFile.SelectedItem?.ToString() != "SanBong.xml") CboDomFile.SelectedItem = "SanBong.xml";
            }
            else if (engine == 1)
            {
                TxtCrudEngineHint.Text = "Động cơ LINQ to XML (XDocument): Add / SetElementValue / Remove + Query Syntax trên SanBong.xml";
                BtnDomAdd.IsEnabled = canEdit;
                BtnDomEdit.IsEnabled = canEdit;
                BtnDomDelete.IsEnabled = canEdit;
                if (CboDomFile.SelectedItem?.ToString() != "SanBong.xml") CboDomFile.SelectedItem = "SanBong.xml";
            }
            else
            {
                TxtCrudEngineHint.Text = "Động cơ DOM Attribute: GetElementsByTagName + GetAttribute + SetAttribute (@loaiSan, @trangThai) trên SanBong_Attr.xml";
                BtnDomAdd.IsEnabled = false;
                BtnDomEdit.IsEnabled = canEdit;
                BtnDomDelete.IsEnabled = false;
                CboDomFile.SelectedItem = "SanBong_Attr.xml";
            }
        }

        private void BtnDomAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanEditXmlDom) { AppEvents.ShowToast("Hạn chế phân quyền", "Chỉ Admin hoặc Quản lý mới được thêm node XML.", ToastKind.Warning); return; }
            if (!TryReadDomSan(out SanBong san)) return;
            try
            {
                if (SelectedCrudEngine == 1)
                {
                    _linqService.ThemSanBongLinq(san);
                    CboDomFile.SelectedItem = "SanBong.xml";
                    LoadDomView("SanBong.xml");
                    RefreshSyncGrid();
                    AppEvents.RaiseXmlStateChanged();
                    AppEvents.ShowToast("LINQ to XML Add() thành công", $"Đã thêm XElement <SanBong> #{san.MaSan} vào SanBong.xml bằng XDocument.");
                }
                else
                {
                    _domService.ThemSanBongXml(san);
                    CboDomFile.SelectedItem = "SanBong.xml";
                    LoadDomView("SanBong.xml");
                    RefreshSyncGrid();
                    AppEvents.RaiseXmlStateChanged();
                    AppEvents.ShowToast("DOM CreateElement thành công", $"Đã thêm node <SanBong> #{san.MaSan} vào SanBong.xml.");
                }
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi thêm XML", ex.Message, ToastKind.Error); }
        }

        private void BtnDomEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanEditXmlDom) { AppEvents.ShowToast("Hạn chế phân quyền", "Chỉ Admin hoặc Quản lý mới được sửa node XML.", ToastKind.Warning); return; }
            try
            {
                if (SelectedCrudEngine == 2)
                {
                    string ma = TxtDomMa.Text.Trim();
                    if (string.IsNullOrWhiteSpace(ma))
                    {
                        AppEvents.ShowToast("Nhập mã sân", "Chọn một node <SanBong> của SanBong_Attr.xml hoặc nhập maSan cần sửa thuộc tính.", ToastKind.Warning);
                        return;
                    }
                    string loai = (CboDomLoai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sân 5 người";
                    string tt = (CboDomTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sẵn sàng";
                    _domService.CapNhatThuocTinhSanBong(ma, loai, tt);
                    CboDomFile.SelectedItem = "SanBong_Attr.xml";
                    LoadDomView("SanBong_Attr.xml");
                    AppEvents.ShowToast("DOM SetAttribute thành công", $"Đã cập nhật @loaiSan='{loai}', @trangThai='{tt}' cho maSan=\"{ma}\" bằng GetElementsByTagName + SetAttribute.");
                    return;
                }

                if (!TryReadDomSan(out SanBong san)) return;
                if (SelectedCrudEngine == 1)
                {
                    _linqService.SuaSanBongLinq(san);
                    CboDomFile.SelectedItem = "SanBong.xml";
                    LoadDomView("SanBong.xml");
                    RefreshSyncGrid();
                    AppEvents.RaiseXmlStateChanged();
                    AppEvents.ShowToast("LINQ SetElementValue thành công", $"Đã cập nhật <SanBong> #{san.MaSan} trong SanBong.xml bằng XDocument.");
                }
                else
                {
                    _domService.SuaSanBongXml(san);
                    CboDomFile.SelectedItem = "SanBong.xml";
                    LoadDomView("SanBong.xml");
                    RefreshSyncGrid();
                    AppEvents.RaiseXmlStateChanged();
                    AppEvents.ShowToast("DOM Cập nhật thành công", $"Đã sửa node <SanBong> #{san.MaSan} trong SanBong.xml.");
                }
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi sửa XML", ex.Message, ToastKind.Error); }
        }

        private void BtnDomDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanEditXmlDom) { AppEvents.ShowToast("Hạn chế phân quyền", "Chỉ Admin hoặc Quản lý mới được xóa node XML.", ToastKind.Warning); return; }
            if (!int.TryParse(TxtDomMa.Text.Trim(), out int ma))
            { AppEvents.ShowToast("Nhập mã sân", "Vui lòng chọn hoặc nhập Mã sân cần xóa khỏi SanBong.xml.", ToastKind.Warning); return; }
            bool useLinq = SelectedCrudEngine == 1;
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa node XML",
                $"Bạn có chắc chắn muốn xóa phần tử <SanBong> có MaSan={ma} khỏi tệp SanBong.xml?",
                confirmText: "Xóa node XML",
                cancelText: "Hủy bỏ",
                kind: ConfirmDialogKind.Danger,
                detailNote: useLinq
                    ? "Thao tác này dùng LINQ to XML (XElement.Remove()), không xóa dữ liệu trong SQL Server."
                    : "Thao tác này dùng DOM (XmlNode.RemoveChild()), không xóa dữ liệu trong SQL Server.")) return;
            try
            {
                if (useLinq) _linqService.XoaSanBongLinq(ma);
                else _domService.XoaSanBongXml(ma);

                CboDomFile.SelectedItem = "SanBong.xml";
                LoadDomView("SanBong.xml");
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast(
                    useLinq ? "LINQ Remove() thành công" : "DOM RemoveChild thành công",
                    $"Đã xóa node <SanBong> #{ma} khỏi SanBong.xml.",
                    ToastKind.Info);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi xóa XML", ex.Message, ToastKind.Error); }
        }

        private bool TryReadDomSan(out SanBong san)
        {
            san = null;
            if (!int.TryParse(TxtDomMa.Text.Trim(), out int ma) || ma <= 0 ||
                string.IsNullOrWhiteSpace(TxtDomTen.Text) ||
                !AppEvents.ParseMoney(TxtDomGia.Text, out decimal gia) || gia <= 0)
            {
                AppEvents.ShowToast("Dữ liệu DOM chưa hợp lệ", "Nhập Mã sân (>0), Tên sân và Đơn giá (>0).", ToastKind.Warning);
                return false;
            }
            san = new SanBong
            {
                MaSan = ma,
                TenSan = TxtDomTen.Text.Trim(),
                LoaiSan = (CboDomLoai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sân 5 người",
                DonGiaTheoGio = gia,
                TrangThai = (CboDomTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sẵn sàng",
                GhiChu = TxtDomGhiChu.Text.Trim()
            };
            return true;
        }

        private void ChipXPath_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string expr)
            {
                CboDomFile.SelectedItem = "SanBong.xml";
                TxtXPathQuery.Text = expr;
                ExecuteXPath(expr);
            }
        }

        private void ChipXPathAttr_Click(object sender, RoutedEventArgs e)
        {
            CboDomFile.SelectedItem = "SanBong_Attr.xml";
            const string expr = "//SanBong[@loaiSan='Sân 7 người']";
            TxtXPathQuery.Text = expr;
            ExecuteXPath(expr);
        }

        private void ChipDomTagName_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CboDomFile.SelectedItem = "SanBong_Attr.xml";
                DataTable dt = _domService.DocSanBongThuocTinh();
                DgXPathResult.ItemsSource = dt.DefaultView;
                TxtXPathCount.Text = $"GetElementsByTagName + GetAttribute: {dt.Rows.Count} sân";
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi đọc thuộc tính DOM", ex.Message, ToastKind.Error);
            }
        }

        private void ChipLinqQuery_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CboDomFile.SelectedItem = "SanBong.xml";
                DataTable dt = _linqService.TimKiemSanBongQuerySyntax("Tất cả", 0);
                DgXPathResult.ItemsSource = dt.DefaultView;
                TxtXPathCount.Text = $"LINQ Query Syntax (from...orderby DonGia desc): {dt.Rows.Count} sân";
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi LINQ Query Syntax", ex.Message, ToastKind.Error);
            }
        }

        private void BtnRunXPath_Click(object sender, RoutedEventArgs e) => ExecuteXPath(TxtXPathQuery.Text);

        private void ExecuteXPath(string expr)
        {
            try
            {
                DataTable dt = _domService.TimKiemXPath(CurrentDomFilePath, expr);
                DgXPathResult.ItemsSource = dt.DefaultView;
                bool isScalar = dt.Columns.Contains("BieuThucXPath") && dt.Rows.Count == 1;
                TxtXPathCount.Text = isScalar
                    ? $"Giá trị hàm XPath: {dt.Rows[0]["GiaTri"]}"
                    : $"{dt.Rows.Count} kết quả khớp";
            }
            catch (Exception ex)
            {
                TxtXPathCount.Text = "Lỗi cú pháp XPath";
                AppEvents.ShowToast("Lỗi XPath", ex.Message, ToastKind.Error);
            }
        }

        // ============================================================
        // TAB 2: XSD 7/7 & DTD LIVE SANDBOX
        // ============================================================
        private bool IsDtdMode => CboValMode.SelectedIndex == 1;
        private string SelectedValTable => CboValTable.SelectedItem?.ToString() ?? "SanBong";

        public void LoadInvalidXsdSampleAndValidate()
        {
            CboValMode.SelectedIndex = 0;
            CboValTable.SelectedItem = "SanBong";
            LoadValidationSample("SanBong", true);
            RunLiveValidation();
        }

        private void LoadValidationSample(string tableName, bool loadInvalid)
        {
            string xmlPath = IsDtdMode
                ? AppPaths.GetXmlPath("SanBong_Dtd")
                : (loadInvalid ? AppPaths.GetXmlPath("SanBong_Loi") : AppPaths.GetXmlPath(tableName));

            TxtSandboxXml.Text = File.Exists(xmlPath) ? File.ReadAllText(xmlPath) : "<!-- Không tìm thấy tập tin mẫu -->";
            LoadActiveSchemaPreview();
            RunLiveValidation();
        }

        private void LoadActiveSchemaPreview()
        {
            string schemaPath = IsDtdMode ? AppPaths.GetDtdPath("SanBong") : AppPaths.GetXsdPath(SelectedValTable);
            TxtSchemaPreviewTitle.Text = $"Lược đồ đối chiếu ({Path.GetFileName(schemaPath)})";
            _lastSchemaContent = File.Exists(schemaPath) ? File.ReadAllText(schemaPath) : "<!-- Không tìm thấy tập tin lược đồ -->";
            RenderHighlighted(RtbSchemaPreview, _lastSchemaContent);
        }

        private void RunLiveValidation()
        {
            XsdValidationResult res = IsDtdMode
                ? _xsdService.KiemTraDtd(TxtSandboxXml.Text, isFilePath: false, dtdBaseFolder: AppPaths.XmlFolder)
                : _xsdService.KiemTraNoiDungXml(TxtSandboxXml.Text, AppPaths.GetXsdPath(SelectedValTable));

            ShowValidationResult(res);
        }

        private void ShowValidationResult(XsdValidationResult res)
        {
            TxtValSummary.Text = res.Summary;
            ValResultBanner.SetResourceReference(Border.BackgroundProperty, res.IsValid ? "PrimarySoftBrush" : "DangerSoftBrush");
            ValResultBanner.SetResourceReference(Border.BorderBrushProperty, res.IsValid ? "PrimaryBrush" : "DangerBrush");
            ValResultIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, res.IsValid ? "PrimaryBrush" : "DangerBrush");
            TxtValSummary.SetResourceReference(TextBlock.ForegroundProperty, res.IsValid ? "PrimaryTextOnSoftBrush" : "DangerTextOnSoftBrush");
            if (Application.Current?.TryFindResource(res.IsValid ? "IconShieldCheck" : "IconShieldAlert") is Geometry g)
            {
                ValResultIcon.Data = g;
            }

            LstValErrors.Items.Clear();
            if (res.IsValid)
            {
                LstValErrors.Items.Add($"[OK] Không phát hiện lỗi cú pháp hoặc vi phạm lược đồ ({res.Mode}).");
            }
            else
            {
                foreach (string err in res.Errors) LstValErrors.Items.Add(err);
            }
        }

        private void CboValMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            CboValTable.IsEnabled = !IsDtdMode;
            LoadValidationSample(SelectedValTable, false);
        }

        private void CboValTable_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded && !IsDtdMode) LoadValidationSample(SelectedValTable, false);
        }

        private void BtnLoadValidSample_Click(object sender, RoutedEventArgs e)
        {
            CboValMode.SelectedIndex = 0;
            LoadValidationSample(SelectedValTable, false);
        }

        private void BtnLoadInvalidSample_Click(object sender, RoutedEventArgs e) => LoadInvalidXsdSampleAndValidate();

        private void BtnLoadAttrSample_Click(object sender, RoutedEventArgs e)
        {
            CboValMode.SelectedIndex = 0;
            CboValTable.SelectedItem = "SanBong_Attr";
            LoadValidationSample("SanBong_Attr", false);
        }

        private void BtnLoadDtdSample_Click(object sender, RoutedEventArgs e)
        {
            CboValMode.SelectedIndex = 1;
            LoadValidationSample("SanBong", false);
        }

        private void BtnValidateSandbox_Click(object sender, RoutedEventArgs e) => RunLiveValidation();

        private void BtnValidateAll7Xsd_Click(object sender, RoutedEventArgs e)
        {
            LstValErrors.Items.Clear();
            var allowedTables = XmlSyncService.DanhSachBang.Where(XmlSyncService.CanAccessTable).ToArray();
            int passed = 0;
            foreach (string tbl in allowedTables)
            {
                var r = _xsdService.KiemTraHopLe(AppPaths.GetXmlPath(tbl), AppPaths.GetXsdPath(tbl));
                if (r.IsValid)
                {
                    passed++;
                    LstValErrors.Items.Add($"[PASS] {tbl}.xml ↔ {tbl}.xsd (0 lỗi)");
                }
                else
                {
                    LstValErrors.Items.Add($"[FAIL] {tbl}.xml — {r.Errors.Count} lỗi: {r.Errors.FirstOrDefault()}");
                }
            }
            bool allOk = passed == allowedTables.Length;
            TxtValSummary.Text = allOk
                ? $"KIỂM ĐỊNH TOÀN BỘ {passed}/{allowedTables.Length} BẢNG HỢP LỆ THEO XSD (0 lỗi)."
                : $"PHÁT HIỆN LỖI: Chỉ đạt {passed}/{allowedTables.Length} bảng hợp lệ theo XSD.";
            ValResultBanner.SetResourceReference(Border.BackgroundProperty, allOk ? "PrimarySoftBrush" : "DangerSoftBrush");
            ValResultBanner.SetResourceReference(Border.BorderBrushProperty, allOk ? "PrimaryBrush" : "DangerBrush");
            ValResultIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, allOk ? "PrimaryBrush" : "DangerBrush");
            TxtValSummary.SetResourceReference(TextBlock.ForegroundProperty, allOk ? "PrimaryTextOnSoftBrush" : "DangerTextOnSoftBrush");
            if (Application.Current?.TryFindResource(allOk ? "IconShieldCheck" : "IconShieldAlert") is Geometry gBatch)
            {
                ValResultIcon.Data = gBatch;
            }
            AppEvents.ShowToast("Kiểm định 7 bảng XSD", TxtValSummary.Text, allOk ? ToastKind.Success : ToastKind.Warning);
        }

        // ============================================================
        // TAB 3: XSLT & XML+CSS
        // ============================================================
        private void CboXsltTemplate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            CboXsltInvoiceId.IsEnabled = CboXsltTemplate.SelectedIndex == 3;
            LoadSelectedXsltSource();
            if (CboXsltTemplate.SelectedIndex == 4)
            {
                RunSelectedXslt(false);
            }
        }

        private void LoadSelectedXsltSource()
        {
            int idx = Math.Max(0, Math.Min(4, CboXsltTemplate.SelectedIndex));
            if (idx == 4)
            {
                _isCssPreviewMode = true;
                string cssPath = Path.Combine(AppPaths.XmlFolder, "SanBong.css");
                TxtXsltSourceHeader.Text = "Tập tin định kiểu CSS — SanBong.css";
                TxtXsltLeftBadge.Text = "CSS 3";
                _lastXsltSource = File.Exists(cssPath) ? File.ReadAllText(cssPath) : "/* Không tìm thấy SanBong.css */";
                RenderHighlighted(RtbXsltSource, _lastXsltSource);
                return;
            }

            _isCssPreviewMode = false;
            string[] names = { "DanhSachSanBong", "DanhSachPhieuDatSan", "BaoCaoDoanhThu", "HoaDonThanhToan" };
            string path = AppPaths.GetXsltPath(names[idx]);
            TxtXsltSourceHeader.Text = $"Mã nguồn XSLT — {names[idx]}.xslt";
            TxtXsltLeftBadge.Text = "XSLT 1.0";
            _lastXsltSource = File.Exists(path) ? File.ReadAllText(path) : "<!-- Không tìm thấy mẫu XSLT -->";
            RenderHighlighted(RtbXsltSource, _lastXsltSource);
        }

        private void BtnRunXslt_Click(object sender, RoutedEventArgs e) => RunSelectedXslt(true);

        private void RunSelectedXslt(bool showToast)
        {
            try
            {
                int idx = Math.Max(0, Math.Min(4, CboXsltTemplate.SelectedIndex));
                if (idx == 4)
                {
                    _isCssPreviewMode = true;
                    string xmlCssPath = AppPaths.GetXmlPath("SanBong_Css");
                    _lastGeneratedHtmlPath = xmlCssPath;
                    BtnOpenHtmlBrowser.IsEnabled = File.Exists(xmlCssPath);
                    TxtXsltHtmlHeader.Text = "Tài liệu XML liên kết CSS — SanBong_Css.xml";
                    TxtXsltRightBadge.Text = "XML + CSS";
                    _lastXsltHtml = File.Exists(xmlCssPath) ? File.ReadAllText(xmlCssPath) : "";
                    RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
                    if (showToast)
                    {
                        OpenLocalHttpRoute("/xml/SanBong_Css.xml", "XML + CSS");
                    }
                    return;
                }

                _isCssPreviewMode = false;
                if (idx == 2 && !SessionContext.CanExportRevenueReport)
                {
                    if (showToast)
                        AppEvents.ShowToast("Hạn chế phân quyền", "Mẫu Báo cáo doanh thu (BaoCaoDoanhThu.xslt) chỉ dành cho Admin và Quản lý.", ToastKind.Warning);
                    return;
                }
                string htmlPath;
                switch (idx)
                {
                    case 0: htmlPath = _xsltService.XuatDanhSachSanBongHtml(); break;
                    case 1: htmlPath = _xsltService.XuatDanhSachPhieuDatSanHtml(); break;
                    case 2: htmlPath = _xsltService.XuatBaoCaoDoanhThuHtml(); break;
                    default:
                        int maHd = CboXsltInvoiceId.SelectedValue != null ? Convert.ToInt32(CboXsltInvoiceId.SelectedValue) : 1;
                        htmlPath = _xsltService.XuatHoaDonThanhToanHtml(maHd);
                        break;
                }
                _lastGeneratedHtmlPath = htmlPath;
                BtnOpenHtmlBrowser.IsEnabled = File.Exists(htmlPath);
                TxtXsltHtmlHeader.Text = $"Kết quả HTML5 — {Path.GetFileName(htmlPath)}";
                TxtXsltRightBadge.Text = "HTML5 OUTPUT";
                _lastXsltHtml = File.Exists(htmlPath) ? File.ReadAllText(htmlPath) : "";
                RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
                if (showToast)
                {
                    _xsltService.MoTrongTrinhDuyet(htmlPath);
                    AppEvents.ShowToast("Chuyển đổi XSLT → HTML thành công", $"Đã xuất '{Path.GetFileName(htmlPath)}' và tự động mở trên Microsoft Edge.");
                }
            }
            catch (Exception ex)
            {
                if (showToast) AppEvents.ShowToast("Lỗi chuyển đổi XSLT", ex.Message, ToastKind.Error);
            }
        }

        private void BtnRunAllXslt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var exported = new List<string>
                {
                    _xsltService.XuatDanhSachSanBongHtml(),
                    _xsltService.XuatDanhSachPhieuDatSanHtml()
                };
                if (SessionContext.CanExportRevenueReport)
                {
                    exported.Add(_xsltService.XuatBaoCaoDoanhThuHtml());
                }
                int maHd = CboXsltInvoiceId.SelectedValue != null ? Convert.ToInt32(CboXsltInvoiceId.SelectedValue) : 1;
                string last = _xsltService.XuatHoaDonThanhToanHtml(maHd);
                exported.Add(last);

                _isCssPreviewMode = false;
                _lastGeneratedHtmlPath = last;
                BtnOpenHtmlBrowser.IsEnabled = true;
                TxtXsltRightBadge.Text = "HTML5 OUTPUT";
                _lastXsltHtml = File.ReadAllText(last);
                RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
                EdgeLauncher.OpenManyInEdge(exported);
                AppEvents.ShowToast($"Đã xuất {exported.Count} mẫu XSLT", $"Lưu tại thư mục Reports và đã mở tất cả trên Microsoft Edge.");
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xuất tất cả XSLT", ex.Message, ToastKind.Error);
            }
        }

        private void BtnOpenHtmlBrowser_Click(object sender, RoutedEventArgs e)
        {
            if (_isCssPreviewMode)
            {
                OpenLocalHttpRoute("/xml/SanBong_Css.xml", "XML + CSS");
                return;
            }
            if (!string.IsNullOrWhiteSpace(_lastGeneratedHtmlPath))
            {
                _xsltService.MoTrongTrinhDuyet(_lastGeneratedHtmlPath);
            }
        }

        // ============================================================
        // TAB 4: WEB XML (JS DOM & AJAX) & RSS 2.0 READER
        // ============================================================
        private void OpenLocalHttpRoute(string relativeRoute, string label)
        {
            try
            {
                string baseUrl = LocalXmlHttpServer.Instance.EnsureStarted();
                string url = baseUrl + relativeRoute;
                TxtLocalHttpStatus.Text = $"Máy chủ HTTP cục bộ đang chạy tại {baseUrl} — Đã mở {url} trên Microsoft Edge";
                EdgeLauncher.OpenInEdge(url);
                AppEvents.ShowToast($"Đã mở {label} trên Microsoft Edge", $"Đang tải {url} (không bị chặn CORS file:///).", ToastKind.Info);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi mở trình duyệt HTTP cục bộ", ex.Message, ToastKind.Error);
            }
        }

        private void BtnOpenJsAjaxDemo_Click(object sender, RoutedEventArgs e) =>
            OpenLocalHttpRoute("/demo-js", "Trình xem JS XML DOM & AJAX");

        private void BtnOpenXmlCssDemo_Click(object sender, RoutedEventArgs e) =>
            OpenLocalHttpRoute("/xml/SanBong_Css.xml", "XML + CSS");

        private void CboRssPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            if (CboRssPreset.SelectedItem is ComboBoxItem item && item.Tag is string preset)
            {
                TxtRssUrl.Text = preset;
            }
        }

        private async void LoadOfflineRssInitial()
        {
            try
            {
                RssFeedResult res = await _rssService.LayTinRssAsync(RssFootballService.OfflinePresetKey);
                BindRssResult(res);
            }
            catch { }
        }

        private async void BtnLoadRss_Click(object sender, RoutedEventArgs e)
        {
            BtnLoadRss.IsEnabled = false;
            TxtRssStatus.Text = "Đang tải và phân tích cấu trúc XML RSS 2.0...";
            try
            {
                RssFeedResult res = await _rssService.LayTinRssAsync(TxtRssUrl.Text);
                BindRssResult(res);
                AppEvents.ShowToast(
                    res.IsOfflineFallback ? "Đã nạp mẫu RSS 2.0 cục bộ" : "Tải RSS 2.0 trực tuyến thành công",
                    res.StatusMessage,
                    res.IsOfflineFallback ? ToastKind.Info : ToastKind.Success);
            }
            catch (Exception ex)
            {
                TxtRssStatus.Text = "Lỗi đọc RSS 2.0: " + ex.Message;
                AppEvents.ShowToast("Lỗi đọc RSS 2.0", ex.Message, ToastKind.Error);
            }
            finally
            {
                BtnLoadRss.IsEnabled = true;
            }
        }

        private void BindRssResult(RssFeedResult res)
        {
            if (res == null) return;
            int cdataCount = res.Items.Count(x => x.HasCData);
            TxtRssChannelHeader.Text = $"{res.ChannelTitle} ({res.Items.Count} tin • {cdataCount} mục CDATA)";
            TxtRssStatus.Text = res.StatusMessage;
            LstRssItems.ItemsSource = res.Items;
            BtnOpenRssArticle.IsEnabled = false;
            RenderHighlighted(RtbRssRawXml, res.RawXml ?? "");
        }

        private void LstRssItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = LstRssItems.SelectedItem as RssFeedItem;
            BtnOpenRssArticle.IsEnabled = item != null &&
                (item.Link?.StartsWith("http://", StringComparison.OrdinalIgnoreCase) == true ||
                 item.Link?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true);
        }

        private void BtnOpenRssArticle_Click(object sender, RoutedEventArgs e)
        {
            if (LstRssItems.SelectedItem is RssFeedItem item && !string.IsNullOrWhiteSpace(item.Link))
            {
                try
                {
                    EdgeLauncher.OpenInEdge(item.Link);
                }
                catch (Exception ex)
                {
                    AppEvents.ShowToast("Không thể mở liên kết bài viết", ex.Message, ToastKind.Error);
                }
            }
        }

        private static void SelectCombo(ComboBox cbo, string text)
        {
            foreach (object item in cbo.Items)
            {
                if (string.Equals((item as ComboBoxItem)?.Content?.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    cbo.SelectedItem = item;
                    return;
                }
            }
        }

        // ============================================================
        // TAB 4: 3-TIER RBAC MATRIX & XML DIRECTORY SHORTCUTS
        // ============================================================
        private class RoleMatrixRow
        {
            public string ChucNang { get; set; }
            public string Admin { get; set; }
            public string QuanLy { get; set; }
            public string NhanVien { get; set; }
            public string HienTai { get; set; }
        }

        private void PopulateRoleMatrix()
        {
            string Perm(bool ok) => ok ? "✓ Cho phép" : "✕ Khóa";
            var rows = new List<RoleMatrixRow>
            {
                new RoleMatrixRow { ChucNang = "Lịch đặt sân & POS / In Hóa đơn XSLT", Admin = "✓", QuanLy = "✓", NhanVien = "✓", HienTai = "✓ Cho phép" },
                new RoleMatrixRow { ChucNang = "Thêm / Sửa Khách hàng", Admin = "✓", QuanLy = "✓", NhanVien = "✓", HienTai = "✓ Cho phép" },
                new RoleMatrixRow { ChucNang = "Xóa Khách hàng", Admin = "✓", QuanLy = "✓", NhanVien = "✕", HienTai = Perm(SessionContext.CanDeleteCustomer) },
                new RoleMatrixRow { ChucNang = "Thêm / Sửa / Xóa Sân bóng & Dịch vụ", Admin = "✓", QuanLy = "✓", NhanVien = "Xem", HienTai = Perm(SessionContext.CanManageCatalog) },
                new RoleMatrixRow { ChucNang = "Quản trị Tài khoản (Tab Tài khoản)", Admin = "✓", QuanLy = "✕", NhanVien = "✕", HienTai = Perm(SessionContext.CanManageAccounts) },
                new RoleMatrixRow { ChucNang = "Thống kê Doanh thu & LINQ to XML", Admin = "✓", QuanLy = "✓", NhanVien = "✕", HienTai = Perm(SessionContext.CanViewAnalytics) },
                new RoleMatrixRow { ChucNang = "Báo cáo doanh thu XSLT", Admin = "✓", QuanLy = "✓", NhanVien = "✕", HienTai = Perm(SessionContext.CanExportRevenueReport) },
                new RoleMatrixRow { ChucNang = "XML Studio: Bảng TaiKhoan.xml", Admin = "✓", QuanLy = "✕", NhanVien = "✕", HienTai = Perm(SessionContext.CanAccessTaiKhoanXml) },
                new RoleMatrixRow { ChucNang = "XML Studio: Nhập XML → SQL (Upsert)", Admin = "✓", QuanLy = "✓", NhanVien = "✕", HienTai = Perm(SessionContext.CanImportXmlToSql) },
                new RoleMatrixRow { ChucNang = "XML Studio: DOM / LINQ / Attribute Sửa XML", Admin = "✓", QuanLy = "✓", NhanVien = "Xem", HienTai = Perm(SessionContext.CanEditXmlDom) },
                new RoleMatrixRow { ChucNang = "XML Studio: XPath, XSD/DTD, XSLT/CSS, RSS & JS", Admin = "✓", QuanLy = "✓", NhanVien = "✓", HienTai = "✓ Cho phép" }
            };
            DgRoleMatrix.ItemsSource = rows;
        }

        private void OpenFolderSafe(string path)
        {
            try { AppPaths.EnsureDirectories(); Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi mở thư mục", ex.Message, ToastKind.Error); }
        }

        private void BtnOpenXmlDir_Click(object sender, RoutedEventArgs e) => OpenFolderSafe(AppPaths.XmlFolder);
        private void BtnOpenXsdDir_Click(object sender, RoutedEventArgs e) => OpenFolderSafe(AppPaths.XsdFolder);
        private void BtnOpenXsltDir_Click(object sender, RoutedEventArgs e) => OpenFolderSafe(AppPaths.XsltFolder);
        private void BtnOpenHtmlDir_Click(object sender, RoutedEventArgs e) => OpenFolderSafe(AppPaths.HtmlFolder);
    }
}
