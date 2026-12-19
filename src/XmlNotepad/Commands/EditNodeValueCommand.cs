using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class EditNodeValueCommand : EditXmlValueCommand
    {
        private readonly XmlTreeView _view;
        private readonly XmlTreeNode _node;

        public EditNodeValueCommand(XmlTreeView view, XmlTreeNode n, string newValue)
            : base(SR.EditValueCommand, n.Node, newValue)
        {
            _view = view;
            _node = n;
        }

        protected override void SetValue(string value)
        {
            _view.BeginUpdate();
            try
            {
                base.SetValue(value);
                if (Node is XmlElement element)
                {
                    _node.RemoveChildren();
                    if (!string.IsNullOrEmpty(value))
                    {
                        XmlTreeNode text = _view.CreateTreeNode();
                        text.Node = element.FirstChild;
                        _node.Children.Add(text);
                    }
                }

                _view.SelectedNode = _node;
                _view.ScrollIntoView(_node);
            }
            finally
            {
                _view.EndUpdate();
            }
        }
    }
}
