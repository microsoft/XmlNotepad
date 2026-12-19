using System;
using System.Collections.Generic;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{
    public class MoveNodeCommand : Command
    {
        private readonly XmlTreeNode _source;
        private readonly XmlTreeNode _target;
        private readonly XmlTreeParent _destination;
        private readonly InsertPosition _where;
        private readonly XmlTreeParent _sourceParent;
        private readonly int _sourcePosition;
        private readonly bool _copy;
        private bool _bound;
        private readonly bool _wasExpanded;
        private readonly XmlTreeView _view;

        public MoveNodeCommand(XmlTreeView view, XmlTreeNode source, XmlTreeNode target, InsertPosition where, bool copy)
        {
            XmlNode sourceNode = source.Node;
            XmlNode targetNode = target.Node;

            _copy = copy;
            TreeView treeView = view.TreeView;
            XmlDocument doc = view.Model.Document;
            _view = view;
            _sourcePosition = source.Index;

            view.Model.BeginUpdate();
            try
            {
                if (copy)
                {
                    _wasExpanded = source.IsExpanded;
                    XmlTreeNode newSource = view.CreateTreeNode();
                    if (sourceNode != null)
                    {
                        if (sourceNode.NodeType == XmlNodeType.Attribute)
                        {
                            string name = GetUniqueAttributeName((XmlAttribute)sourceNode);
                            XmlAttribute attribute = doc.CreateAttribute(name);
                            attribute.Value = sourceNode.Value;
                            sourceNode = attribute;
                        }
                        else
                        {
                            sourceNode = sourceNode.CloneNode(true);
                        }
                        newSource.Node = sourceNode;
                    }
                    source = newSource;
                }

                _sourceParent = new XmlTreeParent(treeView, doc, source);
                _destination = new XmlTreeParent(treeView, doc, target);

                if (_destination.IsRoot && where != InsertPosition.Child)
                {
                    if (sourceNode is XmlAttribute)
                        throw new InvalidOperationException(SR.RootLevelAttributes);
                    if (sourceNode is XmlText || sourceNode is XmlCDataSection)
                        throw new InvalidOperationException(SR.RootLevelText);
                    if (sourceNode is XmlElement && sourceNode.OwnerDocument.DocumentElement != null && sourceNode.OwnerDocument.DocumentElement != sourceNode)
                        throw new InvalidOperationException(SR.RootLevelElements);
                    if (targetNode is XmlDeclaration && where == InsertPosition.Before)
                        throw new InvalidOperationException(SR.RootLevelBeforeXmlDecl);
                }
                // The tree groups attributes before all other children.
                if (where != InsertPosition.Child && (sourceNode is XmlAttribute) != (targetNode is XmlAttribute))
                {
                    int boundary = _destination.AttributeCount;
                    if (sourceNode is XmlAttribute && boundary > 0)
                    {
                        target = _destination.GetChild(boundary - 1);
                        where = InsertPosition.After;
                    }
                    else if (targetNode is XmlAttribute && boundary < _destination.Count)
                    {
                        target = _destination.GetChild(boundary);
                        where = InsertPosition.Before;
                    }
                    else
                    {
                        target = (XmlTreeNode)target.Parent;
                        where = InsertPosition.Child;
                    }
                    _destination = new XmlTreeParent(treeView, doc, target);
                }

                _source = source;
                _target = target;
                _where = where;
                if (where == InsertPosition.Child)
                {
                    _destination.SetParent(target);
                }
            }
            finally
            {
                view.Model.EndUpdate();
            }
        }

        private static string GetUniqueAttributeName(XmlAttribute sourceNode)
        {
            XmlElement parent = sourceNode.OwnerElement;
            HashSet<string> existing = new HashSet<string>();
            foreach (XmlAttribute a in parent.Attributes)
            {
                existing.Add(a.Name);
            }
            string name = sourceNode.Name;
            ulong n = 0;
            string newName = null;

            if (name.Length == 1)
            {
                char ch = name[0];
                while ((ch >= 'a' && ch < 'z') || (ch >= 'A' && ch < 'Z'))
                {
                    newName = ((char)(ch + 1)).ToString();
                    if (!existing.Contains(newName))
                    {
                        return newName;
                    }
                    ch++;
                }
            }
            else if (Char.IsDigit(name[name.Length - 1]))
            {
                int i = name.Length - 1;
                while (Char.IsDigit(name[i]))
                {
                    i--;
                }
                string baseName = name.Substring(0, i + 1);

                ulong.TryParse(name.Substring(i + 1), out n);
                name = baseName;
            }

            do
            {
                n++;
                newName = name + n;
            }
            while (existing.Contains(newName));
            return newName;
        }

        public override string Name => SR.MoveCommand;

        public XmlTreeNode Source => _source;

        public override bool IsNoop => _source == _target;

        public override void Do()
        {
            XmlNode sourceNode = _source.Node;

            _view.BeginUpdate();
            try
            {
                TreeView treeView = _source.TreeView;
                if (treeView != null)
                {
                    _sourceParent.Remove(_source);
                }
                int index = _target.Index;

                if (_where == InsertPosition.Child)
                {
                    if (sourceNode is XmlAttribute)
                    {
                        index = _destination.AttributeCount;
                    }
                    else
                    {
                        index = _destination.AttributeCount + _destination.ChildCount;
                    }
                }
                try
                {
                    _destination.Insert(index, _where, _source, true);
                }
                catch
                {
                    // A rejected move must restore both the XML and its tree row.
                    if (treeView != null && _source.TreeView == null)
                    {
                        _sourceParent.Insert(_sourcePosition, InsertPosition.Before, _source, true);
                    }
                    throw;
                }

                if (_copy && !_bound)
                {
                    _bound = true;
                    _view.Invalidate();
                }
                if (_wasExpanded)
                {
                    _source.Expand();
                }

                _source.TreeView.SelectedNode = _source;
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Undo()
        {
            _view.BeginUpdate();
            try
            {
                // Resolve the current parent before restoring the original position.
                XmlTreeParent parent = new XmlTreeParent(_sourceParent.View, _sourceParent.Document, _source);
                parent.Remove(_source);

                // A node dragged in from another window has no local position to restore.
                if (_sourceParent.IsNodeInTree)
                {
                    _sourceParent.Insert(_sourcePosition, InsertPosition.Before, _source, true);
                    if (_source.Parent != null && _source.Parent.Children.Count == 1)
                    {
                        _source.Parent.Expand();
                    }
                    _source.TreeView.SelectedNode = _source;
                }
                else
                {
                    _target.TreeView.SelectedNode = _target;
                }
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Redo() => Do();
    }
}
