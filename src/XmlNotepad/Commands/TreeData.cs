using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;

namespace XmlNotepad
{
    // The full type name is also the clipboard format used between editor windows.
    [Serializable]
    public class TreeData : IDataObject
    {
        private int _img;
        private string _xml;
        private int _nodeType;
        private MemoryStream _stm;

        public TreeData(MemoryStream stm)
        {
            _stm = stm;
            _img = -1;
        }

        public TreeData(string xml)
        {
            _xml = xml;
            _img = -1;
        }

        public TreeData(XmlTreeNode node)
        {
            _img = node.ImageIndex;
            XmlNode x = node.Node;
            if (x != null)
            {
                _nodeType = (int)x.NodeType;
                _xml = x.OuterXml;
            }
        }

        public static void SetData(XmlTreeNode node)
        {
            if (node.Node != null)
            {
                Clipboard.SetDataObject(new TreeData(node));
            }
        }

        public static bool HasData
        {
            get
            {
                try
                {
                    IDataObject data = Clipboard.GetDataObject();
                    if (data == null) return false;
                    if (data.GetDataPresent(typeof(string)))
                        return true;

                    foreach (string format in data.GetFormats())
                    {
                        if (format == typeof(TreeData).FullName)
                            return true;
                        if (format.StartsWith("XML", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                }
                catch (System.Threading.ThreadStateException)
                {
                }
                return false;
            }
        }

        public static TreeData GetData()
        {
            try
            {
                IDataObject data = Clipboard.GetDataObject();
                if (data == null) return null;
                try
                {
                    if (data.GetDataPresent(typeof(TreeData)) && data.GetData(typeof(TreeData)) is TreeData treeData)
                    {
                        return treeData;
                    }
                    foreach (string format in data.GetFormats())
                    {
                        if (format.StartsWith("XML", StringComparison.OrdinalIgnoreCase) &&
                            data.GetData(format) is MemoryStream raw)
                        {
                            return new TreeData(raw);
                        }
                    }
                }
                catch (Exception)
                {
                    // Some clipboard providers advertise XML but only return plain text.
                }
                if (data.GetDataPresent(typeof(string)) && data.GetData(typeof(string)) is string xml)
                {
                    // Resolve namespace prefixes only when the paste destination is known.
                    return new TreeData(xml);
                }
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
            }
            catch (System.Threading.ThreadStateException)
            {
            }
            return null;
        }

        public XmlTreeNode GetTreeNode(XmlDocument owner, XmlTreeNode target, InsertPosition position, XmlTreeView view)
        {
            view.BeginUpdate();
            XmlTreeNode node = null;
            try
            {
                node = view.CreateTreeNode();

                if (_img == -1 && _xml != null)
                {
                    Regex regex = new Regex(@"[:_.\w]+\s*=\s*(""[^""]*"")|('[^']*')\s*");
                    Match m = regex.Match(_xml);
                    string trimmed = _xml.Trim();
                    if (m.Success && m.Index == 0 && m.Length == _xml.Length)
                    {
                        _nodeType = (int)XmlNodeType.Attribute;
                        _img = (int)NodeImage.Attribute - 1;
                    }
                    else if (trimmed.StartsWith("<?", StringComparison.Ordinal))
                    {
                        _nodeType = (int)XmlNodeType.ProcessingInstruction;
                        _img = (int)NodeImage.PI - 1;
                    }
                    else if (trimmed.StartsWith("<!--", StringComparison.Ordinal))
                    {
                        _nodeType = (int)XmlNodeType.Comment;
                        _img = (int)NodeImage.Comment - 1;
                    }
                    else if (trimmed.StartsWith("<![CDATA[", StringComparison.Ordinal))
                    {
                        _nodeType = (int)XmlNodeType.CDATA;
                        _img = (int)NodeImage.CData - 1;
                    }
                    else if (trimmed.StartsWith("<", StringComparison.Ordinal))
                    {
                        _nodeType = (int)XmlNodeType.Element;
                        _img = (int)NodeImage.Element - 1;
                    }
                    else
                    {
                        _nodeType = (int)XmlNodeType.Text;
                        _img = (int)NodeImage.Text - 1;
                    }
                }

                XmlNode xn = null;
                XmlNode context = (target != null) ? target.Node : owner;
                if (position != InsertPosition.Child)
                {
                    context = context.ParentNode;
                }

                if (_nodeType == (int)XmlNodeType.Attribute)
                {
                    int i = _xml.IndexOf('=');
                    if (i > 0)
                    {
                        string name = _xml.Substring(0, i).Trim();
                        XmlName qname = XmlHelpers.ParseName(context, name, XmlNodeType.Attribute);
                        xn = owner.CreateAttribute(qname.Prefix, qname.LocalName, qname.NamespaceUri);
                        string s = _xml.Substring(i + 1).Trim();
                        if (s.Length > 2)
                        {
                            char quote = s[0];
                            s = s.Substring(1, s.Length - 2);
                            xn.Value = s.Replace(quote == '\'' ? "&apos;" : "&quot;", quote.ToString());
                        }
                    }

                }
                else
                {
                    XmlNamespaceManager nsmgr = XmlHelpers.GetNamespaceScope(context);
                    XmlParserContext pcontext = new XmlParserContext(owner.NameTable, nsmgr, null, XmlSpace.None);
                    XmlTextReader r = null;
                    if (_xml != null)
                    {
                        r = new XmlTextReader(_xml, XmlNodeType.Element, pcontext);
                    }
                    else
                    {
                        r = new XmlTextReader(_stm, XmlNodeType.Element, pcontext);
                    }
                    using (r)
                    {
                        var ignoreDtd = Settings.Instance.GetBoolean("IgnoreDTD");
                        r.DtdProcessing = ignoreDtd ? DtdProcessing.Ignore : DtdProcessing.Parse;
                        r.WhitespaceHandling = WhitespaceHandling.Significant;

                        // Paste accepts one node. Prefer the last element, otherwise keep the first node.
                        while (true)
                        {
                            XmlNode rn = owner.ReadNode(r);
                            if (rn == null)
                                break;
                            if (rn is XmlElement)
                            {
                                xn = rn;
                                NormalizeNamespaces((XmlElement)rn, nsmgr);
                            }
                            xn ??= rn;
                        }
                    }
                }
                node.Node = xn;

                if (!(xn is XmlAttribute))
                {
                    view.Invalidate();
                    if (xn is XmlElement)
                    {
                        if (node.Children.Count <= 1)
                        {
                            _img = ((int)NodeImage.Leaf - 1);
                        }
                    }
                }
            }
            finally
            {
                view.EndUpdate();
            }
            return node;
        }

        private static void NormalizeNamespaces(XmlElement node, XmlNamespaceManager mgr)
        {
            if (node.HasAttributes)
            {
                List<XmlAttribute> toRemove = null;
                foreach (XmlAttribute a in node.Attributes)
                {
                    string prefix = null;
                    string nsuri = null;
                    if (a.Prefix == "xmlns")
                    {
                        prefix = a.LocalName;
                        nsuri = a.Value;
                    }
                    else if (a.LocalName == "xmlns")
                    {
                        prefix = a.Prefix;
                        nsuri = a.Value;
                    }
                    if (prefix != null && mgr.LookupNamespace(prefix) == nsuri)
                    {
                        toRemove ??= new List<XmlAttribute>();
                        toRemove.Add(a);
                    }
                }
                if (toRemove != null)
                {
                    foreach (XmlAttribute a in toRemove)
                    {
                        node.Attributes.Remove(a);
                    }
                }
            }
        }

        public object GetData(Type format)
        {
            if (format == typeof(string))
            {
                return _xml;
            }
            else if (format == typeof(TreeData))
            {
                return this;
            }
            return null;
        }

        public object GetData(string format)
        {
            if (format == DataFormats.Text || format == DataFormats.UnicodeText ||
                format == DataFormats.GetFormat("XML").Name)
            {
                return _xml;
            }
            else if (format == DataFormats.GetFormat(typeof(TreeData).FullName).Name)
            {
                return this;
            }
            return null;
        }

        public object GetData(string format, bool autoConvert)
        {
            return GetData(format);
        }

        public bool GetDataPresent(Type format)
        {
            return (format == typeof(string) ||
                format == typeof(TreeData));
        }

        public bool GetDataPresent(string format)
        {
            return (format == DataFormats.Text || format == DataFormats.UnicodeText ||
                format == DataFormats.GetFormat("XML").Name ||
                format == DataFormats.GetFormat(typeof(TreeData).FullName).Name);
        }

        public bool GetDataPresent(string format, bool autoConvert)
        {
            return GetDataPresent(format);
        }

        public string[] GetFormats()
        {
            return new string[] {
                 DataFormats.Text,
                 DataFormats.UnicodeText,
                 DataFormats.GetFormat("XML").Name,
                 DataFormats.GetFormat(typeof(TreeData).FullName).Name
             };
        }

        public string[] GetFormats(bool autoConvert)
        {
            return GetFormats();
        }

        public void SetData(object data)
        {
            throw new NotSupportedException();
        }

        public void SetData(Type format, object data)
        {
            throw new NotSupportedException();
        }

        public void SetData(string format, object data)
        {
            throw new NotSupportedException();
        }

        public void SetData(string format, bool autoConvert, object data)
        {
            throw new NotSupportedException();
        }
    }
}
