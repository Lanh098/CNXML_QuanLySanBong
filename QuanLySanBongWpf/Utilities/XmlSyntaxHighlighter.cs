using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace QuanLySanBongWpf.Utilities
{
    /// <summary>
    /// Tô màu cú pháp XML kèm đánh số dòng cho RichTextBox WPF, tự thích ứng Light & Dark Mode.
    /// </summary>
    public static class XmlSyntaxHighlighter
    {
        private static readonly Regex TokenRegex = new Regex(
            @"(<!--[\s\S]*?-->)|(<\?[\s\S]*?\?>)|(<!DOCTYPE[^>]*>)|(</?[A-Za-z_][\w:\.-]*)|(\s+[A-Za-z_][\w:\.-]*=)|(""[^""]*"")|(/?>)",
            RegexOptions.Compiled);

        public static FlowDocument BuildHighlightedDocument(string xmlText, bool isDark)
        {
            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Cascadia Code, Consolas"),
                FontSize = 12.5,
                PagePadding = new Thickness(8),
                LineHeight = 19
            };

            Brush lineNumBrush = new SolidColorBrush(isDark ? Color.FromRgb(100, 116, 139) : Color.FromRgb(148, 163, 184));
            Brush tagBrush     = new SolidColorBrush(isDark ? Color.FromRgb(52, 211, 153)  : Color.FromRgb(4, 120, 87));
            Brush attrBrush    = new SolidColorBrush(isDark ? Color.FromRgb(96, 165, 250)  : Color.FromRgb(37, 99, 235));
            Brush strBrush     = new SolidColorBrush(isDark ? Color.FromRgb(251, 191, 36)  : Color.FromRgb(180, 83, 9));
            Brush commentBrush = new SolidColorBrush(isDark ? Color.FromRgb(148, 163, 184) : Color.FromRgb(100, 116, 139));
            Brush textBrush    = new SolidColorBrush(isDark ? Color.FromRgb(241, 245, 249) : Color.FromRgb(15, 23, 42));

            string normalized = (xmlText ?? "").Replace("\r\n", "\n");
            string[] lines = normalized.Split('\n');

            var para = new Paragraph { Margin = new Thickness(0) };
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                para.Inlines.Add(new Run($"{(i + 1),4} │ ") { Foreground = lineNumBrush });

                int lastIdx = 0;
                foreach (Match m in TokenRegex.Matches(line))
                {
                    if (m.Index > lastIdx)
                    {
                        para.Inlines.Add(new Run(line.Substring(lastIdx, m.Index - lastIdx)) { Foreground = textBrush });
                    }

                    Brush b = textBrush;
                    FontStyle style = FontStyles.Normal;
                    FontWeight weight = FontWeights.Normal;

                    if (m.Groups[1].Success || m.Groups[2].Success || m.Groups[3].Success)
                    {
                        b = commentBrush;
                        style = FontStyles.Italic;
                    }
                    else if (m.Groups[4].Success || m.Groups[7].Success)
                    {
                        b = tagBrush;
                        weight = FontWeights.SemiBold;
                    }
                    else if (m.Groups[5].Success)
                    {
                        b = attrBrush;
                    }
                    else if (m.Groups[6].Success)
                    {
                        b = strBrush;
                    }

                    para.Inlines.Add(new Run(m.Value) { Foreground = b, FontStyle = style, FontWeight = weight });
                    lastIdx = m.Index + m.Length;
                }

                if (lastIdx < line.Length)
                {
                    para.Inlines.Add(new Run(line.Substring(lastIdx)) { Foreground = textBrush });
                }

                if (i < lines.Length - 1) para.Inlines.Add(new LineBreak());
            }

            doc.Blocks.Add(para);
            return doc;
        }
    }
}
