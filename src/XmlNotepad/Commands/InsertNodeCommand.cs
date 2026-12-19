using System;
using System.Diagnostics;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class InsertNodeCommand : Command
    {
        private readonly XmlTreeView _view;
        private readonly XmlDocument _doc;
        private readonly bool _selectNewNode = true;
        private readonly bool _expandNewNode = true;

        private XmlTreeNode _newNode;
        private XmlTreeParent _parent;
        private XmlNode _createdNode;
        private int _index;
        private XmlNodeType _type;
        private InsertPosition _position;

        public InsertNodeCommand(XmlTreeView view)
        {
            _view = view;
            _newNode = view.CreateTreeNode();
            _doc = view.Model.Document;
            _position = InsertPosition.Child;
        }

        public InsertNodeCommand(XmlTreeNode target, InsertPosition position, XmlNode xnode, bool selectNewNode, bool expandNewNode)
        {
            _view = target.XmlTreeView;
            _doc = _view.Model.Document;
            _type = xnode.NodeType;
            _newNode = new XmlTreeNode(_view, xnode);
            Initialize(_newNode, target, position);
            _selectNewNode = selectNewNode;
            _expandNewNode = expandNewNode;
        }

        public override string Name => SR.InsertNodeCommand;
        public override bool IsNoop => false;
        public bool RequiresName { get; private set; }
        public XmlTreeNode NewNode => _newNode;

        public bool Initialize(XmlTreeNode n, InsertPosition position, XmlNodeType type)
        {
            _position = n == null ? InsertPosition.Child : position;
            _type = type;
            RequiresName = type is XmlNodeType.Attribute or XmlNodeType.Element or XmlNodeType.ProcessingInstruction;
            _newNode.NodeType = type;
            _parent = n == null ? new XmlTreeParent(_view.TreeView, _doc) : new XmlTreeParent(_view, _doc, n);
            var target = n == null ? _doc : n.Node;
            if (!CanInsertNode(_position, type, target))
            {
                return false;
            }

            if (_position == InsertPosition.Child)
            {
                _parent.SetParent(n);
                _index = _parent.AttributeCount;
                if (type != XmlNodeType.Attribute)
                {
                    _index += _parent.ChildCount;
                }
            }
            else
            {
                SetSiblingPosition(n, type == XmlNodeType.Attribute);
            }
            return true;
        }

        private bool CanInsertNode(InsertPosition position, XmlNodeType type, XmlNode target)
        {
            if (position == InsertPosition.Before && target?.NodeType == XmlNodeType.XmlDeclaration)
            {
                return false;
            }

            if (type == XmlNodeType.Element && position != InsertPosition.Child &&
                _parent.IsRoot && _parent.Document?.DocumentElement != null)
            {
                return false;
            }

            var parent = position == InsertPosition.Child ? target : _parent.ParentNode;
            return XmlHelpers.CanInsertChild(parent?.NodeType ?? XmlNodeType.None, type);
        }

        public void Initialize(XmlTreeNode newNode, XmlTreeNode target, InsertPosition position)
        {
            _newNode = newNode;
            RequiresName = false;
            _position = position;
            if (target == null)
            {
                _parent = new XmlTreeParent(_view.TreeView, _doc);
                _position = InsertPosition.Child;
                _index = _view.TreeView.Nodes.Count;
                return;
            }

            _parent = new XmlTreeParent(_view, _doc, target);
            if (position == InsertPosition.Child)
            {
                if (target.NodeType is XmlNodeType.Element or XmlNodeType.Document)
                {
                    _parent.SetParent(target);
                    _index = newNode.NodeImage == NodeImage.Attribute ? _parent.AttributeCount : target.Children.Count;
                    return;
                }
                _position = InsertPosition.After;
            }

            SetSiblingPosition(target, newNode.Node is XmlAttribute);
        }

        private void SetSiblingPosition(XmlTreeNode target, bool isAttribute)
        {
            // Attributes and child nodes meet at a single boundary in the tree.
            if (isAttribute != (target.Node is XmlAttribute))
            {
                _index = _parent.AttributeCount;
                _position = InsertPosition.Before;
            }
            else
            {
                _index = target.Index;
            }
        }

        public XmlNode CreateNode(XmlNode context, string name, string namespaceOverride)
        {
            switch (_type)
            {
                case XmlNodeType.Attribute:
                case XmlNodeType.Element:
                    XmlName qname = XmlHelpers.ParseName(context, name, _type);
                    if (!string.IsNullOrEmpty(namespaceOverride))
                    {
                        qname.NamespaceUri = namespaceOverride;
                    }
                    if (_type == XmlNodeType.Element)
                    {
                        return _doc.CreateElement(qname.Prefix, qname.LocalName, qname.NamespaceUri);
                    }
                    return qname.Prefix == null
                        ? _doc.CreateAttribute(qname.LocalName)
                        : _doc.CreateAttribute(qname.Prefix, qname.LocalName, qname.NamespaceUri);
                case XmlNodeType.CDATA:
                    return _doc.CreateCDataSection(string.Empty);
                case XmlNodeType.Comment:
                    return _doc.CreateComment(string.Empty);
                case XmlNodeType.DocumentType:
                    XmlConvert.VerifyName(name);
                    return _doc.CreateDocumentType(name, null, null, null);
                case XmlNodeType.ProcessingInstruction:
                    XmlConvert.VerifyName(name);
                    return name == "xml"
                        ? _doc.CreateXmlDeclaration("1.0", null, null)
                        : _doc.CreateProcessingInstruction(name, string.Empty);
                case XmlNodeType.Text:
                    return _doc.CreateTextNode(string.Empty);
                default:
                    throw new InvalidOperationException(string.Format(SR.UnexpectedNodeType, _type));
            }
        }

        public XmlNode CreateDocumentElement(string namespaceUri, string name)
        {
            return _doc.CreateElement(name, namespaceUri);
        }

        public XmlNode XmlNode
        {
            get { return _newNode.Node; }
            set
            {
                _parent.Insert(_index, _position, value);
                _newNode.Node = _createdNode = value;
                _view.TreeView.OnSelectionChanged();
            }
        }

        public override void Do()
        {
            Debug.Assert(_parent != null);
            _view.BeginUpdate();
            try
            {
                _parent.Insert(_index, _position, _newNode, _selectNewNode);
                if (RequiresName)
                {
                    Debug.Assert(_newNode != null);
                    if (_createdNode != null && _newNode.Node == null)
                    {
                        this.XmlNode = _createdNode;
                    }
                    Debug.Assert(_view != null);
                    if (_selectNewNode)
                    {
                        _view.SelectedNode = _newNode;
                        _newNode.XmlTreeView.ScrollIntoView(_newNode);
                    }
                }
                else if (_newNode.Node == null)
                {
                    this.XmlNode = CreateNode(null, null, null);
                    _view.OnNodeInserted(_newNode);
                }
                if (_expandNewNode)
                {
                    _newNode.Expand();
                }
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
                if (_newNode.IsEditing)
                {
                    _newNode.EndEdit(true);
                }
                var parent = new XmlTreeParent(_view, _doc, _newNode);
                parent.Remove(_newNode);
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Redo() => Do();
    }
}
