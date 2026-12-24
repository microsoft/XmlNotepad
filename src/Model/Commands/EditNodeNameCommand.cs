using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class EditNodeNameCommand : Command
    {
        private Command _cmd;

        public EditNodeNameCommand(IXmlTreeNode node, XmlName newName, bool autoGenPrefixes)
        {
            if (node.Node == null)
            {
                throw new ArgumentException(Strings.NodeNotCreated); 
            }
            switch (node.NodeType)
            {
                case XmlNodeType.Element:
                    _cmd = new EditElementNameCommand(node, newName, autoGenPrefixes);
                    break;
                case XmlNodeType.Attribute:
                    _cmd = new EditAttributeNameCommand(node, newName, autoGenPrefixes);
                    break;
                case XmlNodeType.ProcessingInstruction:
                    _cmd = new EditProcessingInstructionNameCommand(node, newName.LocalName);
                    break;
                default:
                    throw new ArgumentException(
                        string.Format(Strings.NodeNameNotEditable, node.NodeType.ToString()));
            }
        }
        public EditNodeNameCommand(IXmlTreeNode node, string newName)
        {
            if (node.Node == null)
            {
                throw new ArgumentException(Strings.NodeNotCreated);
            }
            switch (node.NodeType)
            {
                case XmlNodeType.Element:
                    _cmd = new EditElementNameCommand(node, newName);
                    break;
                case XmlNodeType.Attribute:
                    _cmd = new EditAttributeNameCommand(node, newName);
                    break;
                case XmlNodeType.ProcessingInstruction:
                    _cmd = new EditProcessingInstructionNameCommand(node, newName);
                    break;
                default:
                    throw new ArgumentException(
                        string.Format(Strings.NodeNameNotEditable, node.NodeType.ToString()));
            }
        }
        public override string Name { get { return _cmd.Name; } }

        public override void Do()
        {
            _cmd.Do();
        }
        public override void Undo()
        {
            _cmd.Undo();
        }
        public override void Redo()
        {
            _cmd.Redo();
        }
        public override bool IsNoop
        {
            get { return false; }
        }
    }


}
