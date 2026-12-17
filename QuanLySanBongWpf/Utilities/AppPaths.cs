using System;
using System.Configuration;
using System.IO;

namespace QuanLySanBongWpf.Utilities
{
    public static class AppPaths
    {
        public static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;
        public static string XmlFolder => ResolveFolder("XmlFolder", "XML");
        public static string XsdFolder => ResolveFolder("XsdFolder", "XSD");
        public static string XsltFolder => ResolveFolder("XsltFolder", "XSLT");
        public static string HtmlFolder => ResolveFolder("HtmlFolder", "Reports");

        private static string ResolveFolder(string key, string fallback)
        {
            string rel = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(rel)) rel = fallback;
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(BaseDir, rel);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
            return full;
        }

        public static void EnsureDirectories()
        {
            _ = XmlFolder;
            _ = XsdFolder;
            _ = XsltFolder;
            _ = HtmlFolder;
        }

        public static string GetXmlPath(string name)
        {
            string f = name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ? name : name + ".xml";
            return Path.Combine(XmlFolder, f);
        }

        public static string GetXsdPath(string name)
        {
            string f = name.EndsWith(".xsd", StringComparison.OrdinalIgnoreCase) ? name : name + ".xsd";
            return Path.Combine(XsdFolder, f);
        }

        public static string GetDtdPath(string name)
        {
            string f = name.EndsWith(".dtd", StringComparison.OrdinalIgnoreCase) ? name : name + ".dtd";
            return Path.Combine(XsdFolder, f);
        }

        public static string GetXsltPath(string name)
        {
            string f = name.EndsWith(".xslt", StringComparison.OrdinalIgnoreCase) ? name : name + ".xslt";
            return Path.Combine(XsltFolder, f);
        }

        public static string GetHtmlPath(string name)
        {
            string f = name.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ? name : name + ".html";
            return Path.Combine(HtmlFolder, f);
        }
    }
}
