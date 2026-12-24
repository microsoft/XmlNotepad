using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{

    /// <summary>
    /// Change the name of an attribute.
    /// </summary>
    public class EditAttributeNameCommand : Command
    {
        private XmlAttribute _a;
        private XmlAttribute _na;
        private XmlElement _p;
        private IXmlTreeNode _node;
        private XmlName _name;
        private InsertNodeCommand _xmlns; // generated prefix
        private bool _autoGenPrefixes = true;

        public EditAttributeNameCommand(XmlAttribute attr, IXmlTreeNode node, string label, string ns)
        {
            this._a = attr;
            this._node = node;
            this._p = this._a.OwnerElement;
            Debug.Assert(this._p != null);
            _name = XmlHelpers.ParseName(this._p, label, XmlNodeType.Attribute);
            if (!string.IsNullOrEmpty(ns))
            {
                this._name.NamespaceUri = ns; 
            }
        }
        public EditAttributeNameCommand(IXmlTreeNode node, string newName)
        {
            this._a = (XmlAttribute)node.Node;
            this._node = node;
            this._p = this._a.OwnerElement;
            Debug.Assert(this._p != null);
            _name = XmlHelpers.ParseName(this._p, newName, XmlNodeType.Attribute);
        }
        public EditAttributeNameCommand(IXmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            this._a = (XmlAttribute)node.Node;
            this._node = node;
            _name = newName;
            this._autoGenPrefixes = autoGenPrefixes;
        }

        public override string Name { get { return Strings.EditNameCommand; } }

        public override bool IsNoop
        {
            get
            {
                return this._a.LocalName == _name.LocalName && this._a.Prefix == _name.Prefix &&
                    this._a.NamespaceURI == _name.NamespaceUri;
            }
        }
        public override void Do()
        {
            XmlAttribute nsa = null;
            this._p = this._a.OwnerElement; // just in case a prior command changed this!
            if (_autoGenPrefixes && XmlHelpers.MissingNamespace(_name))
            {
                nsa = XmlHelpers.GenerateNamespaceDeclaration(this._p, _name);
            }
            this._na = _a.OwnerDocument.CreateAttribute(_name.Prefix, _name.LocalName, _name.NamespaceUri);
            this._na.Value = this._a.Value; // todo: copy children properly.
            Redo();
            if (nsa != null)
            {
                _xmlns = new InsertNodeCommand(_node, InsertPosition.After, nsa, false, false);
                _xmlns.Do();
            }
        }
        public override void Undo()
        {
            if (this._xmlns != null) _xmlns.Undo();
            this._p.Attributes.InsertBefore(this._a, this._na);
            this._p.RemoveAttributeNode(this._na);
            this._node.Label = this._a.Name;
            this._node.Node = this._a;
            this._node.XmlTreeView.SelectedNode = this._node;
        }
        public override void Redo()
        {
            this._p.Attributes.InsertBefore(this._na, this._a);
            this._p.RemoveAttributeNode(this._a);
            this._node.Node = this._na;
            if (this._node.Label != this._na.Name)
            {
                this._node.Label = this._na.Name;
            }
            if (this._xmlns != null) _xmlns.Redo();
            this._node.XmlTreeView.SelectedNode = this._node;
        }

    }
}
