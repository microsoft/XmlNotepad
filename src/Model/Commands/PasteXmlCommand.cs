using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class PasteXmlCommand : Command
    {
        IXmlTreeNode target;
        //int index;
        XmlDocument doc;
        IXmlTreeNode source;
        Command cmd;
        IXmlTreeView view;
        InsertPosition position;
        TreeData td;

        public PasteXmlCommand(XmlDocument doc, IXmlTreeView view, InsertPosition position, TreeData data)
        {
            this.td = data;
            this.doc = doc;
            this.target = (IXmlTreeNode)view.SelectedNode;
            if (this.target == null && view.ChildCount > 0)
            {
                this.target = (IXmlTreeNode)view.GetChild(0);
            }
            if (position == InsertPosition.Child && this.target != null && this.target.NodeType != XmlNodeType.Element &&
                this.target.NodeType != XmlNodeType.Document)
            {
                position = InsertPosition.After;
            }
            if (this.target == null)
            {
                position = InsertPosition.Child;
            }
            this.position = position;
            this.view = view;
            if (td != null)
            {
                this.source = (IXmlTreeNode)td.GetTreeNode(this.doc, this.target, position, this.view);
            }
        }

        public IXmlTreeNode NewNode { get { return this.source; } }

        public override bool IsNoop
        {
            get
            {
                return false;
            }
        }
        public override string Name { get { return Strings.PasteCommand; } }

        public override void Do()
        {
            if (td != null)
            {
                InsertNodeCommand icmd = new InsertNodeCommand(this.view);
                icmd.Initialize(source, this.target, position);
                this.cmd = icmd;
                this.cmd.Do();
                if (this.source.ChildCount > 1 && position == InsertPosition.Child)
                {
                    this.source.Expand();
                }
            }
        }

        public override void Undo()
        {
            if (this.cmd != null)
            {
                this.cmd.Undo();
            }
        }

        public override void Redo()
        {
            if (this.cmd != null)
            {
                this.cmd.Do();
            }
        }

    }

}
