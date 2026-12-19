using System;
using System.Diagnostics;
using System.Text;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class ChangeNodeTypeCommand : Command
    {
        private readonly XmlNodeType _newType;
        private readonly XmlTreeView _view;
        private readonly CompoundCommand _group;

        public ChangeNodeTypeCommand(XmlTreeView view, XmlTreeNode node, XmlNodeType nt)
        {
            _view = view;
            _newType = nt;
            if (node.Node == null) return;

            XmlDocument document = view.Model.Document;
            XmlNode replacement = ConvertNode(document, node.Node, nt);
            var insert = new InsertNodeCommand(node, InsertPosition.Before, replacement, true, true);
            NewNode = insert.NewNode;
            _group = new CompoundCommand(Name);
            _group.Add(insert);
            _group.Add(new DeleteNodeCommand(document, node));
        }

        private XmlNode ConvertNode(XmlDocument document, XmlNode source, XmlNodeType type)
        {
            // Comments and CDATA can contain a serialized element from a previous conversion.
            if (source.Name.StartsWith("#", StringComparison.Ordinal) && IsNamedNodeType(type))
            {
                string markup = SpecialUnescape(source.NodeType, source.Value);
                var paste = new PasteNodeCommand(document, _view, InsertPosition.Before, new TreeData(markup));
                if (paste.NewNode?.Node is XmlNode parsed && IsNamedNodeType(parsed.NodeType))
                {
                    if (parsed.NodeType == type) return parsed;
                    source = parsed;
                }
            }

            bool named = !string.IsNullOrEmpty(source.Name) && !source.Name.StartsWith("#", StringComparison.Ordinal);
            string content = source is XmlElement ? source.InnerXml : SpecialUnescape(source.NodeType, source.Value);
            switch (type)
            {
                case XmlNodeType.Element:
                    var element = document.CreateElement(named ? source.Name : "element", source.NamespaceURI);
                    element.InnerXml = content;
                    return element;
                case XmlNodeType.Attribute:
                    var attribute = document.CreateAttribute(named ? source.Name : "attribute", source.NamespaceURI);
                    attribute.Value = content;
                    return attribute;
                case XmlNodeType.ProcessingInstruction:
                    return document.CreateProcessingInstruction(named ? source.LocalName : "pi", content);
                case XmlNodeType.Comment:
                    return document.CreateComment(SpecialEscape(type, named ? source.OuterXml : content));
                case XmlNodeType.Text:
                    return document.CreateTextNode(named ? source.OuterXml : content);
                case XmlNodeType.CDATA:
                    return document.CreateCDataSection(SpecialEscape(type, named ? source.OuterXml : content));
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        private static string SpecialEscape(XmlNodeType nt, string value)
        {
            if (nt == XmlNodeType.Comment)
            {
                return EscapeSequence(value, "<!--", "/*", "-->", "*/");
            }
            else if (nt == XmlNodeType.CDATA)
            {
                return EscapeSequence(value, "<![CDATA[", "/[", "]]>", "]/");
            }
            return value;
        }

        private static string SpecialUnescape(XmlNodeType nt, string value)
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

        private static string EscapeSequence(string value, string start, string open, string end, string close)
        {
            value = value.Replace(start, open);
            value = value.Replace(end, close);
            return value;
        }

        private static string UnescapeSequence(string value, string start, string open, string end, string close)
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

        private static bool IsNamedNodeType(XmlNodeType type) =>
            type is XmlNodeType.Attribute or XmlNodeType.Element or XmlNodeType.ProcessingInstruction;

        public XmlTreeNode NewNode { get; }
        public override bool IsNoop => _group == null;
        public override string Name => string.Format(SR.ChangeNodeCommand, _newType);

        public override void Do()
        {
            _view.BeginUpdate();
            try
            {
                _group.Do();
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Redo()
        {
            _view.BeginUpdate();
            try
            {
                _group.Redo();
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Undo()
        {
            _view.BeginUpdate();
            try
            {
                _group.Undo();
            }
            finally
            {
                _view.EndUpdate();
            }
        }
    }
}
