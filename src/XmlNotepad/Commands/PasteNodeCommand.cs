using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class PasteNodeCommand : Command
    {
        private readonly XmlTreeView _view;
        private readonly XmlTreeNode _target;
        private readonly InsertPosition _position;
        private InsertNodeCommand _insert;

        public PasteNodeCommand(XmlDocument doc, XmlTreeView view, InsertPosition position, TreeData data)
        {
            _view = view;
            _target = view.SelectedNode;
            if (_target == null && view.TreeView.Nodes.Count > 0)
            {
                _target = (XmlTreeNode)view.TreeView.Nodes[0];
            }

            if (_target == null)
            {
                position = InsertPosition.Child;
            }
            else if (position == InsertPosition.Child && _target.NodeType is not (XmlNodeType.Element or XmlNodeType.Document))
            {
                position = InsertPosition.After;
            }

            _position = position;
            NewNode = data?.GetTreeNode(doc, _target, position, view);
        }

        public XmlTreeNode NewNode { get; }
        public override bool IsNoop => NewNode == null;
        public override string Name => SR.PasteCommand;

        public override void Do()
        {
            if (IsNoop) return;

            _insert = new InsertNodeCommand(_view);
            _insert.Initialize(NewNode, _target, _position);
            _insert.Do();
            if (NewNode.Children.Count > 1 && _position == InsertPosition.Child)
            {
                NewNode.Expand();
            }
        }

        public override void Undo() => _insert?.Undo();

        public override void Redo() => _insert?.Redo();
    }
}
