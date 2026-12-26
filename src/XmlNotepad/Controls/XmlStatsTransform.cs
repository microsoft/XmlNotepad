using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms.Design;
using System.Xml;
using Microsoft.Xml;

namespace XmlNotepad.Controls
{
    internal class XmlStatsTransform
    {
        public string GetXmlStats(string fileName)
        {
            XmlStats stats = new XmlStats();
            stats.ParseCommandLine(new string[] { "-xml", fileName });

            string tempDir = AppHelpers.GetApplicationTempPath();

            var tempFile = Path.Combine(tempDir, "stats.xml");
            using (TextWriter tempStream = new StreamWriter(tempFile, false, Encoding.UTF8))
            {
                stats.ProcessFiles(new string[] { fileName }, true, tempStream, "\n");
            }

            return tempFile;
        }

        public string GetXsltTransform()
        {
            string tempDir = AppHelpers.GetApplicationTempPath();
            string appDir = Path.GetDirectoryName(typeof(XmlNotepad.FormMain).Assembly.Location);
            string xsltFile = Path.Combine(appDir, "Tools", "XmlStats.xslt");
            string xslt = File.ReadAllText(xsltFile);
            xslt = Settings.Instance.InsertDefaultStyles(xslt);
            var tempXsltFile = Path.Combine(tempDir, "XmlStats.xslt");
            File.WriteAllText(tempXsltFile, xslt);
            return tempXsltFile;
        }
    }
}
