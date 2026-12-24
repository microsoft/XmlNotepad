using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace XmlNotepad
{
    public class MoveNode : Command
    {
        private IXmlTreeNode _source;
        private IXmlTreeNode _target;
        private XmlTreeParent _tp;
        private InsertPosition _where;
        private XmlTreeParent _sourceParent;
        private int _sourcePosition;
        private bool _copy;
        private bool _bound;
        private bool _wasExpanded;
        private IXmlTreeView _view;

        /// <summary>
        /// Move or copy a node from one place to another place in the tree.
        /// </summary>
        /// <param name="view">The MyTreeView that we are inserting into</param>
        /// <param name="source">The node that we are moving.  This node may not be in the tree
        /// and that is ok, so it might be a node that is being cut&paste from another process
        /// for example</param>
        /// <param name="target">The existing node that establishes where in the tree we want
        /// to move the source node to</param>
        /// <param name="where">The position relative to the target node (before or after)</param>
        /// <param name="copy">Whether we are moving or copying the source node</param>
        public MoveNode(IXmlTreeView view, IXmlTreeNode source, IXmlTreeNode target, InsertPosition where, bool copy)
        {
            XmlNode sn = source.Node;
            if (sn == null)
            {
                throw new Exception("Source node is missing");
            }
            XmlNode dn = target.Node;

            this._copy = copy;
            IXmlTreeView tv = view;
            XmlDocument doc = view.Document;
            this._view = view;
            this._sourcePosition = source.Index;

            view.BeginUpdate();
            try
            {
                if (copy)
                {
                    this._wasExpanded = source.IsExpanded;
                    if (sn.NodeType == XmlNodeType.Attribute)
                    {
                        string name = GetUniqueAttributeName((XmlAttribute)sn);
                        XmlAttribute na = doc.CreateAttribute(name);
                        na.Value = sn.Value;
                        sn = na;
                    }
                    else
                    {
                        sn = sn.CloneNode(true);
                    }
                    IXmlTreeNode newSource = (IXmlTreeNode)view.CreateTreeNode(sn);
                    source = newSource;
                }

                this._sourceParent = new XmlTreeParent(view, doc, source);
                this._tp = new XmlTreeParent(view, doc, target);

                // normalize destination based on source node type.
                // for example, if source is an attribute, then it can only be
                // inserted amongst attributes of another node.
                if (_tp.IsRoot && where != InsertPosition.Child)
                {
                    if (sn is XmlAttribute)
                        throw new Exception(Strings.RootLevelAttributes);
                    if (sn is XmlText || sn is XmlCDataSection)
                        throw new Exception(Strings.RootLevelText);
                    if (sn is XmlElement && sn.OwnerDocument.DocumentElement != null && sn.OwnerDocument.DocumentElement != sn)
                        throw new Exception(Strings.RootLevelElements);
                    if (dn is XmlDeclaration && where == InsertPosition.Before)
                        throw new Exception(Strings.RootLevelBeforeXmlDecl);
                }
                if (where != InsertPosition.Child)
                {
                    if (sn is XmlAttribute)
                    {
                        if (!(dn is XmlAttribute))
                        {
                            if (_tp.AttributeCount != 0)
                            {
                                // move target to valid location for attributes.
                                target = _tp.GetChild(_tp.AttributeCount - 1);
                                where = InsertPosition.After;
                            }
                            else
                            {
                                // append the attribute.
                                where = InsertPosition.Child;
                                target = target.ParentNode;
                            }

                        }
                    }
                    else if (dn is XmlAttribute)
                    {
                        if (!(sn is XmlAttribute))
                        {
                            int skip = _tp.AttributeCount;
                            if (_tp.Count > skip)
                            {
                                // Move non-attribute down to beginning of child elements.
                                target = _tp.GetChild(skip);
                                where = InsertPosition.Before;
                            }
                            else
                            {
                                // append the node.
                                where = InsertPosition.Child;
                                target = target.ParentNode;
                            }
                        }
                    }
                }
                this._source = source;
                this._target = target;
                this._where = where;
                this._tp = new XmlTreeParent(view, doc, target);

                if (where == InsertPosition.Child)
                {
                    this._tp.SetParent(target);
                }
            }
            finally
            {
                view.EndUpdate();
            }
        }

        private string GetUniqueAttributeName(XmlAttribute sn)
        {
            XmlElement parent = sn.OwnerElement;
            HashSet<string> existing = new HashSet<string>();
            foreach (XmlAttribute a in parent.Attributes)
            {
                existing.Add(a.Name);
            }
            string name = sn.Name;
            ulong n = 0;
            string newName = null;

            if (name.Length == 1)
            {
                int ch = Convert.ToInt32(name[0]);
                while ((ch >= Convert.ToInt32('a') && ch < Convert.ToInt32('z')) || (ch >= Convert.ToInt32('A') && ch < Convert.ToInt32('Z')))
                {
                    newName = Convert.ToChar(ch + 1).ToString();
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
                // pick up where we left off...
                ulong.TryParse(name.Substring(i + 1), out n);
                name = baseName;
            }

            // last chance, just keep adding digits...
            do
            {
                n++;
                newName = name + n;
            }
            while (existing.Contains(newName));
            return newName;
        }

        public override string Name { get { return Strings.MoveCommand; } }

        public IXmlTreeNode Source { get { return this._source; } }

        public override bool IsNoop
        {
            get { return this._source == this._target; }
        }

        public override void Do()
        {
            XmlNode sn = _source.Node;
            //XmlNode dn = target.Node;

            this._view.BeginUpdate();
            try
            {
                IXmlTreeNode sp = _source.ParentNode;

                int sindex = this._sourcePosition;
                var tv = _source.XmlTreeView;
                var isInTree = _source.IsInTreeView;
                if (isInTree)
                {
                    this._sourceParent.Remove(_source);
                }
                int index = _target.Index;

                if (_where == InsertPosition.Child)
                {
                    if (sn is XmlAttribute)
                    {
                        index = this._tp.AttributeCount;
                    }
                    else
                    {
                        index = this._tp.AttributeCount + this._tp.ChildCount;
                    }
                }
                try
                {
                    this._tp.Insert(index, _where, _source, true);
                }
                catch (Exception)
                {
                    if (sp != null)
                    {
                        sp.Insert(sindex, _source);
                    }
                    else if (isInTree)
                    {
                        tv.Insert(sindex, _source);
                    }
                    if (isInTree)
                    {
                        _source.XmlTreeView.SelectedNode = _source;
                    }
                    throw;
                }

                if (this._copy && !_bound)
                {
                    _bound = true;
                    this._view.Invalidate(); // Bind(source.Nodes, (XmlNode)source.Tag);
                }
                if (this._wasExpanded)
                {
                    _source.Expand();
                }

                _source.XmlTreeView.SelectedNode = _source;
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Undo()
        {
            this._view.BeginUpdate();
            try
            {
                // Cannot use this.sourceParent because this points to the old source position
                // not the current position.
                XmlTreeParent parent = new XmlTreeParent(this._sourceParent.View, this._sourceParent.Document, this._source);
                parent.Remove(this._source);

                // If the node was not in the tree, then undo just removes it, it does not
                // have to re-insert back in a previous position, because it was a new node
                // (probably inserted via drag/drop).
                if (this._sourceParent.IsNodeInTree)
                {
                    this._sourceParent.Insert(this._sourcePosition, InsertPosition.Before, _source, true);
                    if (_source.ParentNode != null && _source.ParentNode.ChildCount == 1)
                    {
                        _source.ParentNode.Expand();
                    }
                    _source.XmlTreeView.SelectedNode = _source;
                }
                else
                {
                    this._target.XmlTreeView.SelectedNode = _target;
                }
            }
            finally
            {
                _view.EndUpdate();
            }
        }

        public override void Redo()
        {
            Do();
        }

    }

}
