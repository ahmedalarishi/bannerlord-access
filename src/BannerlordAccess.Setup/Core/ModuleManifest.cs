using System;
using System.Xml;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>The id and version of a module, from its SubModule.xml text.</summary>
    public static class ModuleManifest
    {
        public static string? ReadVersion(string xml) => ReadAttribute(xml, "Version");

        public static string? ReadId(string xml) => ReadAttribute(xml, "Id");

        private static string? ReadAttribute(string xml, string element)
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return null;
            }

            try
            {
                var document = new XmlDocument();
                document.LoadXml(xml);
                XmlNode? node = document.SelectSingleNode("/Module/" + element);
                string? value = node?.Attributes?["value"]?.Value;
                return string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
