using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class CutNodeCommand : Command
    {
        private readonly XmlTreeNode _node;
        private readonly XmlTreeParent _parent;
        private readonly int _index;
        private readonly XmlTreeView _view;

        public CutNodeCommand(XmlTreeView view, XmlTreeNode node)
        {
            _node = node;
            _parent = new XmlTreeParent(view, view.Model.Document, node);
            _index = node.Index;
            _view = view;
        }

        public override bool IsNoop => false;

        public override string Name => SR.CutCommand;

        public override void Do()
        {
            TreeData.SetData(_node);
            _parent.Remove(_node);
        }

        public override void Undo()
        {
            _view.BeginUpdate();
            try
            {
                _parent.Insert(_index, InsertPosition.Before, _node, true);
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Redo() => Do();
    }
}
