using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class ChangeNodeTypeCommand : Command
    {
        private XmlDocument _doc;
        private XmlNodeType _oldnt = XmlNodeType.Text;
        private XmlNodeType _nt;
        private IXmlTreeView _view;
        private IXmlTreeNode _node;
        private XmlNode _newNode;
        private CompoundCommand _group;
        private IXmlTreeNode _newTreeNode;

        public ChangeNodeTypeCommand(IXmlTreeView view, IXmlTreeNode node, XmlNodeType nt)
        {
            this._doc = view.Document;
            this._nt = nt;
            this._view = view;
            this._node = node;
            XmlNode n = node.Node;
            if (n == null) return;

            init:
            this._oldnt = n.NodeType;
            string innerXml = (_oldnt == XmlNodeType.Element) ? n.InnerXml : SpecialUnescape(_oldnt, n.Value);
            string outerXml = n.OuterXml;
            string qname = n.Name;
            string localName = n.LocalName;
            string ns = n.NamespaceURI;
            bool noName = false;
            if (qname.StartsWith("#"))
            {
                qname = localName = "";
            }
            noName = string.IsNullOrEmpty(qname);

            if (noName && IsNamedNodeType(nt))
            {
                // Try parsing the content of the node as markup! (but first check for special unescaping
                // that we do for nested comment/cdata blocks)                
                PasteXmlCommand paste = new PasteXmlCommand(_doc, view, InsertPosition.Before, new TreeData(innerXml));
                IXmlTreeNode nte = paste.NewNode;
                if (nte != null && IsNamedNodeType(nte.NodeType))
                {
                    // then it worked - we extracted a node with a name, so start over.
                    n = _newNode = nte.Node;
                    goto init;
                }
            }
            if (_newNode == null || _newNode.NodeType != nt)
            {
                switch (nt)
                {
                    case XmlNodeType.Element:
                        if (noName)
                        {
                            qname = "element";
                        }
                        _newNode = _doc.CreateElement(qname, ns);
                        _newNode.InnerXml = innerXml;
                        break;
                    case XmlNodeType.Attribute:
                        if (noName)
                        {
                            qname = "attribute";
                        }
                        _newNode = _doc.CreateAttribute(qname, ns);
                        _newNode.Value = innerXml;
                        break;
                    case XmlNodeType.Comment:
                        _newNode = _doc.CreateComment(SpecialEscape(nt, noName ? innerXml : outerXml));
                        break;
                    case XmlNodeType.ProcessingInstruction:
                        if (noName)
                        {
                            localName = "pi";
                        }
                        _newNode = _doc.CreateProcessingInstruction(localName, innerXml);
                        break;
                    case XmlNodeType.Text:
                        _newNode = _doc.CreateTextNode(noName ? innerXml : outerXml);
                        break;
                    case XmlNodeType.CDATA:
                        _newNode = _doc.CreateCDataSection(SpecialEscape(nt, noName ? innerXml : outerXml));
                        break;
                }
            }
            InsertNodeCommand icmd = new InsertNodeCommand(node, InsertPosition.Before, _newNode, true, true);
            _newTreeNode = icmd.NewNode;
            var del = new DeleteNodeCommand(_doc, node);
            _group = new CompoundCommand(this.Name);
            _group.Add(icmd);
            _group.Add(del);
        }

        static string SpecialEscape(XmlNodeType nt, string value)
        {
            if (nt == XmlNodeType.Comment)
            {
                // Comments cannot contain nested "--", so we do special escaping here.
                return EscapeSequence(value, "<!--", "/*", "-->", "*/");
            }
            else if (nt == XmlNodeType.CDATA)
            {
                // CDATA blocks cannot nest inside CDATA blocks, so we do special escaping for that also,
                return EscapeSequence(value, "<![CDATA[", "/[", "]]>", "]/");
            }
            return value;
        }

        static string SpecialUnescape(XmlNodeType nt, string value)
        {
            if (nt == XmlNodeType.Comment)
            {
                return UnescapeSequence(value, "<!--", "/*", "-->", "*/");
            }
            else if (nt == XmlNodeType.CDATA)
            {
                return UnescapeSequence(value, "<![CDATA[", "/[", "]]>", "]/");
            }
            return value;
        }

        static string EscapeSequence(string value, string start, string open, string end, string close)
        {
            value = value.Replace(start, open);
            value = value.Replace(end, close);
            return value;
        }

        static string UnescapeSequence(string value, string start, string open, string end, string close)
        {
            Debug.Assert(open.Length == 2 && close.Length == 2);
            char a = open[0];
            char b = open[1];
            char x = close[0];
            char y = close[1];
            StringBuilder sb = new StringBuilder();
            int depth = 0;
            for (int i = 0, n = value.Length; i < n; i++)
            {
                char c = value[i];
                if (c == a && i + 1 < n && value[i + 1] == b)
                {
                    if (depth == 0)
                    {
                        sb.Append(start);
                    }
                    else
                    {
                        sb.Append(a);
                        sb.Append(b);
                    }
                    depth++;
                    i++;
                }
                else if (c == x && i + 1 < n && value[i + 1] == y)
                {
                    depth--;
                    if (depth == 0)
                    {
                        sb.Append(end);
                    }
                    else
                    {
                        sb.Append(x);
                        sb.Append(y);
                    }
                    i++;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        bool IsNamedNodeType(XmlNodeType nt)
        {
            switch (nt)
            {
                case XmlNodeType.Attribute:
                case XmlNodeType.Element:
                case XmlNodeType.ProcessingInstruction:
                    return true;
            }
            return false;
        }

        public IXmlTreeNode NewNode
        {
            get
            {
                return _newTreeNode;
            }
        }

        public override bool IsNoop
        {
            get { return false; }
        }
        public override string Name
        {
            get { return string.Format(Strings.ChangeNodeCommand, _nt.ToString()); }
        }
        public override void Do()
        {
            this._view.BeginUpdate();
            try
            {
                _group.Do();
            }
            finally
            {
                this._view.EndUpdate();
            }
        }
        public override void Redo()
        {
            this._view.BeginUpdate();
            try
            {
                _group.Redo();
            }
            finally
            {
                this._view.EndUpdate();
            }

        }
        public override void Undo()
        {
            this._view.BeginUpdate();
            try
            {
                _group.Undo();
            }
            finally
            {
                this._view.EndUpdate();
            }
        }
    }

}
