using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{

    public interface IXmlTreeView
    {
        void BeginUpdate();
        void EndUpdate();

        IXmlTreeNode GetChild(int index);
        int ChildCount { get; }

        IXmlTreeNode SelectedNode { get; set; }

        void Insert(int index, IXmlTreeNode node);
        IXmlTreeNode CreateTreeNode(XmlNode node);
        void Invalidate();
        XmlDocument Document { get; }
        UndoManager UndoManager { get; }
    }

}
