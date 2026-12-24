using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    /// <summary>
    /// Change the value of a node.
    /// </summary>
    public class EditNodeValueCommand : Command
    {
        private IXmlTreeNode _n;
        private XmlNode _xn;
        private string _newValue;
        private string _oldValue;
        private IXmlTreeView _view;

        public EditNodeValueCommand(IXmlTreeView view, IXmlTreeNode n, string newValue)
        {
            this._view = view;
            this._n = n;
            this._xn = n.Node;
            this._newValue = newValue;

            if (_xn is XmlElement)
            {
                this._oldValue = _xn.InnerText;
            }
            else if (_xn is XmlProcessingInstruction)
            {
                XmlProcessingInstruction pi = ((XmlProcessingInstruction)_xn);
                this._oldValue = pi.Data;
            }
            else if (_xn != null)
            {
                this._oldValue = _xn.Value;
            }
        }
        public override string Name { get { return Strings.EditValueCommand; } }

        public override bool IsNoop
        {
            get
            {
                return this._oldValue == this._newValue;
            }
        }

        void SetValue(string value)
        {
            this._view.BeginUpdate();
            try
            {
                if (_xn is XmlElement)
                {
                    _xn.InnerText = value;
                    _n.RemoveChildren();
                    if (!string.IsNullOrEmpty(value))
                    {
                        // Add text node child.
                        IXmlTreeNode text = _view.CreateTreeNode(null);
                        text.Node = _xn.FirstChild;
                        _n.AppendChild(text);
                    }
                }
                else if (_xn is XmlAttribute attr)
                {
                    attr.Value = value;
                    if (attr.LocalName == "xmlns")
                    {

                    }
                }
                else if (_xn is XmlProcessingInstruction pi)
                {
                    pi.Data = value;
                }
                else if (_xn != null)
                {
                    _xn.Value = value;
                }
                if (_view != null)
                {
                    _view.SelectedNode = _n;
                    _view.ScrollIntoView(_n);
                }
            }
            finally
            {
                this._view.EndUpdate();
            }
        }
        public override void Do()
        {
            SetValue(_newValue);
        }

        public override void Undo()
        {
            SetValue(_oldValue);
        }
        public override void Redo()
        {
            SetValue(_newValue);
        }

    }

}
