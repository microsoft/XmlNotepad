using System.Collections.Generic;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class RenameElementCommand : Command
    {
        private readonly XmlElement _original;
        private XmlElement _replacement;
        private XmlNode _parent;
        private readonly XmlTreeNode _node;
        private readonly XmlName _name;
        private InsertNodeCommand _namespaceDeclaration;
        private readonly bool _generatePrefixes = true;

        public RenameElementCommand(XmlElement n, NodeLabelEditEventArgs e)
        {
            _original = n;
            _node = e.Node as XmlTreeNode;
            _name = XmlHelpers.ParseName(n, e.Label, n.NodeType);
            if (!string.IsNullOrEmpty(e.Namespace))
            {
                _name.NamespaceUri = e.Namespace;
            }
        }

        public RenameElementCommand(XmlTreeNode node, string newName)
        {
            _original = (XmlElement)node.Node;
            _node = node;
            _name = XmlHelpers.ParseName(_original, newName, node.NodeType);
        }

        public RenameElementCommand(XmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            _original = (XmlElement)node.Node;
            _node = node;
            _name = newName;
            _generatePrefixes = autoGenPrefixes;
        }

        public override string Name => SR.EditNameCommand;

        public override bool IsNoop =>
            _original.LocalName == _name.LocalName && _original.Prefix == _name.Prefix &&
            _original.NamespaceURI == _name.NamespaceUri;

        public override void Do()
        {
            // An earlier command in the same edit may have moved the node.
            _parent = _original.ParentNode;
            XmlAttribute declaration = null;
            if (_generatePrefixes && XmlHelpers.MissingNamespace(_name))
            {
                declaration = XmlHelpers.GenerateNamespaceDeclaration(_original, _name);
            }
            _replacement = _original.OwnerDocument.CreateElement(_name.Prefix, _name.LocalName, _name.NamespaceUri);
            Redo();
            if (declaration != null)
            {
                _namespaceDeclaration = new InsertNodeCommand(_node, InsertPosition.Child, declaration, false, false);
                _namespaceDeclaration.Do();
            }
        }

        public override void Undo()
        {
            _node.XmlTreeView.BeginUpdate();
            try
            {
                _namespaceDeclaration?.Undo();
                MoveContents(_replacement, _original);
                _parent.ReplaceChild(_original, _replacement);
                _node.Node = _original;
                _node.TreeView.SelectedNode = _node;
            }
            finally
            {
                _node.XmlTreeView.EndUpdate();
            }
        }

        public override void Redo()
        {
            _node.XmlTreeView.BeginUpdate();
            try
            {
                MoveContents(_original, _replacement);
                _parent.ReplaceChild(_replacement, _original);
                _node.Node = _replacement;
                _namespaceDeclaration?.Redo();
                _node.TreeView.SelectedNode = _node;
            }
            finally
            {
                _node.XmlTreeView.EndUpdate();
            }
        }

        // Default attributes are supplied by the replacement element's schema.
        private static void MoveContents(XmlElement from, XmlElement to)
        {
            var move = new List<XmlAttribute>();
            foreach (XmlAttribute a in from.Attributes)
            {
                if (a.Specified)
                {
                    move.Add(a);
                }
            }
            foreach (XmlAttribute a in move)
            {
                from.Attributes.Remove(a);
                to.Attributes.Append(a);
            }
            while (from.HasChildNodes)
            {
                to.AppendChild(from.FirstChild);
            }
        }
    }
}
