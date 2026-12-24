using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{


    /// <summary>
    /// </summary>
    public class InsertNodeCommand : Command
    {
        private IXmlTreeView _view;
        private XmlDocument _doc;

        private IXmlTreeNode _newNode;
        private XmlTreeParent _parent;

        private XmlNode _theNode;
        private int _pos;
        private XmlNodeType _type;
        private bool _requiresName;
        private InsertPosition _position;
        private bool _selectNewNode = true;
        private bool _expandNewNode = true;

        /// <summary>
        /// Insert a new element as a sibling or child of current node. This command can create
        /// new XmlTreeNodes and new XmlNodes to go with it, or it can 
        /// </summary>
        public InsertNodeCommand(IXmlTreeView view)
        {
            this._view = view;
            this._newNode = view.CreateTreeNode(null); // UI exists but XmlNode cannot be created yet.
            this._doc = view.Document;
            this._position = InsertPosition.Child;
        }

        /// <summary>
        /// Insert an existing XmlNode into the tree and create a corresponding XmlTreeNode for it.
        /// </summary>
        /// <param name="target">Anchor point for insertion</param>
        /// <param name="position">Where to insert the new node relative to target node</param>
        /// <param name="xnode">Provided XmlNode that the new XmlTreeNode will wrap</param>
        /// <param name="selectNewNode">Whether to select the node in the tree after it's inserted.</param>
        public InsertNodeCommand(IXmlTreeNode target, InsertPosition position, XmlNode xnode, bool selectNewNode, bool expandNewNode)
        {
            this._view = target.XmlTreeView;
            this._doc = this._view.Document;
            this._position = position;
            this._type = xnode.NodeType;
            this._newNode = this._view.CreateTreeNode(xnode);
            Initialize(_newNode, target, position);
            this._selectNewNode = selectNewNode;
            this._expandNewNode = expandNewNode;
        }

        public override string Name { get { return Strings.InsertNodeCommand; } }

        // Returns false if the given insertion is illegal
        public bool Initialize(IXmlTreeNode n, InsertPosition position, XmlNodeType type)
        {
            this._position = position;
            this._type = type;
            XmlNode xn = null;
            this._newNode.NodeType = type;
            if (n != null)
            {
                this._parent = new XmlTreeParent(_view, _doc, n);
                xn = n.Node;
            }
            else
            {
                position = InsertPosition.Child; ;
                xn = _view.Document;
                this._parent = new XmlTreeParent(_view, _view.Document);
            }
            bool result = CanInsertNode(position, type, xn);
            if (result)
            {
                if (position == InsertPosition.Child)
                {
                    if (xn != null) _parent.SetParent(n);
                    _pos = _parent.AttributeCount;
                    if (type != XmlNodeType.Attribute)
                        _pos += _parent.ChildCount;
                }
                else
                {
                    if (type == XmlNodeType.Attribute ^ xn is XmlAttribute)
                    {
                        _pos = this._parent.AttributeCount;
                        this._position = InsertPosition.Before;
                    }
                    else if (n != null)
                    {
                        _pos = n.Index;
                    }
                }
            }
            return result;
        }

        static bool[][] insertMap = new bool[][] {
        // child -> parent                          None,  Element, Attribute, Text,  CDATA, EntityRef, Entity, PI,    Comment, Doc,   DOCTYPE, Frag,  Notation, WhiteSpace, SigWS, EndElement, EndEntity, XmlDecl                                                
        /* None                     */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* Element,                 */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* Attribute,               */ new bool[] { false, true,    false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* Text,                    */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   false, false,   true,  false,    false,      false, false,      false,     false },
        /* CDATA,                   */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   false, false,   true,  false,    false,      false, false,      false,     false },
        /* EntityReference,         */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   false, false,   true,  false,    false,      false, false,      false,     false },
        /* Entity,                  */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* ProcessingInstruction,   */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* Comment,                 */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* Document,                */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* DocumentType,            */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* DocumentFragment,        */ new bool[] { false, true,    false,     false, false, false,     false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* Notation,                */ new bool[] { false, false,   false,     false, false, true,      false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* Whitespace,              */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* SignificantWhitespace,   */ new bool[] { false, true,    false,     false, false, true,      false,  false, false,   true,  false,   true,  false,    false,      false, false,      false,     false },
        /* EndElement,              */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* EndEntity,               */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   false, false,   false, false,    false,      false, false,      false,     false },
        /* XmlDeclaration           */ new bool[] { false, false,   false,     false, false, false,     false,  false, false,   true,  false,   false, false,    false,      false, false,      false,     false }
        };

        private bool CanInsertNode(InsertPosition position, XmlNodeType type, XmlNode xn)
        {
            if (position == InsertPosition.Before && xn.NodeType == XmlNodeType.XmlDeclaration)
            {
                return false; // cannot insert anything before xml declaration.
            }
            if (position != InsertPosition.Child)
            {
                xn = _parent.ParentNode;
            }
            XmlNodeType parentType = (xn != null) ? xn.NodeType : XmlNodeType.None;
            bool result = insertMap[(int)type][(int)parentType];

            // Check a few extra things...
            switch (type)
            {
                case XmlNodeType.Attribute:
                    this._requiresName = true;
                    break;
                case XmlNodeType.Element:
                    this._requiresName = true;
                    if (position != InsertPosition.Child && _parent.IsRoot && _parent.Document != null && _parent.Document.DocumentElement != null)
                    {
                        result = false; // don't allow multiple root elements.
                    }
                    break;
                case XmlNodeType.ProcessingInstruction:
                    this._requiresName = true;
                    break;
            }
            return result;
        }

        public void Initialize(IXmlTreeNode newNode, IXmlTreeNode target, InsertPosition position)
        {
            this._newNode = newNode;
            this._position = position;

            if (target == null)
            {
                this._parent = new XmlTreeParent(this._view, this._doc);
            }
            else
            {
                this._parent = new XmlTreeParent(this._view, this._doc, target);
                if (position == InsertPosition.Child)
                {
                    if (CanHaveChildren(target))
                    {
                        this._parent.SetParent(target);
                    }
                    else
                    {
                        // if it's not an element it cannot have children!
                        this._position = InsertPosition.After;
                    }
                }
            }
            if (position == InsertPosition.Child)
            {
                if (target == null)
                {
                    // inserting at root level
                    this._pos = this._view.ChildCount;
                }
                else
                {
                    if (!CanHaveChildren(target))
                    {
                        this._position = InsertPosition.After;
                    }
                    if (newNode.NodeType == XmlNodeType.Attribute)
                    {
                        this._pos = this._parent.AttributeCount;
                    }
                    else if (target != null)
                    {
                        this._pos = target.ChildCount;
                    }
                }
            }
            if (this._position != InsertPosition.Child)
            {
                if (target.Node is XmlAttribute ^ newNode.Node is XmlAttribute)
                {
                    _pos = this._parent.AttributeCount;
                    this._position = InsertPosition.Before;
                }
                else if (target != null)
                {
                    this._pos = target.Index;
                }
            }
        }
        bool CanHaveChildren(IXmlTreeNode target)
        {
            return target.NodeType == XmlNodeType.Element ||
                    target.NodeType == XmlNodeType.Document;
        }
        public bool RequiresName
        {
            get { return this._requiresName; }
        }
        public IXmlTreeNode NewNode
        {
            get { return this._newNode; }
        }

        public XmlNode CreateNode(XmlNode context, string name, string namespaceOverride)
        {
            XmlNode n = null;
            switch (_type)
            {
                case XmlNodeType.Attribute:
                    {
                        XmlName qname = XmlHelpers.ParseName(context, name, _type);
                        if (!string.IsNullOrEmpty(namespaceOverride))
                        {
                            qname.NamespaceUri = namespaceOverride;
                        }
                        if (qname.Prefix == null)
                        {
                            n = _doc.CreateAttribute(qname.LocalName);
                        }
                        else
                        {
                            n = _doc.CreateAttribute(qname.Prefix, qname.LocalName, qname.NamespaceUri);
                        }
                    }
                    break;
                case XmlNodeType.CDATA:
                    n = _doc.CreateCDataSection("");
                    break;
                case XmlNodeType.Comment:
                    n = _doc.CreateComment("");
                    break;
                case XmlNodeType.DocumentType:
                    XmlConvert.VerifyName(name);
                    n = _doc.CreateDocumentType(name, null, null, null);
                    break;
                case XmlNodeType.Element:
                    {
                        XmlName qname = XmlHelpers.ParseName(context, name, _type);
                        if (!string.IsNullOrEmpty(namespaceOverride))
                        {
                            qname.NamespaceUri = namespaceOverride;
                        }
                        n = _doc.CreateElement(qname.Prefix, qname.LocalName, qname.NamespaceUri);
                        break;
                    }
                case XmlNodeType.ProcessingInstruction:
                    XmlConvert.VerifyName(name);
                    if (name == "xml")
                    {
                        n = _doc.CreateXmlDeclaration("1.0", null, null);
                    }
                    else
                    {
                        n = _doc.CreateProcessingInstruction(name, "");
                    }
                    break;
                case XmlNodeType.Text:
                    n = _doc.CreateTextNode("");
                    break;
                default:
                    throw new ApplicationException(string.Format(Strings.UnexpectedNodeType, _type.ToString()));
            }
            return n;
        }
        public XmlNode CreateDocumentElement(string namespaceUri, string name)
        {
            XmlNode n = null;
            n = _doc.CreateElement(name, namespaceUri);
            return n;
        }
        public XmlNode XmlNode
        {
            get { return _newNode.Node; }
            set
            {
                _parent.Insert(this._pos, this._position, value);
                _newNode.Node = this._theNode = value;
                // _view.TreeView.OnSelectionChanged();
                _view.SelectedNode = _newNode;
            }
        }
        public override bool IsNoop
        {
            get
            {
                return false;
            }
        }
        public override void Do()
        {
            Debug.Assert(_parent != null);
            this._view.BeginUpdate();
            try
            {
                _parent.Insert(this._pos, this._position, _newNode, this._selectNewNode);
                if (this.RequiresName)
                {
                    Debug.Assert(_newNode != null);
                    if (this._theNode != null && _newNode.Node == null)
                    {
                        this.XmlNode = this._theNode;
                    }
                    Debug.Assert(_view != null);
                    if (_selectNewNode)
                    {
                        this._view.SelectedNode = _newNode;
                        var xView = _newNode.XmlTreeView;
                        xView.ScrollIntoView(_newNode);
                    }
                }
                else if (_newNode.Node == null)
                {
                    this.XmlNode = CreateNode(null, null, null);
                    this._view.OnNodeInserted(_newNode);
                }
                if (_expandNewNode)
                {
                    _newNode.Expand();
                }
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
                XmlTreeParent np = new XmlTreeParent(this._view, this._doc, _newNode);
                np.Remove(_newNode);
            }
            finally
            {
                this._view.EndUpdate();
            }
        }
        public override void Redo()
        {
            Do();
        }

    }

}
