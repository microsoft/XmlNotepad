using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    /// <summary>
    /// This is an interface to be implemented by the UI layer, it represents the UI
    /// for a single XmlNode. This UI can be lazily created, so there is no guarantee
    /// that all IXmlTreeNodes exist for the whole document. This class also provides
    /// a way to expand/collapse the UI tree.
    /// </summary>
    public interface IXmlTreeNode
    {
        /// <summary>
        /// The node type of the XmlNode. During change type commands this can be set to a different node type.
        /// </summary>
        XmlNodeType NodeType { get; set;  }
        /// <summary>
        /// Get or set the visible label for this node.
        /// </summary>
        string Label { get; set; }
        /// <summary>
        /// The wrapped XmlNode. During change type commands this can be set to a different node object.
        /// </summary>
        XmlNode Node { get; set;  }
        /// <summary>
        /// The parent UI element, up the tree.
        /// </summary>
        IXmlTreeNode ParentNode { get; }
        /// <summary>
        /// Returnt the previous sibling to this node in the tree.
        /// </summary>
        IXmlTreeNode PreviousSibling { get; }
        /// <summary>
        /// Return the next sibling to this node in the tree.
        /// </summary>
        IXmlTreeNode NextSibling { get; }
        /// <summary>
        /// The enumerable list of child nodes under this node (if any).
        /// </summary>
        IEnumerable<IXmlTreeNode> Nodes { get; }
        /// <summary>
        /// The index of this node in the parent's list of nodes.
        /// </summary>
        int Index { get; }
        /// <summary>
        /// Get the owning IXmlTreeView.
        /// </summary>
        IXmlTreeView XmlTreeView { get; }
        /// <summary>
        /// The count of child nodes under this node.
        /// </summary>
        int ChildCount { get; }

        /// <summary>
        /// Whether this node is connected to the visible tree view.
        /// A newly created node (XmlTreeView.CreateTreeNode) returns false until
        /// the node is actually inserted somewhere.
        /// </summary>
        bool IsInTreeView { get; }
        /// <summary>
        /// Random access to a specific child node.
        /// </summary>
        /// <param name="index">From 0 to ChildCount - 1.</param>
        /// <returns></returns>
        IXmlTreeNode GetChild(int index);
        /// <summary>
        /// Insert a new IXmlTreeNode node at the index in our child nodes.
        /// </summary>
        /// <param name="index">From 0 to ChildCount - 1.</param>
        /// <param name="node">The new node to insert.</param>
        void Insert(int index, IXmlTreeNode node);
        /// <summary>
        /// Force the UI to update this node since something about the underlying
        /// XmlNode may have changed.
        /// </summary>
        void Invalidate();
        /// <summary>
        /// Return true if the children of this node are visible (expanded in the tree view).
        /// </summary>
        bool IsExpanded { get; }
        /// <summary>
        /// Expand this node so children are visible.
        /// </summary>
        void Expand();
        /// <summary>
        /// Collapse this node so children are hidden.
        /// </summary>
        void Collapse();
        /// <summary>
        /// Disconnect this tree node from the parent (remove it from the tree).
        /// </summary>
        void Remove();

        /// <summary>
        /// Remove all children from this node.
        /// </summary>
        void RemoveChildren();
        /// <summary>
        /// Append a new tree node as the last child of this node.
        /// </summary>
        /// <param name="node">The new node</param>
        void AppendChild(IXmlTreeNode node);
        /// <summary>
        /// Put the given TreeData on the UI specific clipboard.
        /// </summary>
        /// <param name="data">The data to share</param>
        void SetClipboardData(TreeData data);
    }

}
