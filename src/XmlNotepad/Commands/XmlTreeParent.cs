using System;
using System.Diagnostics;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class XmlTreeParent
    {
        private readonly XmlNode _originalParent;
        private XmlTreeNode _parent;

        public XmlTreeParent(TreeView view, XmlDocument doc)
        {
            View = view;
            Document = doc;
            ParentNode = doc;
        }

        public XmlTreeParent(XmlTreeView xview, XmlDocument doc, XmlTreeNode node)
            : this(xview.TreeView, doc, node)
        {
        }

        public XmlTreeParent(TreeView view, XmlDocument doc, XmlTreeNode node)
            : this(view, doc)
        {
            IsNodeInTree = node.TreeView == view;
            _parent = (XmlTreeNode)node.Parent;
            // Top-level tree nodes belong to the document. Attributes belong to their owner element.
            ParentNode = _parent?.Node ?? doc;
            _originalParent = ParentNode;
        }

        public TreeView View { get; }
        public XmlDocument Document { get; private set; }
        public XmlNode ParentNode { get; private set; }
        public bool IsNodeInTree { get; }
        public bool IsRoot => ParentNode is XmlDocument;
        public bool IsElement => ParentNode is XmlElement;
        public int AttributeCount => ParentNode.Attributes?.Count ?? 0;
        public int ChildCount => ParentNode.HasChildNodes ? ParentNode.ChildNodes.Count : 0;
        public int Count => Children.Count;

        private TreeNodeCollection Children => _parent?.Children ?? View.Nodes;

        public XmlTreeNode GetChild(int i) => (XmlTreeNode)Children[i];

        public void SetParent(XmlTreeNode parent)
        {
            _parent = parent;
            if (parent?.Node != null)
            {
                ParentNode = parent.Node;
                Document = ParentNode.OwnerDocument;
            }
        }

        public void Insert(int pos, InsertPosition position, XmlTreeNode n, bool selectIt)
        {
            if (n.Node != null)
            {
                Insert(pos, position, n.Node);
            }

            int index = position == InsertPosition.After ? pos + 1 : pos;
            Children.Insert(index, n);
            if (selectIt && _parent != null && !_parent.IsExpanded)
            {
                _parent.Expand();
            }
            n.Invalidate();
            if (selectIt)
            {
                View.SelectedNode = n;
            }
        }

        public void Insert(int i, InsertPosition position, XmlNode n)
        {
            if (n == null) return;
            if (n is XmlAttribute attribute)
            {
                Debug.Assert(ParentNode is XmlElement);
                var attributes = ParentNode.Attributes;
                if (attributes[attribute.LocalName, attribute.NamespaceURI] != null)
                {
                    throw new InvalidOperationException(SR.DuplicateAttribute);
                }
                if (i >= attributes.Count)
                {
                    attributes.Append(attribute);
                }
                else if (position == InsertPosition.After)
                {
                    attributes.InsertAfter(attribute, attributes[i]);
                }
                else
                {
                    attributes.InsertBefore(attribute, attributes[i]);
                }
                return;
            }

            // The tree lists attributes before children, but the DOM indexes them separately.
            XmlNode sibling = ParentNode.ChildNodes[i - AttributeCount];
            if (sibling == null)
            {
                ParentNode.AppendChild(n);
            }
            else if (position == InsertPosition.After)
            {
                ParentNode.InsertAfter(n, sibling);
            }
            else
            {
                ParentNode.InsertBefore(n, sibling);
            }
        }

        public void Remove(XmlTreeNode n)
        {
            if (n.Node != null)
            {
                Remove(n.Node);
            }
            n.Remove();
        }

        private void Remove(XmlNode n)
        {
            if (n != null && _originalParent != null)
            {
                if (n.NodeType == XmlNodeType.Attribute)
                {
                    Debug.Assert(_originalParent is XmlElement);
                    _originalParent.Attributes.Remove((XmlAttribute)n);
                }
                else
                {
                    _originalParent.RemoveChild(n);
                }
            }
        }
    }
}
