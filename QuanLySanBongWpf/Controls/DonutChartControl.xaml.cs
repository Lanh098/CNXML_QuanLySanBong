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
    public partial class DonutChartControl : UserControl
    {
        private List<DonutSliceItem> _slices = new List<DonutSliceItem>();
        private string _centerValue = "";
        private string _centerCaption = "";

        public DonutChartControl()
        {
            InitializeComponent();
            ThemeManager.ThemeChanged += OnThemeChanged;
            Unloaded += (s, e) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged(bool isDark) => RenderDonut();

        public void SetData(IEnumerable<DonutSliceItem> slices, string centerValue, string centerCaption)
        {
            _slices = slices?.ToList() ?? new List<DonutSliceItem>();
            _centerValue = centerValue ?? "";
            _centerCaption = centerCaption ?? "";
            RenderDonut();
        }

        private void RenderDonut()
        {
            RingCanvas.Children.Clear();
            LegendPanel.Children.Clear();
            TxtCenterValue.Text = _centerValue;
            TxtCenterCaption.Text = _centerCaption;

            double cx = 63, cy = 63, radius = 47, strokeWidth = 16;
            Brush trackBrush = TryFindResource("SurfaceSubtleBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(241, 245, 249));
            Brush textPrimary = TryFindResource("TextPrimaryBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(15, 23, 42));
            Brush textSecondary = TryFindResource("TextSecondaryBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(71, 85, 105));

            // Base track ring
            var track = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Stroke = trackBrush,
                StrokeThickness = strokeWidth
            };
            Canvas.SetLeft(track, cx - radius);
            Canvas.SetTop(track, cy - radius);
            RingCanvas.Children.Add(track);

            var validSlices = _slices.Where(s => s.Value > 0).ToList();
            decimal total = validSlices.Sum(s => s.Value);

            if (total <= 0)
            {
                LegendPanel.Children.Add(new TextBlock
                {
                    Text = "Chưa có dữ liệu.",
                    Foreground = textSecondary,
                    FontSize = 12.5
                });
                return;
            }

            double startAngle = -90.0;
            foreach (var slice in validSlices)
            {
                double pct = (double)(slice.Value / total);
                double sweep = pct * 360.0;
                Color color = ParseHex(slice.ColorHex);
                var brush = new SolidColorBrush(color);

                if (sweep >= 359.5)
                {
                    var fullRing = new Ellipse
                    {
                        Width = radius * 2,
                        Height = radius * 2,
                        Stroke = brush,
                        StrokeThickness = strokeWidth,
                        ToolTip = $"{slice.Label}: {slice.ValueFormatted} (100%)"
                    };
                    Canvas.SetLeft(fullRing, cx - radius);
                    Canvas.SetTop(fullRing, cy - radius);
                    RingCanvas.Children.Add(fullRing);
                }
                else if (sweep > 0.5)
                {
                    double gap = validSlices.Count > 1 ? 2.0 : 0.0;
                    double a0 = startAngle + gap / 2.0;
                    double a1 = startAngle + sweep - gap / 2.0;
                    if (a1 <= a0) a1 = startAngle + sweep;

                    Point p0 = PolarPoint(cx, cy, radius, a0);
                    Point p1 = PolarPoint(cx, cy, radius, a1);
                    bool isLargeArc = (a1 - a0) > 180.0;

                    var fig = new PathFigure { StartPoint = p0, IsClosed = false };
                    fig.Segments.Add(new ArcSegment
                    {
                        Point = p1,
                        Size = new Size(radius, radius),
                        IsLargeArc = isLargeArc,
                        SweepDirection = SweepDirection.Clockwise
                    });
                    var geom = new PathGeometry();
                    geom.Figures.Add(fig);

                    var path = new Path
                    {
                        Data = geom,
                        Stroke = brush,
                        StrokeThickness = strokeWidth,
                        StrokeStartLineCap = PenLineCap.Flat,
                        StrokeEndLineCap = PenLineCap.Flat,
                        ToolTip = $"{slice.Label}: {slice.ValueFormatted} ({slice.Percentage:0.0}%)"
                    };
                    RingCanvas.Children.Add(path);
                }
                startAngle += sweep;

                // Legend item
                var row = new Grid { Margin = new Thickness(0, 0, 0, 9) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dot = new Ellipse
                {
                    Width = 10,
                    Height = 10,
                    Fill = brush,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                Grid.SetColumn(dot, 0);
                row.Children.Add(dot);

                var leftStack = new StackPanel();
                leftStack.Children.Add(new TextBlock
                {
                    Text = slice.Label,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                leftStack.Children.Add(new TextBlock
                {
                    Text = slice.ValueFormatted,
                    FontSize = 11,
                    Foreground = textSecondary
                });
                Grid.SetColumn(leftStack, 1);
                row.Children.Add(leftStack);

                var pctText = new TextBlock
                {
                    Text = $"{slice.Percentage:0.0}%",
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = textPrimary,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(6, 0, 0, 0)
                };
                Grid.SetColumn(pctText, 2);
                row.Children.Add(pctText);

                LegendPanel.Children.Add(row);
            }
        }

        private static Point PolarPoint(double cx, double cy, double r, double angleDeg)
        {
            double rad = angleDeg * Math.PI / 180.0;
            return new Point(cx + r * Math.Cos(rad), cy + r * Math.Sin(rad));
        }

        private static Color ParseHex(string hex)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                return Color.FromRgb(5, 150, 105);
            }
        }
    }
}
