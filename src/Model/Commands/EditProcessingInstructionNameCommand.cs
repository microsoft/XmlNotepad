using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{

    /// <summary>
    /// Change the name of a processing instruction.
    /// </summary>
    public class EditProcessingInstructionNameCommand : Command
    {
        private XmlProcessingInstruction _pi;
        private XmlProcessingInstruction _newpi;
        private XmlNode _p;
        private IXmlTreeNode _node;
        private string _name;

        public EditProcessingInstructionNameCommand(XmlProcessingInstruction pi, IXmlTreeNode node, string label)
        {
            this._pi = pi;
            this._p = this._pi.ParentNode;
            this._node = node;
            Debug.Assert(this._p != null);
            _name = label;
            this._newpi = pi.OwnerDocument.CreateProcessingInstruction(_name, pi.Data);
        }
        public EditProcessingInstructionNameCommand(IXmlTreeNode node, string newName)
        {
            this._pi = (XmlProcessingInstruction)node.Node;
            this._p = this._pi.ParentNode;
            this._node = node;
            Debug.Assert(this._p != null);
            _name = newName;
            this._newpi = _pi.OwnerDocument.CreateProcessingInstruction(_name, _pi.Data);
        }

        public override string Name { get { return Strings.EditNameCommand; } }

        public override void Do()
        {
            Swap(this._pi, this._newpi);
        }
        public override void Undo()
        {
            Swap(this._newpi, this._pi);
        }
        public override void Redo()
        {
            Swap(this._pi, this._newpi);
        }
        public override bool IsNoop
        {
            get
            {
                return this._pi.Target == _name;
            }
        }
        public void Swap(XmlProcessingInstruction op, XmlProcessingInstruction np)
        {
            this._p.InsertBefore(np, op);
            this._p.RemoveChild(op);
            this._node.Node = np;
            this._node.Label = np.Target;
            this._node.XmlTreeView.SelectedNode = this._node;
        }

    }

}
