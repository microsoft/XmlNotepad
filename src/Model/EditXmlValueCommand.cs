using System.Xml;

namespace XmlNotepad
{
    public class EditXmlValueCommand : Command
    {
        private readonly string _oldValue;
        private readonly string _newValue;

        public EditXmlValueCommand(string name, XmlNode node, string newValue)
        {
            Name = name;
            Node = node;
            _oldValue = XmlHelpers.GetNodeValue(node);
            _newValue = newValue;
        }

        public XmlNode Node { get; }
        public override string Name { get; }
        public override bool IsNoop => _oldValue == _newValue;

        public override void Do() => SetValue(_newValue);
        public override void Undo() => SetValue(_oldValue);
        public override void Redo() => SetValue(_newValue);

        protected virtual void SetValue(string value)
        {
            if (Node is XmlElement element)
            {
                element.InnerText = value;
            }
            else if (Node != null)
            {
                Node.Value = value;
            }
        }
    }
}
