using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class DeleteNodeCommand : Command
    {
        private XmlDocument _doc;
        private IXmlTreeNode _e;
        private XmlTreeParent _parent;
        private int _pos;
        private IXmlTreeView _view;

        public DeleteNodeCommand(XmlDocument doc, IXmlTreeNode e)
        {
            this._e = e;
            this._doc = doc;
            this._view = e.XmlTreeView;
            Debug.Assert(this._view != null);
        }
        public override bool IsNoop
        {
            get { return false; }
        }
        public override string Name { get { return Strings.DeleteCommand; } }

        public override void Do()
        {
            if (this._parent == null)
            {
                this._pos = _e.Index;
                this._parent = new XmlTreeParent(this._view, _doc, _e);
            }
            _parent.Remove(_e);
        }

        public override void Undo()
        {
            _view.BeginUpdate();
            _parent.Insert(this._pos, InsertPosition.Before, this._e, true);
            _view.EndUpdate();
        }

        public override void Redo()
        {
            Do();
        }

    }

}
