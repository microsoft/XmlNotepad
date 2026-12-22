using System;
using System.Collections.Generic;
using System.Text;

namespace XmlNotepad
{
    public class CutNodeCommand : Command
    {
        IXmlTreeNode node;
        XmlTreeParent parent;
        int index;
        IXmlTreeView view;

        public CutNodeCommand(IXmlTreeView view, IXmlTreeNode node)
        {
            this.node = node;
            this.parent = new XmlTreeParent(view, view.Document, node);
            index = node.Index;
            this.view = view;
        }

        public override bool IsNoop
        {
            get
            {
                return false;
            }
        }

        public override string Name { get { return Strings.CutCommand; } }

        public override void Do()
        {
            TreeData.SetData(node);
            this.parent.Remove(node);
        }

        public override void Undo()
        {
            this.view.BeginUpdate();
            parent.Insert(this.index, InsertPosition.Before, node, true);
            this.view.EndUpdate();
        }

        public override void Redo()
        {
            Do();
        }

    }

}
