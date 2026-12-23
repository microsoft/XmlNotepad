using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    /// <summary>
    /// This interface provides what is needed from your UI layer to implement the
    /// Xml editing commands defined in this Model library.
    /// </summary>
    public interface IXmlTreeView
    {
        /// <summary>
        /// For efficient batching of edit operations call Begin and EndUpdate.
        /// </summary>
        void BeginUpdate();
        void EndUpdate();

        /// <summary>
        /// Find the top level IXmlTreeNode in the tree view.  While XML can only have
        /// one top level XmlElement it can also have top level processing instructions and
        /// comments, so that is why this is a list.
        /// </summary>
        IXmlTreeNode GetChild(int index);
        /// <summary>
        /// Return the number of top level IXmlTreeNodes in the tree.
        /// </summary>
        int ChildCount { get; }

        /// <summary>
        /// The tree view can select one IXmlTreeNode, selecting the node usually also
        /// scrolls it into view.
        /// </summary>
        IXmlTreeNode SelectedNode { get; set; }

        /// <summary>
        /// Scroll a given node into view.
        /// </summary>
        /// <param name="n">The node to make visible</param>
        void ScrollIntoView(IXmlTreeNode n);

        /// <summary>
        /// Notify the view that a node was just inserted into the tree.
        /// </summary>
        /// <param name="n">The node just inserted</param>
        void OnNodeInserted(IXmlTreeNode n);

        /// <summary>
        /// Insert a new top level IXmlTreeNode at the given index.
        /// </summary>
        /// <param name="index">From 0 to ChildCount - 1</param>
        /// <param name="node">The new node to insert</param>
        void Insert(int index, IXmlTreeNode node);

        /// <summary>
        /// Creates a new UI layer to wrap the given XmlNode
        /// </summary>
        /// <param name="node">The XmlNode to wrap</param>
        /// <returns></returns>
        IXmlTreeNode CreateTreeNode(XmlNode node);

        /// <summary>
        /// Redraw the whole Tree View, which is needed sometimes when very large
        /// edits are made.
        /// </summary>
        void Invalidate();

        /// <summary>
        /// Get the XmlDocument behind this tree view.
        /// </summary>
        XmlDocument Document { get; }

        /// <summary>
        /// Get the UndoManager used to build the stack of Commands that can be
        /// undone or redone.
        /// </summary>
        UndoManager UndoManager { get; }
    }

}
