using System;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class RenameNodeCommand : Command
    {
        private readonly Command _command;

        public RenameNodeCommand(XmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            if (node.Node == null)
            {
                throw new ArgumentException(SR.NodeNotCreated);
            }
            _command = node.NodeType switch
            {
                XmlNodeType.Element => new RenameElementCommand(node, newName, autoGenPrefixes),
                XmlNodeType.Attribute => new RenameAttributeCommand(node, newName, autoGenPrefixes),
                XmlNodeType.ProcessingInstruction => new RenameProcessingInstructionCommand(node, newName.LocalName),
                _ => throw new ArgumentException(string.Format(SR.NodeNameNotEditable, node.NodeType))
            };
        }

        public RenameNodeCommand(XmlTreeNode node, string newName)
        {
            if (node.Node == null)
            {
                throw new ArgumentException(SR.NodeNotCreated);
            }
            _command = node.NodeType switch
            {
                XmlNodeType.Element => new RenameElementCommand(node, newName),
                XmlNodeType.Attribute => new RenameAttributeCommand(node, newName),
                XmlNodeType.ProcessingInstruction => new RenameProcessingInstructionCommand(node, newName),
                _ => throw new ArgumentException(string.Format(SR.NodeNameNotEditable, node.NodeType))
            };
        }

        public override string Name => _command.Name;
        public override bool IsNoop => _command.IsNoop;

        public override void Do() => _command.Do();
        public override void Undo() => _command.Undo();
        public override void Redo() => _command.Redo();
    }
}
