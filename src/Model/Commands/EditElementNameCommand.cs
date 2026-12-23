using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class EditElementNameCommand : Command
    {
        private XmlElement _xe;
        private XmlElement _ne;
        private XmlNode _p;
        private IXmlTreeNode _node;
        private XmlName _name;
        private InsertNodeCommand _xmlns; // generated prefix
        private bool _autoGenPrefixes = true;

        public EditElementNameCommand(XmlElement n, IXmlTreeNode node, string label, string ns)
        {
            this._xe = n;
            this._node = node;
            this._name = XmlHelpers.ParseName(n, label, n.NodeType);
            if (!string.IsNullOrEmpty(ns))
            {
                this._name.NamespaceUri = ns;
            }
        }
        public EditElementNameCommand(IXmlTreeNode node, string newName)
        {
            this._xe = (XmlElement)node.Node; ;
            this._node = node;
            this._name = XmlHelpers.ParseName(this._xe, newName, node.NodeType);
        }
        public EditElementNameCommand(IXmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            this._xe = (XmlElement)node.Node; ;
            this._node = node;
            this._name = newName;
            this._autoGenPrefixes = autoGenPrefixes;
        }
        public override string Name { get { return Strings.EditNameCommand; } }

        public override bool IsNoop
        {
            get
            {
                return this._xe.LocalName == _name.LocalName && this._xe.Prefix == _name.Prefix &&
                    this._xe.NamespaceURI == _name.NamespaceUri;
            }
        }
        public override void Do()
        {
            this._p = _xe.ParentNode; // in case a prior command changed this!
            XmlAttribute a = null;
            if (_autoGenPrefixes && XmlHelpers.MissingNamespace(_name))
            {
                a = XmlHelpers.GenerateNamespaceDeclaration(_xe, _name);
            }
            this._ne = _xe.OwnerDocument.CreateElement(_name.Prefix, _name.LocalName, _name.NamespaceUri);
            Redo();
            if (a != null)
            {
                _xmlns = new InsertNodeCommand(_node, InsertPosition.Child, a, false, false);
                _xmlns.Do();
            }
        }

        public override void Undo()
        {
            _node.XmlTreeView.BeginUpdate();
            try
            {
                if (this._xmlns != null) _xmlns.Undo();
                Move(_ne, _xe);
                this._p.ReplaceChild(_xe, _ne);
                _node.Node = _xe;
                _node.XmlTreeView.SelectedNode = _node;
            }
            finally
            {
                _node.XmlTreeView.EndUpdate();
            }
        }

        public override void Redo()
        {
            _node.XmlTreeView.BeginUpdate();
            try
            {
                // Since you cannot rename an element using the DOM, create new element 
                // and copy all children over.
                Move(_xe, _ne);
                this._p.ReplaceChild(_ne, _xe);
                _node.Node = _ne;
                if (this._xmlns != null) _xmlns.Redo();
                _node.XmlTreeView.SelectedNode = _node;
            }
            finally
            {
                _node.XmlTreeView.EndUpdate();
            }
        }

        static void Move(XmlElement from, XmlElement to)
        {
            List<XmlAttribute> move = new List<XmlAttribute>();
            foreach (XmlAttribute a in from.Attributes)
            {
                if (a.Specified)
                {
                    move.Add(a);
                }
            }
            foreach (XmlAttribute a in move)
            {
                from.Attributes.Remove(a);
                to.Attributes.Append(a);
            }
            while (from.HasChildNodes)
            {
                to.AppendChild(from.FirstChild);
            }
        }

    }

}
