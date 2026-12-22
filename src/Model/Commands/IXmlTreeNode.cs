using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public interface IXmlTreeNode
    {
        XmlNodeType NodeType { get; }
        IXmlTreeNode ParentNode { get; }
        IEnumerable<IXmlTreeNode> Nodes { get; }
        XmlNode Node { get; }
        int Index { get; }
        IXmlTreeView XmlTreeView { get; }
        int ChildCount { get; }
        IXmlTreeNode GetChild(int index);
        void Insert(int index, IXmlTreeNode node);
        void Invalidate();
        bool IsExpanded { get; }
        void Expand();
        void Collapse();
        void Remove();
        void SetClipboardData(TreeData data);
    }

}
