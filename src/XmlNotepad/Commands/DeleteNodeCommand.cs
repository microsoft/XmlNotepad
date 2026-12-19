using System.Diagnostics;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class DeleteNodeCommand : Command
    {
        private readonly XmlDocument _document;
        private readonly XmlTreeNode _node;
        private XmlTreeParent _parent;
        private int _index;
        private readonly XmlTreeView _view;

        public DeleteNodeCommand(XmlDocument doc, XmlTreeNode e)
        {
            _node = e;
            _document = doc;
            _view = e.XmlTreeView;
            Debug.Assert(_view != null);
        }

        public override bool IsNoop => false;
        public override string Name => SR.DeleteCommand;

        public override void Do()
        {
            if (_parent == null)
            {
                _index = _node.Index;
                _parent = new XmlTreeParent(_node.TreeView, _document, _node);
            }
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
