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
        private readonly XsdValidationService _xsdService = new XsdValidationService();
        private readonly XsltTransformService _xsltService = new XsltTransformService();
        private readonly RssFootballService _rssService = new RssFootballService();
        private readonly HoaDonDal _hoaDonDal = new HoaDonDal();

        private string _lastSyncXmlContent = "";
        private string _lastDomXmlContent = "";
        private string _lastSchemaContent = "";
        private string _lastXsltSource = "";
        private string _lastXsltHtml = "";
        private string _lastGeneratedHtmlPath = "";
        private string _lastRssRawXml = "";
        private bool _isLoaded;

        public XmlStudioView()
        {
            InitializeComponent();
            Loaded += XmlStudioView_Loaded;
            ThemeManager.ThemeChanged += OnThemeChanged;
            Unloaded += (s, e) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        public void SelectTab(int index)
        {
            if (index >= 0 && index < XmlStudioTabs.Items.Count)
            {
                XmlStudioTabs.SelectedIndex = index;
            }
        }

        private void OnThemeChanged(bool isDark)
        {
            if (!_isLoaded) return;
            RenderHighlighted(RtbSyncPreview, _lastSyncXmlContent);
            RenderHighlighted(RtbDomXml, _lastDomXmlContent);
            RenderHighlighted(RtbSchemaPreview, _lastSchemaContent);
            RenderHighlighted(RtbXsltSource, _lastXsltSource);
            RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
            RenderHighlighted(RtbRssRawXml, _lastRssRawXml);
        }

        private void XmlStudioView_Loaded(object sender, RoutedEventArgs e)
        {
            // Populate table selectors (ẩn TaiKhoan đối với vai trò Nhân viên)
            CboDomFile.Items.Clear();
            CboValTable.Items.Clear();
            foreach (string t in XmlSyncService.DanhSachBang)
            {
                if (!XmlSyncService.CanAccessTable(t)) continue;
                CboDomFile.Items.Add(t + ".xml");
                CboValTable.Items.Add(t);
            }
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

            TxtRssUrl.Text = _rssService.DefaultFeedUrl;
            ShowRssEmptyPrompt();
            _isLoaded = true;

            RefreshSyncGrid();
            LoadDomView("SanBong.xml");
            LoadValidationSample("SanBong", false);
            LoadSelectedXsltSource();
            RunSelectedXslt(false);
        }

        private static void RenderHighlighted(RichTextBox rtb, string content)
        {
            rtb.Document = XmlSyntaxHighlighter.BuildHighlightedDocument(content ?? "", ThemeManager.IsDark);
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
                TxtSyncPreviewTitle.Text = "Truy cập bị giới hạn (Chỉ Quản lý)";
                _lastSyncXmlContent = "<!-- Chỉ tài khoản Quản lý mới được xem nội dung TaiKhoan.xml -->";
                TxtSyncPreviewMeta.Text = "Đã khóa theo phân quyền";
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
                var res = _syncService.XuatBangSangXml(tbl, ChkWriteSchema.IsChecked == true);
                TxtSyncLog.Text = res.Message;
                PreviewSyncFile(res.FilePath);
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast("Xuất SQL → XML thành công", res.Message);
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
                AppEvents.ShowToast($"Xuất {results.Count} bảng thành công", TxtSyncLog.Text);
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
                AppEvents.ShowToast("SQL FOR XML AUTO thành công", TxtSyncLog.Text, ToastKind.Info);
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
                AppEvents.ShowToast("Không có quyền truy cập", "Chỉ tài khoản Quản lý mới được xem TaiKhoan.xml.", ToastKind.Warning);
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
                if (string.Equals(Path.GetFileName(path), "SanBong.xml", StringComparison.OrdinalIgnoreCase))
                {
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
            string header;
            bool isLeafElement = node.ChildNodes.Count == 1 && node.FirstChild.NodeType == XmlNodeType.Text;
            if (isLeafElement)
            {
                header = $"<{node.Name}> {node.InnerText}";
            }
            else if (node.Name == "SanBong" && node["MaSan"] != null && node["TenSan"] != null)
            {
                header = $"<SanBong> #{node["MaSan"].InnerText} — {node["TenSan"].InnerText} ({node["TrangThai"]?.InnerText})";
            }
            else
            {
                int childElements = node.ChildNodes.Cast<XmlNode>().Count(n => n.NodeType == XmlNodeType.Element);
                header = childElements > 0 ? $"<{node.Name}> ({childElements} phần tử)" : $"<{node.Name}/>";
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
                    TxtDomMa.Text = sanNode["MaSan"]?.InnerText ?? "";
                    TxtDomTen.Text = sanNode["TenSan"]?.InnerText ?? "";
                    SelectCombo(CboDomLoai, sanNode["LoaiSan"]?.InnerText ?? "Sân 5 người");
                    TxtDomGia.Text = sanNode["DonGiaTheoGio"]?.InnerText ?? "";
                    SelectCombo(CboDomTrangThai, sanNode["TrangThai"]?.InnerText ?? "Sẵn sàng");
                    TxtDomGhiChu.Text = sanNode["GhiChu"]?.InnerText ?? "";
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

        private void BtnDomAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadDomSan(out SanBong san)) return;
            try
            {
                _domService.ThemSanBongXml(san);
                CboDomFile.SelectedItem = "SanBong.xml";
                LoadDomView("SanBong.xml");
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast("DOM CreateElement thành công", $"Đã thêm node <SanBong> #{san.MaSan} vào SanBong.xml.");
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi DOM Thêm", ex.Message, ToastKind.Error); }
        }

        private void BtnDomEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadDomSan(out SanBong san)) return;
            try
            {
                _domService.SuaSanBongXml(san);
                CboDomFile.SelectedItem = "SanBong.xml";
                LoadDomView("SanBong.xml");
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast("DOM Cập nhật thành công", $"Đã sửa node <SanBong> #{san.MaSan} trong SanBong.xml.");
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi DOM Sửa", ex.Message, ToastKind.Error); }
        }

        private void BtnDomDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtDomMa.Text.Trim(), out int ma))
            { AppEvents.ShowToast("Nhập mã sân", "Vui lòng chọn hoặc nhập Mã sân cần xóa khỏi SanBong.xml.", ToastKind.Warning); return; }
            if (MessageBox.Show($"Bạn có chắc muốn xóa phần tử <SanBong> có MaSan={ma} khỏi SanBong.xml?",
                "Xác nhận xóa node XML", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                _domService.XoaSanBongXml(ma);
                CboDomFile.SelectedItem = "SanBong.xml";
                LoadDomView("SanBong.xml");
                RefreshSyncGrid();
                AppEvents.RaiseXmlStateChanged();
                AppEvents.ShowToast("DOM RemoveChild thành công", $"Đã xóa node <SanBong> #{ma} khỏi SanBong.xml.", ToastKind.Info);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi DOM Xóa", ex.Message, ToastKind.Error); }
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
        // TAB 3: XSLT STUDIO & RSS 2.0
        // ============================================================
        private void CboXsltTemplate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            CboXsltInvoiceId.IsEnabled = CboXsltTemplate.SelectedIndex == 3;
            LoadSelectedXsltSource();
        }

        private void LoadSelectedXsltSource()
        {
            string[] names = { "DanhSachSanBong", "DanhSachPhieuDatSan", "BaoCaoDoanhThu", "HoaDonThanhToan" };
            int idx = Math.Max(0, Math.Min(3, CboXsltTemplate.SelectedIndex));
            string path = AppPaths.GetXsltPath(names[idx]);
            _lastXsltSource = File.Exists(path) ? File.ReadAllText(path) : "<!-- Không tìm thấy mẫu XSLT -->";
            RenderHighlighted(RtbXsltSource, _lastXsltSource);
        }

        private void BtnRunXslt_Click(object sender, RoutedEventArgs e) => RunSelectedXslt(true);

        private void RunSelectedXslt(bool showToast)
        {
            try
            {
                int idx = Math.Max(0, Math.Min(3, CboXsltTemplate.SelectedIndex));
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
                _lastXsltHtml = File.Exists(htmlPath) ? File.ReadAllText(htmlPath) : "";
                RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
                if (showToast)
                {
                    AppEvents.ShowToast("Chuyển đổi XSLT → HTML thành công", $"Đã xuất '{Path.GetFileName(htmlPath)}'.");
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
                _xsltService.XuatDanhSachSanBongHtml();
                _xsltService.XuatDanhSachPhieuDatSanHtml();
                _xsltService.XuatBaoCaoDoanhThuHtml();
                int maHd = CboXsltInvoiceId.SelectedValue != null ? Convert.ToInt32(CboXsltInvoiceId.SelectedValue) : 1;
                string last = _xsltService.XuatHoaDonThanhToanHtml(maHd);
                _lastGeneratedHtmlPath = last;
                BtnOpenHtmlBrowser.IsEnabled = true;
                _lastXsltHtml = File.ReadAllText(last);
                RenderHighlighted(RtbXsltHtmlOutput, _lastXsltHtml);
                AppEvents.ShowToast("Đã xuất toàn bộ 4 mẫu XSLT", $"Lưu tại thư mục Reports ({Path.GetFileName(last)}...).");
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xuất tất cả XSLT", ex.Message, ToastKind.Error);
            }
        }

        private void BtnOpenHtmlBrowser_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_lastGeneratedHtmlPath))
            {
                _xsltService.MoTrongTrinhDuyet(_lastGeneratedHtmlPath);
            }
        }

        private void ShowRssEmptyPrompt()
        {
            RssCardsPanel.Children.Clear();
            var hint = new Border
            {
                Padding = new Thickness(16),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 6, 0, 0)
            };
            hint.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
            hint.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");
            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var t1 = new TextBlock { Text = "Đọc tin thể thao / bóng đá trực tiếp từ RSS 2.0", FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
            t1.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            var t2 = new TextBlock { Text = "Bấm 'Tải RSS' để tải XML thực tế từ VnExpress, hiển thị thẻ tin tức và bật 'Xem XML gốc' để xem cấu trúc <rss> / <item>.", FontSize = 12, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            t2.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            sp.Children.Add(t1);
            sp.Children.Add(t2);
            hint.Child = sp;
            RssCardsPanel.Children.Add(hint);
        }

        private async void BtnLoadRss_Click(object sender, RoutedEventArgs e)
        {
            BtnLoadRss.IsEnabled = false;
            BtnLoadRss.Content = "Đang tải...";
            string url = TxtRssUrl.Text.Trim();
            try
            {
                RssFetchResult res = await Task.Run(() => _rssService.DocTinRssThucTe(url, 15));
                TxtRssChannelMeta.Text = $"{res.ChannelTitle} • {res.Items.Count} tin XML thực tế";
                _lastRssRawXml = res.RawXml;
                RenderHighlighted(RtbRssRawXml, _lastRssRawXml);
                RenderRssCards(res.Items);
                AppEvents.ShowToast("Tải RSS XML thành công", $"Đã đọc {res.Items.Count} bài viết từ {res.ChannelTitle}.");
            }
            catch (Exception ex)
            {
                TxtRssChannelMeta.Text = "Lỗi tải nguồn RSS: " + ex.Message;
                AppEvents.ShowToast("Không thể tải RSS", ex.Message, ToastKind.Warning);
            }
            finally
            {
                BtnLoadRss.IsEnabled = true;
                BtnLoadRss.Content = "Tải RSS";
            }
        }

        private void RenderRssCards(List<RssTinTuc> items)
        {
            RssCardsPanel.Children.Clear();
            foreach (var item in items)
            {
                var card = new Border
                {
                    Margin = new Thickness(0, 0, 4, 8),
                    Padding = new Thickness(12, 10, 12, 10),
                    CornerRadius = new CornerRadius(9),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                card.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");

                var stack = new StackPanel();
                var title = new TextBlock
                {
                    Text = item.TieuDe,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                };
                title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                stack.Children.Add(title);

                var date = new TextBlock { Text = item.NgayDang, FontSize = 11, Margin = new Thickness(0, 3, 0, 4) };
                date.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryBrush");
                stack.Children.Add(date);

                var desc = new TextBlock
                {
                    Text = item.MoTa,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    MaxHeight = 40,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                desc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                stack.Children.Add(desc);

                card.Child = stack;
                string link = item.DuongDan;
                card.MouseLeftButtonUp += (s, ev) =>
                {
                    if (RssFootballService.IsSafeHttpUrl(link))
                    {
                        try { Process.Start(new ProcessStartInfo { FileName = link, UseShellExecute = true }); } catch { }
                    }
                    else
                    {
                        AppEvents.ShowToast("Liên kết không hợp lệ", "Chỉ mở liên kết HTTP/HTTPS an toàn.", ToastKind.Warning);
                    }
                };
                RssCardsPanel.Children.Add(card);
            }
        }

        private void ChkShowRawRss_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;
            bool showRaw = ChkShowRawRss.IsChecked == true;
            RssCardsScroll.Visibility = showRaw ? Visibility.Collapsed : Visibility.Visible;
            RtbRssRawXml.Visibility = showRaw ? Visibility.Visible : Visibility.Collapsed;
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
    }
}
