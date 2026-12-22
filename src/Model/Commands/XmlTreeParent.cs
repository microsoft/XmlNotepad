using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public enum InsertPosition { Child, Before, After }

    /// <summary>
    /// An class that defines the glues between the Model and your UI layer via the interfaces
    /// IXmlTreeNode and IXmlTreeView.
    /// </summary>
    public class XmlTreeParent
    {
        private bool _nodeInTree;    // is the reference node in the tree?
        private IXmlTreeNode _parent;
        private IXmlTreeView _view;
        private XmlNode _xparent;
        private XmlNode _originalParent;
        private XmlDocument _doc;

        // There is no reference node, so the parent is the TreeView and XmlDocument.
        public XmlTreeParent(IXmlTreeView view, XmlDocument doc)
        {
            this._view = view;
            this._doc = doc;
            this._xparent = doc;
        }

        // This constructor takes the reference node
        public XmlTreeParent(IXmlTreeView view, XmlDocument doc, IXmlTreeNode node)
        {
            //this.node = node;
            if (node != null) this._nodeInTree = ((IXmlTreeView)node.XmlTreeView == view);
            this._view = view;
            this._doc = doc;
            this._parent = node.ParentNode;

            //this.xnode = node.Node;
            if (node.ParentNode != null)
            {
                this._xparent = ((IXmlTreeNode)node.ParentNode).Node;
            }
            else if (node.Node != null)
            {
                this._xparent = node.Node.ParentNode;
            }
            if (this._xparent == null)
            {
                this._xparent = this._doc;
            }
            _originalParent = this._xparent;
            if (this._parent == null)
            {
                this._xparent = this._originalParent = this._doc;
            }
        }

        public int Count
        {
            get
            {
                if (_parent != null) return _parent.ChildCount;
                return _view.ChildCount;
            }
        }

        public IXmlTreeView View
        {
            get { return this._view; }
        }
        public XmlDocument Document
        {
            get { return this._doc; }
        }
        public bool IsNodeInTree
        {
            get { return this._nodeInTree; }
        }
        public IXmlTreeNode GetChild(int i)
        {
            if (_parent != null) return (IXmlTreeNode)_parent.GetChild(i);
            return (IXmlTreeNode)_view.GetChild(i);
        }
        public void SetParent(IXmlTreeNode parent)
        {
            this._parent = parent;
            if (parent != null && parent.Node != null)
            {
                this.SetXmlParent(parent.Node);
            }
        }
        void SetXmlParent(XmlNode parent)
        {
            if (parent != null)
            {
                this._xparent = parent;
                _doc = _xparent.OwnerDocument;
            }
        }
        public bool IsRoot
        {
            get { return _xparent == null || _xparent is XmlDocument; }
        }
        public bool IsElement
        {
            get { return _xparent is XmlElement; }
        }
        public XmlNode ParentNode
        {
            get { return this._xparent; }
        }
        public int AttributeCount
        {
            get
            {
                if (_xparent == null || _xparent.Attributes == null) return 0;
                return _xparent.Attributes.Count;
            }
        }
        public int ChildCount
        {
            get
            {
                if (_xparent != null && _xparent.HasChildNodes)
                    return _xparent.ChildNodes.Count;
                return 0;
            }
        }

        /// <summary>
        /// Insert the given node into this parent at the given child ordinal position "pos" and
        /// with the additional relative location defined by the InsertPosition with an already
        /// created UI element "n", so used for "Undo" or "Redo" for example when UI element already
        /// exists.
        /// </summary>
        /// <param name="pos">The ordinal that locates the node we are modifying in this parent.</param>
        /// <param name="position">Relative position from the select node at index 'pos' </param>
        /// <param name="n">The parametrized XmlTreeNode type</param>
        /// <param name="selectIt">Select the new node</param>
        public void Insert(int pos, InsertPosition position, IXmlTreeNode n, bool selectIt)
        {
            if (n.Node != null)
            {
                this.Insert(pos, position, n.Node);
            }

            int i = pos;
            if (position == InsertPosition.After) i++;
            if (_parent == null)
            {
                _view.Insert(i, n);
            }
            else
            {
                _parent.Insert(i, n);
                if (selectIt && !_parent.IsExpanded) 
                {
                    _parent.Expand(); // this will change image index of leaf nodes. 
                }
            }
            n.Invalidate(); 
            if (selectIt)
            {
                _view.SelectedNode = n;
            }
        }

        /// <summary>
        /// Insert the given new XmlNode into the tree at the given position.
        /// </summary>
        /// <param name="pos">The ordinal that locates the node we are modifying in this parent.</param>
        /// <param name="position">Relative position from the select node at index 'pos' </param>
        /// <param name="n">The new XmlNode to insert.</param>
        public void Insert(int i, InsertPosition position, XmlNode n)
        {
            if (n == null) return;
            if (n.NodeType == XmlNodeType.Attribute)
            {
                // Debug.Assert(this._xparent is XmlElement);
                XmlElement pe = (XmlElement)this._xparent;
                if (pe.Attributes != null)
                {
                    XmlNode already = pe.Attributes.GetNamedItem(n.LocalName, n.NamespaceURI);
                    if (already != null)
                    {
                        throw new ApplicationException(Strings.DuplicateAttribute);
                    }
                }
                if (pe.Attributes != null && i < pe.Attributes.Count)
                {
                    XmlAttribute refNode = this._xparent.Attributes[i];
                    if (position == InsertPosition.After)
                    {
                        pe.Attributes.InsertAfter((XmlAttribute)n, refNode);
                    }
                    else
                    {
                        pe.Attributes.InsertBefore((XmlAttribute)n, refNode);
                    }
                }
                else
                {
                    pe.Attributes.Append((XmlAttribute)n);
                }
            }
            else
            {
                i -= this.AttributeCount;
                if (this._xparent.HasChildNodes && i < this._xparent.ChildNodes.Count)
                {
                    XmlNode refNode = this._xparent.ChildNodes[i];
                    if (position == InsertPosition.After)
                    {
                        this._xparent.InsertAfter(n, refNode);
                    }
                    else
                    {
                        this._xparent.InsertBefore(n, refNode);
                    }
                }
                else
                {
                    this._xparent.AppendChild(n);
                }
            }
        }

        /// <summary>
        /// Remove this XmlNode from the current tree parent.
        /// </summary>
        /// <param name="n">The node to remove</param>
        public void Remove(IXmlTreeNode n)
        {
            if (n.Node != null)
            {
                Remove(n.Node); 
            }
            n.Remove();
        }

        void Remove(XmlNode n)
        {
            if (n != null && this._originalParent != null)
            {
                if (n.NodeType == XmlNodeType.Attribute)
                {
                    //Debug.Assert(this._originalParent is XmlElement);
                    this._originalParent.Attributes.Remove((XmlAttribute)n);
                }
                else
                {
                    this._originalParent.RemoveChild(n);
                }
            }
        }
    }
}
