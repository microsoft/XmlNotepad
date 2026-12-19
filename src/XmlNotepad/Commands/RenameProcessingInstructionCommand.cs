using System.Diagnostics;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class RenameProcessingInstructionCommand : Command
    {
        private readonly XmlProcessingInstruction _original;
        private readonly XmlProcessingInstruction _replacement;
        private readonly XmlNode _parent;
        private readonly XmlTreeNode _node;
        private readonly string _name;

        public RenameProcessingInstructionCommand(XmlProcessingInstruction pi, NodeLabelEditEventArgs e)
        {
            _original = pi;
            _parent = _original.ParentNode;
            _node = e.Node as XmlTreeNode;
            Debug.Assert(_parent != null);
            _name = e.Label;
            _replacement = pi.OwnerDocument.CreateProcessingInstruction(_name, pi.Data);
        }

        public RenameProcessingInstructionCommand(XmlTreeNode node, string newName)
        {
            _original = (XmlProcessingInstruction)node.Node;
            _parent = _original.ParentNode;
            _node = node;
            Debug.Assert(_parent != null);
            _name = newName;
            _replacement = _original.OwnerDocument.CreateProcessingInstruction(_name, _original.Data);
        }

        public override string Name => SR.EditNameCommand;

        public override bool IsNoop => _original.Target == _name;

        public override void Do() => Swap(_original, _replacement);
        public override void Undo() => Swap(_replacement, _original);
        public override void Redo() => Do();

        public void Swap(XmlProcessingInstruction op, XmlProcessingInstruction np)
        {
            _parent.InsertBefore(np, op);
            _parent.RemoveChild(op);
            _node.Node = np;
            _node.Label = np.Target;
            _node.TreeView.SelectedNode = _node;
        }
    }
}
