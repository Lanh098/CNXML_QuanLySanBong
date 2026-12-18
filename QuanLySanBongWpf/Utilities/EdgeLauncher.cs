using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace QuanLySanBongWpf.Utilities
{
    /// <summary>
    /// Tiện ích mở tập tin (XML, XSD, HTML) hoặc URL trực tiếp bằng trình duyệt Microsoft Edge.
    /// </summary>
    public static class EdgeLauncher
    {
        private static string FindEdgeExecutable()
        {
            string[] candidates =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\Application\msedge.exe")
            };

            return candidates.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
        }

        private static string ToLaunchTarget(string pathOrUrl)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl)) return null;
            string trimmed = pathOrUrl.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            if (!File.Exists(trimmed)) return null;
            return new Uri(Path.GetFullPath(trimmed)).AbsoluteUri;
        }

        public static void OpenInEdge(string filePathOrUrl)
        {
            OpenManyInEdge(new[] { filePathOrUrl });
        }

        public static void OpenManyInEdge(IEnumerable<string> filesOrUrls)
        {
            if (filesOrUrls == null) return;
            List<string> targets = filesOrUrls
                .Select(ToLaunchTarget)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (targets.Count == 0) return;

            string quotedArgs = string.Join(" ", targets.Select(t => "\"" + t + "\""));
            string edgeExe = FindEdgeExecutable();

            try
            {
                if (!string.IsNullOrEmpty(edgeExe))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = edgeExe,
                        Arguments = quotedArgs,
                        UseShellExecute = false
                    });
                    return;
                }

                // Thử gọi qua App Paths đăng ký của Windows ("msedge")
                Process.Start(new ProcessStartInfo
                {
                    FileName = "msedge",
                    Arguments = quotedArgs,
                    UseShellExecute = true
                });
            }
            catch
            {
                // Dự phòng cuối cùng nếu máy không cài Microsoft Edge: mở bằng trình duyệt mặc định
                foreach (string t in targets)
                {
                    try { Process.Start(new ProcessStartInfo { FileName = t, UseShellExecute = true }); } catch { }
                }
            }
        }
    }
}
