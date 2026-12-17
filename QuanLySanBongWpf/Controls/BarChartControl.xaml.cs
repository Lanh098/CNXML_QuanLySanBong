using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Controls
{
    public partial class BarChartControl : UserControl
    {
        private List<ChartBarItem> _items = new List<ChartBarItem>();
        private bool _isHorizontal;
        private string _accentResourceKey = "PrimaryBrush";

        public BarChartControl()
        {
            InitializeComponent();
            SizeChanged += (s, e) => RenderChart();
            ThemeManager.ThemeChanged += OnThemeChanged;
            Unloaded += (s, e) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(bool isDark) => RenderChart();

        public void SetData(IEnumerable<ChartBarItem> items, bool isHorizontal = false, string accentResourceKey = "PrimaryBrush")
        {
            _items = items?.ToList() ?? new List<ChartBarItem>();
            _isHorizontal = isHorizontal;
            _accentResourceKey = string.IsNullOrWhiteSpace(accentResourceKey) ? "PrimaryBrush" : accentResourceKey;
            RenderChart();
        }

        private Brush ResolveBrush(string key, Color fallback)
        {
            if (TryFindResource(key) is Brush b) return b;
            return new SolidColorBrush(fallback);
        }

        private void RenderChart()
        {
            RootGrid.Children.Clear();

            if (_items == null || _items.Count == 0)
            {
                RootGrid.Children.Add(new TextBlock
                {
                    Text = "Chưa có dữ liệu biểu đồ.",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = ResolveBrush("TextMutedBrush", Colors.Gray),
                    FontSize = 13
                });
                return;
            }

            if (_isHorizontal)
            {
                RenderHorizontalBars();
            }
            else
            {
                RenderVerticalBars();
            }
        }

        private void RenderHorizontalBars()
        {
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            decimal maxVal = Math.Max(1m, _items.Max(i => i.Value));
            Brush barBrush = ResolveBrush(_accentResourceKey, Color.FromRgb(5, 150, 105));
            Brush trackBrush = ResolveBrush("SurfaceSubtleBrush", Color.FromRgb(241, 245, 249));
            Brush textPrimary = ResolveBrush("TextPrimaryBrush", Color.FromRgb(15, 23, 42));
            Brush textSecondary = ResolveBrush("TextSecondaryBrush", Color.FromRgb(71, 85, 105));

            foreach (var item in _items)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                row.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });

                var header = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                var valTb = new TextBlock
                {
                    Text = item.ValueFormatted ?? item.Value.ToString("N0"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textSecondary
                };
                DockPanel.SetDock(valTb, Dock.Right);
                header.Children.Add(valTb);

                var labelTb = new TextBlock
                {
                    Text = item.Label,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                header.Children.Add(labelTb);
                Grid.SetRow(header, 0);
                row.Children.Add(header);

                var trackGrid = new Grid();
                trackGrid.Children.Add(new Border
                {
                    Background = trackBrush,
                    CornerRadius = new CornerRadius(5),
                    Height = 9
                });

                double ratio = (double)(item.Value / maxVal);
                var barGrid = new Grid();
                barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.03, ratio), GridUnitType.Star) });
                barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0, 1.0 - Math.Max(0.03, ratio)), GridUnitType.Star) });

                var fillBar = new Border
                {
                    Background = barBrush,
                    CornerRadius = new CornerRadius(5),
                    Height = 9,
                    ToolTip = $"{item.Label}: {item.ValueFormatted}" + (string.IsNullOrEmpty(item.SubLabel) ? "" : $"\n{item.SubLabel}")
                };
                Grid.SetColumn(fillBar, 0);
                barGrid.Children.Add(fillBar);
                trackGrid.Children.Add(barGrid);

                Grid.SetRow(trackGrid, 1);
                row.Children.Add(trackGrid);
                stack.Children.Add(row);
            }

            RootGrid.Children.Add(stack);
        }

        private void RenderVerticalBars()
        {
            double width = ActualWidth > 80 ? ActualWidth : 520;
            double height = ActualHeight > 120 ? ActualHeight : 210;

            var canvas = new Canvas { Width = width, Height = height, ClipToBounds = true };
            double topPad = 24;
            double bottomPad = 32;
            double leftPad = 14;
            double rightPad = 14;
            double plotH = Math.Max(60, height - topPad - bottomPad);
            double plotW = Math.Max(120, width - leftPad - rightPad);

            Brush gridBrush = ResolveBrush("BorderBrushDefault", Color.FromRgb(226, 232, 240));
            Brush barBrush = ResolveBrush(_accentResourceKey, Color.FromRgb(5, 150, 105));
            Brush textSecondary = ResolveBrush("TextSecondaryBrush", Color.FromRgb(71, 85, 105));
            Brush textPrimary = ResolveBrush("TextPrimaryBrush", Color.FromRgb(15, 23, 42));

            // Subtle horizontal guide lines
            for (int g = 0; g <= 3; g++)
            {
                double y = topPad + plotH * g / 3.0;
                var line = new Line
                {
                    X1 = leftPad,
                    X2 = width - rightPad,
                    Y1 = y,
                    Y2 = y,
                    Stroke = gridBrush,
                    StrokeThickness = g == 3 ? 1.2 : 0.8,
                    StrokeDashArray = g == 3 ? null : new DoubleCollection { 3, 3 }
                };
                canvas.Children.Add(line);
            }

            decimal maxVal = Math.Max(1m, _items.Max(i => i.Value));
            int n = _items.Count;
            double slotW = plotW / n;
            double barW = Math.Min(54, Math.Max(18, slotW * 0.56));

            for (int i = 0; i < n; i++)
            {
                var item = _items[i];
                double ratio = (double)(item.Value / maxVal);
                double barH = Math.Max(6, ratio * (plotH - 6));
                double cx = leftPad + slotW * i + slotW / 2.0;
                double x = cx - barW / 2.0;
                double y = topPad + plotH - barH;

                var bar = new Border
                {
                    Width = barW,
                    Height = barH,
                    Background = barBrush,
                    CornerRadius = new CornerRadius(6, 6, 0, 0),
                    ToolTip = $"{item.Label}\n{item.ValueFormatted}" + (string.IsNullOrEmpty(item.SubLabel) ? "" : $"\n{item.SubLabel}")
                };
                Canvas.SetLeft(bar, x);
                Canvas.SetTop(bar, y);
                canvas.Children.Add(bar);

                string compactVal = item.Value >= 1000000m
                    ? $"{item.Value / 1000000m:0.##}tr"
                    : item.Value >= 1000m
                        ? $"{item.Value / 1000m:0}k"
                        : item.Value.ToString("0");

                var valTb = new TextBlock
                {
                    Text = compactVal,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textPrimary,
                    TextAlignment = TextAlignment.Center,
                    Width = Math.Max(slotW, 48)
                };
                Canvas.SetLeft(valTb, cx - valTb.Width / 2.0);
                Canvas.SetTop(valTb, Math.Max(2, y - 18));
                canvas.Children.Add(valTb);

                var lblTb = new TextBlock
                {
                    Text = item.Label,
                    FontSize = 11.5,
                    Foreground = textSecondary,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Width = Math.Max(slotW - 4, 40)
                };
                Canvas.SetLeft(lblTb, cx - lblTb.Width / 2.0);
                Canvas.SetTop(lblTb, topPad + plotH + 8);
                canvas.Children.Add(lblTb);
            }

            RootGrid.Children.Add(canvas);
        }
    }
}
