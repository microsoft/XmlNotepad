using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class NudgeNodeCommand : Command
    {
        private readonly XmlTreeNode _node;
        private readonly NudgeDirection _dir;
        private MoveNodeCommand _mover;
        private readonly XmlTreeView _view;

        public NudgeNodeCommand(XmlTreeView view, XmlTreeNode node, NudgeDirection dir)
        {
            _node = node;
            _dir = dir;
            _view = view;
        }

        public override string Name => SR.NudgeCommand;

        public override bool IsNoop => GetMover()?.IsNoop ?? true;

        public bool IsEnabled => _dir switch
        {
            NudgeDirection.Up => CanNudgeUp,
            NudgeDirection.Down => CanNudgeDown,
            NudgeDirection.Left => CanNudgeLeft,
            NudgeDirection.Right => CanNudgeRight,
            _ => false
        };

        public override void Do() => GetMover()?.Do();
        public override void Undo() => GetMover()?.Undo();
        public override void Redo() => Do();

        private MoveNodeCommand GetMover()
        {
            return _mover ??= _dir switch
            {
                NudgeDirection.Up => GetNudgeUp(),
                NudgeDirection.Down => GetNudgeDown(),
                NudgeDirection.Left => GetNudgeLeft(),
                NudgeDirection.Right => GetNudgeRight(),
                _ => null
            };
        }

        public bool CanNudgeUp => _node?.PrevNode is XmlTreeNode previous &&
            (previous.Node is not XmlAttribute || _node.Node is XmlAttribute);

        public MoveNodeCommand GetNudgeUp()
        {
            if (_node != null)
            {
                XmlTreeNode prev = (XmlTreeNode)_node.PrevNode;
                if (prev != null)
                {
                    if (prev.Node is XmlAttribute && !(_node.Node is XmlAttribute))
                    {
                        prev = (XmlTreeNode)_node.Parent;
                    }
                    return new MoveNodeCommand(_view, _node, prev, InsertPosition.Before, false);
                }
            }
            return null;
        }

        public bool CanNudgeDown => _node?.NextSiblingNode != null;

        public MoveNodeCommand GetNudgeDown()
        {
            if (_node != null)
            {
                XmlTreeNode next = (XmlTreeNode)_node.NextSiblingNode;
                if (next != null)
                {
                    if (_node.Parent != next.Parent)
                    {
                        return new MoveNodeCommand(_view, _node, next, InsertPosition.Before, false);
                    }
                    else
                    {
                        return new MoveNodeCommand(_view, _node, next, InsertPosition.After, false);
                    }
                }
            }
            return null;
        }

        public bool CanNudgeLeft
        {
            get
            {
                if (_node?.Parent is not XmlTreeNode parent) return false;
                if (_node.Node is not XmlAttribute attribute) return true;

                // An attribute must remain on an element with no conflicting attribute.
                return parent.Node?.ParentNode is XmlElement owner &&
                    !owner.HasAttribute(attribute.LocalName, attribute.NamespaceURI);
            }
        }

        public MoveNodeCommand GetNudgeLeft()
        {
            if (_node != null)
            {
                XmlTreeNode parent = (XmlTreeNode)_node.Parent;
                if (parent != null)
                {
                    if (_node.Index == 0 && _node.Index != parent.Children.Count - 1)
                    {
                        return new MoveNodeCommand(_view, _node, parent, InsertPosition.Before, false);
                    }
                    else
                    {
                        return new MoveNodeCommand(_view, _node, parent, InsertPosition.After, false);
                    }
                }
            }
            return null;
        }

        public bool CanNudgeRight => _node?.PrevNode is XmlTreeNode previous &&
            previous != _node.Parent && previous.Node is XmlElement;

        public MoveNodeCommand GetNudgeRight()
        {
            return CanNudgeRight
                ? new MoveNodeCommand(_view, _node, (XmlTreeNode)_node.PrevNode, InsertPosition.Child, false)
                : null;
        }
    }
}
