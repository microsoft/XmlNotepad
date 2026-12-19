using System.Diagnostics;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class RenameAttributeCommand : Command
    {
        private readonly XmlAttribute _original;
        private XmlAttribute _replacement;
        private XmlElement _parent;
        private readonly XmlTreeNode _node;
        private readonly XmlName _name;
        private InsertNodeCommand _namespaceDeclaration;
        private readonly bool _generatePrefixes = true;

        public RenameAttributeCommand(XmlAttribute attr, NodeLabelEditEventArgs e)
        {
            _original = attr;
            _node = e.Node as XmlTreeNode;
            _parent = _original.OwnerElement;
            Debug.Assert(_parent != null);
            _name = XmlHelpers.ParseName(_parent, e.Label, XmlNodeType.Attribute);
            if (!string.IsNullOrEmpty(e.Namespace))
            {
                _name.NamespaceUri = e.Namespace;
            }
        }

        public RenameAttributeCommand(XmlTreeNode node, string newName)
        {
            _original = (XmlAttribute)node.Node;
            _node = node;
            _parent = _original.OwnerElement;
            Debug.Assert(_parent != null);
            _name = XmlHelpers.ParseName(_parent, newName, XmlNodeType.Attribute);
        }

        public RenameAttributeCommand(XmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            _original = (XmlAttribute)node.Node;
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
            XmlAttribute declaration = null;
            // An earlier command in the same edit may have moved the node.
            _parent = _original.OwnerElement;
            if (_generatePrefixes && XmlHelpers.MissingNamespace(_name))
            {
                declaration = XmlHelpers.GenerateNamespaceDeclaration(_parent, _name);
            }
            _replacement = _original.OwnerDocument.CreateAttribute(_name.Prefix, _name.LocalName, _name.NamespaceUri);
            _replacement.Value = _original.Value;
            Redo();
            if (declaration != null)
            {
                _namespaceDeclaration = new InsertNodeCommand(_node, InsertPosition.After, declaration, false, false);
                _namespaceDeclaration.Do();
            }
        }

        public override void Undo()
        {
            _namespaceDeclaration?.Undo();
            _parent.Attributes.InsertBefore(_original, _replacement);
            _parent.RemoveAttributeNode(_replacement);
            _node.Label = _original.Name;
            _node.Node = _original;
            _node.TreeView.SelectedNode = _node;
        }

        public override void Redo()
        {
            _parent.Attributes.InsertBefore(_replacement, _original);
            _parent.RemoveAttributeNode(_original);
            _node.Node = _replacement;
            if (_node.Label != _replacement.Name)
            {
                _node.Label = _replacement.Name;
            }
            _namespaceDeclaration?.Redo();
            _node.TreeView.SelectedNode = _node;
        }
    }
}
