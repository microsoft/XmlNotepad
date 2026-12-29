// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;

namespace Microsoft.Xml
{
    /// <summary>
    /// XmlStats class provides a command line tool that reports various statistics about the structure of 
    /// a given XML file, like total number of element and attributes and so on.
    /// </summary>
    public class XmlStats
    {
        internal Dictionary<string, NodeStats> _elements = new Dictionary<string, NodeStats>();
        internal long _elemCount;
        internal long _emptyCount;
        internal long _attrCount;
        internal long _commentCount;
        internal long _piCount;
        internal long _elemChars;
        internal long _attrChars;
        internal long _commentChars;
        internal long _whiteChars;
        internal long _whiteSChars;
        internal long _piChars;
        internal WhitespaceHandling _whiteSpace = WhitespaceHandling.All;
        private readonly HashSet<string> _filters = new HashSet<string>();
        private List<string> files = new List<string>();
        private bool summary = true;
        private bool logo = true;
        private bool _xmlOutput = false;

        private static void PrintUsage()
        {
            Console.WriteLine("usage: XmlStats [options] <filenames>");
            Console.WriteLine("    reports statistics about elements, attributes and text found");
            Console.WriteLine("    in the specified XML files (URLs or local file names).");
            Console.WriteLine("    filenames: wildcards in local filenames allowed");
            Console.WriteLine("               (for reporting on all files in a directory)");
            Console.WriteLine("options:");
            Console.WriteLine("  -f filename Reports stats on files names found in the given file (one per line).");
            Console.WriteLine("  -v          Generates individual reports for all specified files (default is summary only).");
            Console.WriteLine("  -nologo     Removes logo from the report");
            Console.WriteLine("  -xml        Output report in an XML format");
            Console.WriteLine("  -w[a|s|n]   XML whitespace handling: -wa=All (default), -ws=Significant, -wn=None");
            Console.WriteLine("  -s names    Report only on the contents of elements with the given comma separated names.");
            Console.WriteLine("              This will include everything inside the selected elements.");
        }

        /// <summary>
        /// Parse the given args and set the options for the XmlStats.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>true if the arguments were parsed successfully; otherwise, false.</returns>
        public bool ParseCommandLine(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.Length > 1 && arg[0] == '-')
                {
                    string larg = arg.Trim('-').ToLower(CultureInfo.CurrentCulture);
                    switch (larg)
                    {
                        case "?":
                        case "h":
                        case "help":
                            return false;
                        case "f":
                            if (i + 1 == args.Length)
                            {
                                Console.WriteLine("missing file name after '-f' argument");
                                return false;
                            }
                            else
                            {
                                files = ReadFileNames(args[++i]);
                            }
                            break;
                        case "s":
                            if (i + 1 == args.Length)
                            {
                                Console.WriteLine("missing name after '-s' argument");
                                return false;
                            }
                            else
                            {
                                foreach (var name in args[++i].Split(','))
                                {
                                    this._filters.Add(name.Trim());
                                }
                            }
                            break;
                        case "v":
                            summary = false;
                            break;
                        case "wn":
                            this._whiteSpace = WhitespaceHandling.None;
                            break;
                        case "ws":
                            this._whiteSpace = WhitespaceHandling.Significant;
                            break;
                        case "wa":
                            this._whiteSpace = WhitespaceHandling.All;
                            break;
                        case "nologo":
                            this.logo = false;
                            break;
                        case "xml":
                            this._xmlOutput = true;
                            break;
                        default: // invalid opt
                            Console.WriteLine("invalid option '" + arg + "'");
                            return false;
                    }
                }
                else if (arg.IndexOf("://", StringComparison.InvariantCulture) > 0)
                {
                    // url
                    files.Add(arg);
                }
                else if (arg.IndexOf("*", StringComparison.InvariantCulture) >= 0 || arg.IndexOf("?", StringComparison.InvariantCulture) >= 0)
                {
                    // resolve wildcards
                    string path = Path.Combine(Directory.GetCurrentDirectory(), arg);
                    string dir = Path.GetDirectoryName(path);
                    string name = Path.GetFileName(path);
                    string[] names = Directory.GetFiles(dir, name);

                    foreach (string file in names)
                    {
                        files.Add(file);
                    }
                }
                else
                {
                    files.Add(arg);
                }
            }
            if (files.Count == 0)
            {
                return false;
            }
            return true;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            XmlStats xs = new XmlStats();
            if (!xs.ParseCommandLine(args))
            {
                PrintUsage();
                return 1;
            }

            xs.ProcessFiles(xs.files.ToArray(), xs.summary, Console.Out, "\n");

            return 0;
        }

        private static List<string> ReadFileNames(string fileName)
        {
            List<string> files = new List<string>();
            using (var reader = new StreamReader(fileName, true))
            {                
                while (!reader.EndOfStream)
                {
                    files.Add(reader.ReadLine());
                }
            }
            return files;
        }

        /// <summary>
        /// Process the given files adding to the current XmlStats.
        /// </summary>
        /// <param name="files">The list of files to process.</param>
        /// <param name="summary">Whether to print the report.</param>
        /// <param name="output">The output to write the report to.</param>
        /// <param name="newLineChar">What kind of newline character to use in the reporting.</param>
        public void ProcessFiles(string[] files, bool summary, TextWriter output, string newLineChar)
        {
            Stopwatch total = new Stopwatch();
            total.Start();
            Stopwatch watch = new Stopwatch();
            watch.Start();
            int count = 0;

            using (var writer = new XmlStatsWriter(this._xmlOutput, output, newLineChar))
            {
                if (this.logo)
                {
                    writer.WriteLogo();
                }

                foreach (string file in files)
                {
                    try
                    {
                        this.Process(file);
                        count++;
                        if (!summary)
                        {
                            watch.Stop();
                            writer.WriteReport(file, watch.ElapsedMilliseconds, this);
                            this.Reset();
                        }
                        else
                        {
                            writer.WriteProgress(file, watch.ElapsedMilliseconds);
                        }
                        watch.Reset();
                        watch.Start();
                    }
                    catch (Exception e)
                    {
                        writer.WriteError(file, e);
                    }
                }
                if (summary && count > 0)
                {
                    total.Stop();
                    writer.WriteReport(files, total.ElapsedMilliseconds, this); 
                    this.Reset();
                }

                if (this.files.Count > 1)
                {
                    writer.WriteFooter();
                }

                writer.WriteHelp();
            }


        }

        /// <summary>
        /// Add stats from the given xml content to the current XmlStats.
        /// </summary>
        public void Process(TextReader input)
        {
            using (XmlTextReader r = new XmlTextReader(input))
            {
                r.WhitespaceHandling = this._whiteSpace;
                r.DtdProcessing = DtdProcessing.Ignore;
                this.Process(r);
            }
        }

        /// <summary>
        /// Add stats from given xml file to the current XmlStats.
        /// </summary>
        public void Process(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("File not found", path);
            }

            using (XmlTextReader r = new XmlTextReader(path))
            {
                r.WhitespaceHandling = this._whiteSpace;
                r.DtdProcessing = DtdProcessing.Ignore;
                this.Process(r);
            }
        }

        /// <summary>
        /// Add stats from the given xml reader to the current XmlStats.
        /// </summary>
        public void Process(XmlReader r)
        {
            if (r == null)
            {
                return;
            }

            Stack elementStack = new Stack();
            NodeStats currentElement = null;
            bool hasFilters = this._filters.Count > 0;
            int selected = hasFilters ? 0 : 1;

            while (r.Read())
            {
                switch (r.NodeType)
                {
                    case XmlNodeType.CDATA:
                    case XmlNodeType.Text:
                        {
                            if (selected > 0)
                            {
                                long len = r.Value.Length;
                                currentElement.Chars += len;
                                this._elemChars += len;
                            }
                            break;
                        }
                    case XmlNodeType.Element:
                        int dec = 0;
                        if (hasFilters && this._filters.Contains(r.LocalName))
                        {
                            selected++;
                            if (r.IsEmptyElement) dec = 1;
                        }
                        if (selected > 0)
                        {
                            this._elemCount++;
                        }

                        if (r.IsEmptyElement && selected > 0)
                        {
                            this._emptyCount++;
                        }
                        NodeStats es = null;
                        if (selected > 0)
                        {
                            es = CountNode(this._elements, r.Name);
                            es.Selected = selected;
                        }
                        elementStack.Push(es);
                        currentElement = es;

                        while (r.MoveToNextAttribute())
                        {
                            if (selected > 0)
                            {
                                if (es.Attrs == null)
                                {
                                    es.Attrs = new Dictionary<string, NodeStats>();
                                }

                                var attrs = es.Attrs;

                                this._attrCount++;

                                // create a name that makes attributes unique to their parent elements
                                NodeStats ns = CountNode(attrs, r.Name);
                                string s = r.Value;
                                if (s != null)
                                {
                                    long len = r.Value.Length;
                                    ns.Chars += len;
                                    this._attrChars += len;
                                }
                            }
                        }
                        selected -= dec;
                        break;
                    case XmlNodeType.EndElement:
                        if (hasFilters && this._filters.Contains(r.LocalName))
                        {
                            selected--;
                        }
                        currentElement = (NodeStats)elementStack.Pop();
                        break;
                    case XmlNodeType.Entity:
                        break;
                    case XmlNodeType.EndEntity:
                        break;
                    case XmlNodeType.EntityReference:
                        // if you want entity references expanded then use the XmlValidatingReader.
                        // or perhaps we should report a list of them!
                        break;
                    case XmlNodeType.ProcessingInstruction:
                        if (selected > 0)
                        {
                            this._piCount++;
                            this._piChars += r.Value.Length;
                        }
                        break;
                    case XmlNodeType.Comment:
                        if (selected > 0)
                        {
                            this._commentCount++;
                            this._commentChars += r.Value.Length;
                        }
                        break;
                    case XmlNodeType.SignificantWhitespace:
                        if (selected > 0)
                        {
                            this._whiteSChars += r.Value.Length;
                        }
                        break;
                    case XmlNodeType.Whitespace:
                        if (selected > 0)
                        {
                            this._whiteChars += r.Value.Length;
                        }
                        break;
                    case XmlNodeType.None:
                        break;
                    case XmlNodeType.Notation:
                        break;
                    case XmlNodeType.XmlDeclaration:
                        break;
                    case XmlNodeType.Document:
                        break;
                    case XmlNodeType.DocumentFragment:
                        break;
                    case XmlNodeType.DocumentType:
                        break;
                }
            }
            r.Close();
        }

        /// <summary>
        /// Reset all the current stats to zero.
        /// </summary>
        public void Reset()
        {
            this._elements = new Dictionary<string, NodeStats>();
            this._elemCount = 0;
            this._emptyCount = 0;
            this._attrCount = 0;
            this._commentCount = 0;
            this._piCount = 0;
            this._elemChars = 0;
            this._attrChars = 0;
            this._commentChars = 0;
            this._piChars = 0;
            this._whiteChars = 0;
            this._whiteSChars = 0;
        }

        internal static NodeStats CountNode(Dictionary<string, NodeStats> ht, string name)
        {
            if (!ht.TryGetValue(name, out NodeStats es))
            {                
                ht[name] = es = new NodeStats(name);
            }
            else
            {
                es.Count++;
            }
            return es;
        }
    }

    internal class NodeStats
    {
        public readonly string Name;
        public long Count;
        public long Chars;
        public Dictionary<string, NodeStats> Attrs;

        public NodeStats(string name)
        {
            this.Name = name;
            this.Count = 1;
            this.Chars = 0;
        }

        public int Selected { get; internal set; }
    }

    internal class NodeStatsComparer : IComparer
    {
        // Used for sorting keys of NodeStats hashtable, the keys are string objects.
        public int Compare(object x, object y)
        {
            string a = x as string;
            string b = y as string;
            if (a == null)
            {
                return (b == null) ? 0 : -1;
            }
            else if (b == null)
            {
                return 1;
            }
            else
            {
                return string.Compare(a, b, StringComparison.Ordinal);
            }
        }
    }



    internal class XmlStatsWriter : IDisposable
    {
        private readonly bool _xmlFormat;
        private readonly TextWriter _writer;
        private readonly XmlWriter _xmlWriter;
        private readonly string _newLine = "\n";

        public XmlStatsWriter(bool xmlFormat, TextWriter writer, string newLine)
        {
            this._xmlFormat = xmlFormat;
            this._writer = writer;
            if (this._xmlFormat)
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true;
                settings.OmitXmlDeclaration = true;
                this._xmlWriter = XmlWriter.Create(writer, settings);
                this._xmlWriter.WriteStartElement("XmlStatsReport");
            }

            _newLine = newLine;
        }

        public void Dispose()
        {
            if (this._xmlWriter != null)
            {
                this._xmlWriter.WriteEndElement();
                this._xmlWriter.Flush();
                this._xmlWriter.Close();
            }
        }

        public void WriteError(string fileName, Exception e)
        {
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("error");
                this._xmlWriter.WriteAttributeString("file", fileName);
                this._xmlWriter.WriteString(e.Message);
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write("*** error in file '" + fileName + "': " + e.Message);
                this._writer.Write(this._newLine);
            }
        }

        internal void WriteLogo()
        {
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("XmlStats");
                this._xmlWriter.WriteAttributeString("version", typeof(XmlStats).Assembly.GetName().Version.ToString());
                this._xmlWriter.WriteAttributeString("authors", "Chris Lovett and Andreas Lang");
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write("*** XmlStats " + typeof(XmlStats).Assembly.GetName().Version + " by Chris Lovett and Andreas Lang");
                this._writer.Write(this._newLine);
            }
        }
        internal void WriteFooter()
        {
            if (!this._xmlFormat)
            {
                this._writer.Write("*** XmlStats ended.");
                this._writer.Write(this._newLine);
            }
        }

        /// <summary>
        /// Write the summary report for all the files.
        /// </summary>
        /// <param name="files"></param>
        /// <param name="milliseconds"></param>
        /// <param name="stats"></param>
        internal void WriteReport(string[] files, long milliseconds, XmlStats stats)
        {
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("summary");
                this._xmlWriter.WriteAttributeString("count", files.Length.ToString());
                this._xmlWriter.WriteAttributeString("elapsed", milliseconds.ToString());
                this.ReportStats(stats);
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write(this._newLine);
                this._writer.Write("Processed {0} files in {1}", files.Length, FormatMilliseconds(milliseconds));
                this._writer.Write(this._newLine);
                this._writer.Write("Summary:");
                this._writer.Write(this._newLine);
                this._writer.Write(this._newLine);
                this.ReportStats(stats);
            }
        }


        /// <summary>
        /// Write a report for a single file at a time (using -v).
        /// </summary>
        public void WriteReport(string path, long milliseconds, XmlStats stats)
        {
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("file");
                this._xmlWriter.WriteAttributeString("path", path);
                this._xmlWriter.WriteAttributeString("elapsed", milliseconds.ToString());
                this.ReportStats(stats);
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write(String.Format("*** {0} processed in {1}", path, FormatMilliseconds(milliseconds)));
                this._writer.Write(this._newLine);
                this._writer.Write(this._newLine);
                this.ReportStats(stats);
            }
        }

        private void ReportStats(XmlStats stats)
        {
            // strip out unselected nodes.
            foreach (var key in new List<string>(stats._elements.Keys))
            {
                var es = stats._elements[key];
                if (es.Selected <= 0)
                {
                    stats._elements.Remove(key);
                }
            }
            // count how many unique attributes
            long attrsCount = 0;
            foreach (NodeStats ns in stats._elements.Values)
            {
                if (ns.Attrs != null)
                {
                    attrsCount += ns.Attrs.Count;
                }
            }

            if (_xmlFormat)
            {
                this._xmlWriter.WriteStartElement("elements");
                this._xmlWriter.WriteAttributeString("unique", stats._elements.Count.ToString());
                this._xmlWriter.WriteAttributeString("empty", stats._emptyCount.ToString());
                this._xmlWriter.WriteAttributeString("total", stats._elemCount.ToString());
                this._xmlWriter.WriteAttributeString("chars", stats._elemChars.ToString());
                this._xmlWriter.WriteEndElement();


            }
            else
            {
                // overall stats
                this._writer.Write("elements");
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  unique", stats._elements.Count);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  empty", stats._emptyCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  total", stats._elemCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  chars", stats._elemChars);
                this._writer.Write(this._newLine);

                this._writer.Write("attributes");
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  unique", attrsCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  total", stats._attrCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  chars", stats._attrChars);
                this._writer.Write(this._newLine);

                this._writer.Write("comments");
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  total", stats._commentCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  chars", stats._commentChars);
                this._writer.Write(this._newLine);

                this._writer.Write("PIs");
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  total", stats._piCount);
                this._writer.Write(this._newLine);
                this._writer.Write("{0,-20} {1,9:D}", "  chars", stats._piChars);
                this._writer.Write(this._newLine);

                if (stats._whiteSpace != WhitespaceHandling.None)
                {
                    this._writer.Write("whitespace");
                    this._writer.Write(this._newLine);
                    this._writer.Write("{0,-20} {1,9:D}", "  chars", stats._whiteChars);
                    this._writer.Write(this._newLine);
                    if (stats._whiteSpace == WhitespaceHandling.Significant ||
                        stats._whiteSpace == WhitespaceHandling.All)
                    {
                        this._writer.Write("{0,-20} {1,9:D}", "  significant", stats._whiteSChars);
                        this._writer.Write(this._newLine);
                    }
                }

                // elem/attr stats
                this._writer.Write(this._newLine);
                this._writer.Write(this._newLine);
                this._writer.Write("elem/attr                count     chars");
                this._writer.Write(this._newLine);
                this._writer.Write("----------------------------------------");
                this._writer.Write(this._newLine);
            }

            // sort the list.
            SortedList slist = new SortedList(stats._elements, new NodeStatsComparer());

            foreach (NodeStats es in slist.Values)
            {
                if (_xmlFormat)
                {
                    this._xmlWriter.WriteStartElement("element");
                    this._xmlWriter.WriteAttributeString("name", es.Name);
                    this._xmlWriter.WriteAttributeString("count", es.Count.ToString());
                    this._xmlWriter.WriteAttributeString("chars", es.Chars.ToString());
                }
                else
                {
                    this._writer.Write("{0,-20} {1,9:D} {2,9:D}", es.Name, es.Count, es.Chars);
                    this._writer.Write(this._newLine);
                }
                if (es.Attrs != null)
                {
                    var list = new List<NodeStats>(es.Attrs.Values);
                    list.Sort(new Comparison<NodeStats>((a, b) =>
                    {
                        return a.Name.CompareTo(b.Name);
                    }));

                    if (_xmlFormat && list.Count > 0)
                    {
                        this._xmlWriter.WriteStartElement("attributes");
                    }

                    foreach (NodeStats ns in list)
                    {
                        if (_xmlFormat)
                        {
                            this._xmlWriter.WriteStartElement("attribute");
                            this._xmlWriter.WriteAttributeString("name", ns.Name);
                            this._xmlWriter.WriteAttributeString("count", ns.Count.ToString());
                            this._xmlWriter.WriteAttributeString("chars", ns.Chars.ToString());
                            this._xmlWriter.WriteEndElement();
                        }
                        else
                        {
                            this._writer.Write("  @{0,-17} {1,9:D} {2,9:D}", ns.Name, ns.Count, ns.Chars);
                            this._writer.Write(this._newLine);
                        }
                    }
                    if (_xmlFormat && list.Count > 0)
                    {
                        this._xmlWriter.WriteEndElement();
                    }
                }
                if (_xmlFormat)
                {
                    this._xmlWriter.WriteEndElement();
                }
            }
            this._writer.Write(this._newLine);
        }

        private string FormatMilliseconds(long milliseconds)
        {
            float time = (float)milliseconds;
            if (time > 1000)
            {
                return String.Format("{0,1:F} secs", time / 1000f);
            }
            else
            {
                return String.Format("{0,1:F} msecs", time);
            }
        }

        internal void WriteProgress(string file, long elapsedMilliseconds)
        {
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("file");
                this._xmlWriter.WriteAttributeString("path", file);
                this._xmlWriter.WriteAttributeString("elapsed", elapsedMilliseconds.ToString());
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write(String.Format("*** {0} processed in {1} ms...", file, FormatMilliseconds(elapsedMilliseconds)));
                this._writer.Write(this._newLine);
            }
        }

        internal void WriteHelp()
        {
            var dllPath = typeof(XmlStats).Assembly.Location;
            var exePath = Path.Combine(Path.GetDirectoryName(dllPath), Path.GetFileNameWithoutExtension(dllPath)) + ".exe";
            var line1 = "You can explore other options using : xmlstats -?";
            var line2 = string.Format("You can find the 'xmlstats' command line tool in \"{0}\"", exePath);
            if (this._xmlFormat)
            {
                this._xmlWriter.WriteStartElement("help");
                this._xmlWriter.WriteStartElement("line");
                this._xmlWriter.WriteString(line1);
                this._xmlWriter.WriteEndElement();
                this._xmlWriter.WriteStartElement("line");
                this._xmlWriter.WriteString(line2);
                this._xmlWriter.WriteEndElement();
                this._xmlWriter.WriteEndElement();
            }
            else
            {
                this._writer.Write(this._newLine);
                this._writer.Write(line1);
                this._writer.Write(this._newLine);
                this._writer.Write(line2); 
                this._writer.Write(this._newLine);
            }
        }
    }
}
/* EoF XmlStats.cs ---------------------------------------------------*/
