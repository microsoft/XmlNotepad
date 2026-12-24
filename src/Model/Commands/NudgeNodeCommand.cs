using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public enum NudgeDirection { Up, Down, Left, Right }

    public class NudgeNodeCommand : Command
    {
        private IXmlTreeNode _node;
        private NudgeDirection _dir;
        private MoveNode _mover;
        private IXmlTreeView _view;

        public NudgeNodeCommand(IXmlTreeView view, IXmlTreeNode node, NudgeDirection dir)
        {
            this._node = node;
            this._dir = dir;
            this._view = view;
        }

        public override string Name { get { return Strings.NudgeCommand; } }

        public override bool IsNoop
        {
            get
            {
                MoveNode cmd = GetMover();
                return (cmd == null || cmd.IsNoop);
            }
        }
        public bool IsEnabled
        {
            get
            {
                switch (_dir)
                {
                    case NudgeDirection.Up:
                        return CanNudgeUp;
                    case NudgeDirection.Down:
                        return CanNudgeDown;
                    case NudgeDirection.Left:
                        return CanNudgeLeft;
                    case NudgeDirection.Right:
                        return CanNudgeRight;
                }
                return false;
            }
        }

        public override void Do()
        {
            MoveNode cmd = GetMover();
            if (cmd != null)
                cmd.Do();
        }

        public override void Undo()
        {
            MoveNode cmd = GetMover();
            if (cmd != null)
                cmd.Undo();
        }

        public override void Redo()
        {
            Do();
        }

        MoveNode GetMover()
        {
            if (this._mover == null)
            {
                switch (_dir)
                {
                    case NudgeDirection.Up:
                        this._mover = GetNudgeUp();
                        break;
                    case NudgeDirection.Down:
                        this._mover = GetNudgeDown();
                        break;
                    case NudgeDirection.Left:
                        this._mover = GetNudgeLeft();
                        break;
                    case NudgeDirection.Right:
                        this._mover = GetNudgeRight();
                        break;
                }
            }
            return this._mover;
        }

        public bool CanNudgeUp
        {
            get
            {
                if (_node != null)
                {
                    IXmlTreeNode prev = _node.PreviousSibling;
                    if (prev != null)
                    {
                        if (prev.Node is XmlAttribute && !(_node.Node is XmlAttribute))
                        {
                            return false;
                        }
                        else
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        public MoveNode GetNudgeUp()
        {
            if (_node != null)
            {
                IXmlTreeNode prev = _node.PreviousSibling;
                if (prev != null)
                {
                    if (prev.Node is XmlAttribute && !(_node.Node is XmlAttribute))
                    {
                        prev = _node.ParentNode;
                    }
                    return new MoveNode(this._view, _node, prev, InsertPosition.Before, false);
                }
            }
            return null;
        }

        public bool CanNudgeDown
        {
            get
            {
                if (_node != null)
                {
                    IXmlTreeNode next = _node.NextSibling;
                    if (next != null)
                    {
                        return true;
                    }
                }
                return false;
            }
        }
        public MoveNode GetNudgeDown()
        {
            if (_node != null)
            {
                IXmlTreeNode next = (IXmlTreeNode)_node.NextSibling;
                if (next != null)
                {
                    if (_node.ParentNode != next.ParentNode)
                    {
                        return new MoveNode(this._view, _node, next, InsertPosition.Before, false);
                    }
                    else
                    {
                        return new MoveNode(this._view, _node, next, InsertPosition.After, false);
                    }
                }
            }
            return null;
        }
        public bool CanNudgeLeft
        {
            get
            {
                if (_node != null)
                {
                    IXmlTreeNode xn = _node;
                    IXmlTreeNode parent = _node.ParentNode;
                    if (parent != null)
                    {
                        if (xn.Node is XmlAttribute)
                        {
                            XmlAttribute a = (XmlAttribute)xn.Node;
                            if (IsDocumentElement(parent))
                            {
                                // cannot move attributes outside of document element
                                return false;
                            }
                            if (parent.Node != null && parent.Node.ParentNode != null)
                            {
                                XmlAttributeCollection ac = parent.Node.ParentNode.Attributes;
                                if (ac != null && ac.GetNamedItem(a.Name, a.NamespaceURI) != null)
                                {
                                    // parent already has this attribute!
                                    return false;
                                }
                            }
                        }
                        return true;
                    }
                }
                return false;
            }
        }

        static bool IsDocumentElement(IXmlTreeNode node)
        {
            return node.Node != null && node.Node == node.Node.OwnerDocument.DocumentElement;
        }

        public MoveNode GetNudgeLeft()
        {
            if (_node != null)
            {
                IXmlTreeNode parent = _node.ParentNode;
                if (parent != null)
                {
                    if (_node.Index == 0 && _node.Index != parent.ChildCount - 1)
                    {
                        return new MoveNode(this._view, _node, parent, InsertPosition.Before, false);
                    }
                    else
                    {
                        return new MoveNode(this._view, _node, parent, InsertPosition.After, false);
                    }
                }
            }
            return null;
        }
        public bool CanNudgeRight
        {
            get
            {
                if (_node != null)
                {
                    IXmlTreeNode prev = _node.PreviousSibling;
                    if (prev != null && prev != _node.ParentNode)
                    {
                        if (prev.Node is XmlElement)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }
        public MoveNode GetNudgeRight()
        {
            if (_node != null)
            {
                IXmlTreeNode prev = _node.PreviousSibling;
                if (prev != null && prev != _node.ParentNode)
                {
                    if (prev.Node is XmlElement)
                    {
                        return new MoveNode(this._view, _node, prev, InsertPosition.Child, false);
                    }
                }
            }
            return null;
        }

    }
}
