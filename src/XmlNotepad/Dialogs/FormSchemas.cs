using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Windows.Forms;
using System.Xml.Schema;
using System.Xml;
using System.IO;
using System.Diagnostics;
using SR = XmlNotepad.StringResources;
using System.Data.SqlClient;
using System.Linq;

namespace XmlNotepad
{
    /// <summary>
    /// FormSchemas provides a simple grid view interface on top of the SchemaCache and provides
    /// a way to add and remove schemas from the cache.  You can also "disable" certain schemas
    /// from being used in validation by checking the disabled checkbox next to the schema.
    /// All this is persisted in the Settings class so it's remembered across sessions.
    /// </summary>
    public partial class FormSchemas : Form
    {
        private SchemaCache _cache;
        private UndoManager _undoManager = new UndoManager(1000);
        private bool _inUndoRedo;
        // private cache so we can get the "old" values for undo/redo support.
        private List<SchemaItem> _items = new List<SchemaItem>();
        private readonly DelayedActions actions = new DelayedActions();

        public FormSchemas()
        {
            InitializeComponent();
#if DEBUG
            AddHiddenMenuItems();
#endif
            DataGridViewBrowseCell template = new DataGridViewBrowseCell();
            template.UndoManager = this._undoManager;
            template.OpenFileDialog = this.openFileDialog1;
            this.columnBrowse.CellTemplate = template;
            this.dataGridView1.CellValidating += new DataGridViewCellValidatingEventHandler(dataGridView1_CellValidating);
            this._undoManager.StateChanged += new EventHandler(undoManager_StateChanged);
        }

        private void AddHiddenMenuItems()
        {
            var hidden = new HiddenMenuItems();
            hidden.Add(clearToolStripMenuItem);
            hidden.Add(cutToolStripMenuItem);
            hidden.Add(copyToolStripMenuItem);
            hidden.Add(pasteToolStripMenuItem);
            hidden.Add(deleteToolStripMenuItem);
            hidden.Add(undoToolStripMenuItem);
            hidden.Add(redoToolStripMenuItem);
            hidden.Add(addSchemasToolStripMenuItem);
            hidden.Add(generateXMLInstanceToolStripMenuItem);
            this.Controls.Add(hidden);
        }
        void undoManager_StateChanged(object sender, EventArgs e)
        {
            this.UpdateMenuState();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            this.PerformLayout();
            this.dataGridView1.PerformLayout();
        }

        protected override void OnLoad(EventArgs e)
        {
            HelpProvider hp = this.Site.GetService(typeof(HelpProvider)) as HelpProvider;
            HelpService hs = this.Site.GetService(typeof(HelpService)) as HelpService;
            if (hp != null && hs.DynamicHelpEnabled)
            {
                hp.HelpNamespace = hs.SchemaHelp;
            }

            UpdateMenuState();
            LoadSchemas();
            this.dataGridView1.CellValueChanged += new DataGridViewCellEventHandler(dataGridView1_CellValueChanged);
            this.dataGridView1.RowsAdded += new DataGridViewRowsAddedEventHandler(dataGridView1_RowsAdded);
        }

        void dataGridView1_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
        {
            if (!_inUndoRedo)
            {
                SchemaDialogNewRow cmd = new SchemaDialogNewRow(this.dataGridView1, this._items, this.dataGridView1.Rows[e.RowIndex]);
                Push(cmd);
            }
            return;
        }

        void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == 2)
            {
                DataGridViewRow row = this.dataGridView1.Rows[e.RowIndex];
                DataGridViewCell cell = row.Cells[2];
                string filename = cell.Value as string;
                if (!_inUndoRedo)
                {
                    SchemaDialogNewRow newRow = this._undoManager.Peek() as SchemaDialogNewRow;
                    SchemaDialogEditCommand cmd = new SchemaDialogEditCommand(this.dataGridView1, this._items, row, filename);
                    if (newRow != null)
                    {
                        this._undoManager.Pop(); // merge new row command with this edit command.
                        cmd.IsNewRow = true;
                    }
                    Push(cmd);
                }
            }
        }


        void dataGridView1_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (e.ColumnIndex == 2)
            {
                DataGridViewRow row = this.dataGridView1.Rows[e.RowIndex];
                string filename = e.FormattedValue as string;
                if (string.IsNullOrEmpty(filename))
                    return;
                //if (SchemaDialogCommand.ValidateSchema(row, filename) == null)
                //{
                //    e.Cancel = true;
                //}
            }
        }

        void LoadSchemas()
        {
            if (this._cache == null)
            {
                if (this.Site != null)
                {
                    this._cache = (SchemaCache)this.Site.GetService(typeof(SchemaCache));
                }
            }
            _items.Clear();
            DataGridViewRowCollection col = this.dataGridView1.Rows;
            col.Clear();
            if (this._cache != null)
            {
                foreach (CacheEntry e in this._cache.GetSchemas())
                {
                    Uri uri = e.Location;
                    string filename = null;
                    if (uri != null)
                    {
                        filename = uri.IsFile ? uri.LocalPath : uri.AbsoluteUri;
                    }
                    SchemaItem item = new SchemaItem(e.Disabled, e.TargetNamespace, filename);
                    item.Schema = e.Schema;
                    _items.Add(item);
                    int i = col.Add(item.Values);
                    col[i].Tag = item;
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!Cancel())
            {
                e.Cancel = true;
                return;
            }

            HelpProvider hp = this.Site.GetService(typeof(HelpProvider)) as HelpProvider;
            HelpService hs = this.Site.GetService(typeof(HelpService)) as HelpService;
            if (hp != null && hs.DynamicHelpEnabled)
            {
                hp.HelpNamespace = hs.DefaultHelp;
            }
            base.OnFormClosing(e);
        }

        public bool Cancel()
        {
            if (this._undoManager.CanUndo)
            {
                if (MessageBox.Show(this, SR.DiscardChanges, SR.DiscardChangesCaption, MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) == DialogResult.Cancel)
                {
                    return false;
                }
            }
            return true;
        }

        private void buttonOk_Click(object sender, EventArgs e)
        {
            Ok();
        }

        public void Ok()
        {
            if (Commit())
            {
                this.DialogResult = DialogResult.OK;
            }
        }

        public bool Commit()
        {
            IList<CacheEntry> oldList = _cache.GetSchemas();
            XmlResolver resolver = this._cache.Resolver;
            if (this._items.Count == 0)
            {
                this._cache.Clear();
            }
            else
            {
                foreach (DataGridViewRow row in this.dataGridView1.Rows)
                {
                    string filename = row.Cells[2].Value as string;
                    if (!string.IsNullOrEmpty(filename))
                    {
                        CacheEntry ce = this._cache.FindSchemaByUri(filename);
                        if (ce == null)
                        {
                            // perhaps this was a new saved schema
                            SchemaItem item = row.Tag as SchemaItem;
                            if (item != null && item.Schema != null)
                            {
                                ce = this._cache.Add(item.Schema);
                            }
                        }
                        bool isNew = (ce == null);
                        if (ce == null || ce.Schema == null)
                        {
                            try
                            {
                                XmlSchema s = resolver.GetEntity(new Uri(filename), "", typeof(XmlSchema)) as XmlSchema;
                                if (ce == null)
                                {
                                    ce = this._cache.Add(s);
                                }
                                else
                                {
                                    ce.Schema = s;
                                }
                            }
                            catch (Exception e)
                            {
                                DialogResult rc = MessageBox.Show(this, string.Format(SR.SchemaLoadError, filename, e.Message),
                                    SR.SchemaError, MessageBoxButtons.OKCancel, MessageBoxIcon.Error);
                                if (rc == DialogResult.Cancel)
                                {
                                    row.Selected = true;
                                    return false;
                                }
                            }
                        }
                        if (!isNew)
                        {
                            oldList.Remove(ce);
                        }
                        if (ce != null && row.Cells[0].Value != null)
                        {
                            ce.Disabled = (bool)row.Cells[0].Value;
                        }
                    }
                }

                // Remove schemas from the cache that have been removed from the grid view.
                foreach (CacheEntry toRemove in oldList)
                {
                    _cache.Remove(toRemove);
                }
            }
            this._undoManager.Clear();
            return true;
        }

        private void clearToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Push(new SchemaDialogClearCommand(this.dataGridView1, this._items));
        }

        private void addSchemasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.openFileDialog1.Multiselect = true;
            this.openFileDialog1.FileName = "";
            if (this.openFileDialog1.ShowDialog(this) == DialogResult.OK)
            {
                Push(new SchemaDialogAddFiles(this.dataGridView1, this._items, this.openFileDialog1.FileNames));
            }
        }

        void Push(Command cmd)
        {
            this._inUndoRedo = true;
            try
            {
                _undoManager.Push(cmd);
                if (cmd is SchemaDialogCommand sc && sc.Errors.Length > 0)
                {
                    MessageBox.Show(this, sc.Errors, "Schema Contains Errors");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Schema Contains Errors");
            }
            UpdateMenuState();
            this._inUndoRedo = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            bool isControl = e.Modifiers == Keys.Control;
            bool isGridEditing = this.dataGridView1.EditingControl != null;
            bool handled = false;
            switch (e.KeyCode & ~Keys.Modifiers)
            {
                case Keys.V:
                    if (isControl && !isGridEditing)
                    {
                        pasteToolStripMenuItem_Click(this, e);
                        handled = true;
                    }
                    break;
                case Keys.X:
                    if (isControl && !isGridEditing)
                    {
                        cutToolStripMenuItem_Click(this, e);
                        handled = true;
                    }
                    break;
                case Keys.C:
                    if (isControl && !isGridEditing)
                    {
                        copyToolStripMenuItem_Click(this, e);
                        handled = true;
                    }
                    break;
                case Keys.Delete:
                    if (!isGridEditing)
                    {
                        deleteToolStripMenuItem_Click(this, e);
                        handled = true;
                    }
                    break;
                case Keys.Enter:
                    if (!isGridEditing)
                    {
                        handled = true;
                        Ok();
                    }
                    break;
                case Keys.Escape:
                    if (!isGridEditing)
                    {
                        handled = true;
                        Close();
                    }
                    break;
            }
            if (!handled)
            {
                base.OnKeyDown(e);
            }
            else
            {
                e.Handled = true;
            }
        }

        private void cutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SchemaDialogCutCommand cmd = new SchemaDialogCutCommand(this.dataGridView1, this._items);
            Push(cmd);
            if (!string.IsNullOrEmpty(cmd.Clip))
            {
                Clipboard.SetText(cmd.Clip);
            }
        }

        private void copyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SchemaDialogCutCommand cmd = new SchemaDialogCutCommand(this.dataGridView1, this._items);
            StringBuilder clip = new StringBuilder();
            cmd.ProcessSelectedRows(delegate (DataGridViewRow row, SchemaItem item)
            {
                Debug.WriteLine("copyToolStripMenuItem_Click selected row " + row.Index);
                clip.Append(row.Cells[1].Value as string);
                if (clip.Length > 0)
                {
                    clip.Append(" ");
                }
                cmd.AddEscapedUri(clip, row.Cells[2].Value as string);
            });
            if (clip.Length > 0)
            {
                Clipboard.SetText(clip.ToString());
            }
        }

        private void pasteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string text = Clipboard.GetText();
            if (!string.IsNullOrEmpty(text))
            {
                Push(new SchemaDialogAddFiles(this.dataGridView1, this._items,
                    text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)));
            }
        }

        private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Push(new SchemaDialogCutCommand(this.dataGridView1, this._items));
        }

        void UpdateMenuState()
        {
            this.undoToolStripMenuItem.Enabled = this._undoManager.CanUndo;
            this.redoToolStripMenuItem.Enabled = this._undoManager.CanRedo;
        }

        private void undoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _inUndoRedo = true;
            this._undoManager.Undo();
            UpdateMenuState();
            _inUndoRedo = false;
        }

        private void redoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _inUndoRedo = true;
            this._undoManager.Redo();
            UpdateMenuState();
            _inUndoRedo = false;
        }


        public class SchemaItem
        {
            bool disabled;
            string targetNamespace;
            string filename;
            XmlSchema schema;

            public SchemaItem()
            {
            }

            public SchemaItem(bool disabled, string targetNamespace, string filename)
            {
                this.disabled = disabled;
                this.targetNamespace = targetNamespace;
                this.filename = filename;
            }

            public bool Disabled
            {
                get { return disabled; }
                set { disabled = value; }
            }

            public string TargetNamespace
            {
                get { return targetNamespace; }
                set { targetNamespace = value; }
            }

            public string Filename
            {
                get { return filename; }
                set { filename = value; }
            }

            public XmlSchema Schema
            {
                get { return schema; }
                set { schema = value; }
            }

            public object[] Values
            {
                get { return new object[] { this.disabled, this.targetNamespace, this.filename }; }
            }

        }

        public class DataGridViewBrowseCell : DataGridViewButtonCell
        {
            OpenFileDialog fd;
            UndoManager undoManager;

            public DataGridViewBrowseCell(OpenFileDialog fd, UndoManager um)
            {
                this.UseColumnTextForButtonValue = true;
                this.undoManager = um;
                this.fd = fd;
            }

            public DataGridViewBrowseCell()
            {
                this.UseColumnTextForButtonValue = true;
            }

            public UndoManager UndoManager
            {
                get { return this.undoManager; }
                set { this.undoManager = value; }
            }

            public OpenFileDialog OpenFileDialog
            {
                get { return this.fd; }
                set { this.fd = value; }
            }

            protected override AccessibleObject CreateAccessibilityInstance()
            {
                return new DataGridViewBrowseCellAutomationElement(this);
            }

            class DataGridViewBrowseCellAutomationElement : DataGridViewButtonCellAccessibleObject
            {
                public DataGridViewBrowseCellAutomationElement(DataGridViewCell cell)
                    : base(cell)
                {
                }

                public override string Name
                {
                    get
                    {
                        return string.Format("Browse Row {0}", this.Owner.OwningRow.Index);
                    }
                }
            }

            public override object Clone()
            {
                return new DataGridViewBrowseCell(this.fd, this.undoManager);
            }

            protected override object GetFormattedValue(object value, int rowIndex, ref DataGridViewCellStyle cellStyle, TypeConverter valueTypeConverter, TypeConverter formattedValueTypeConverter, DataGridViewDataErrorContexts context)
            {
                object x = base.GetFormattedValue(value, rowIndex, ref cellStyle, valueTypeConverter, formattedValueTypeConverter, context);
                return "...";
            }

            protected override void OnClick(DataGridViewCellEventArgs e)
            {
                DataGridViewRow row = this.OwningRow;
                DataGridView view = row.DataGridView;
                string filename = row.Cells[2].Value as string;
                if (!string.IsNullOrEmpty(filename))
                {
                    Uri uri = new Uri(filename);
                    if (uri.IsFile)
                    {
                        var path = uri.LocalPath;
                        fd.InitialDirectory = Path.GetDirectoryName(path);
                        fd.FileName = Path.GetFileName(path);
                    }
                }
                else
                {
                    fd.FileName = "";
                }
                fd.Multiselect = false;
                if (fd.ShowDialog(this.DataGridView.FindForm()) == DialogResult.OK)
                {
                    row.Cells[2].Value = fd.FileName;
                }
            }
        }

        abstract class SchemaDialogCommand : Command
        {
            DataGridView view;
            List<SchemaItem> items;
            StringBuilder log = new StringBuilder();


            public SchemaDialogCommand(DataGridView view, List<SchemaItem> items)
            {
                this.view = view;
                this.items = items;
            }

            public DataGridView View
            {
                get { return view; }
            }

            public override bool IsNoop
            {
                get
                {
                    return false;
                }
            }

            public void LogError(string message)
            {
                log.AppendLine(message);
            }

            public string Errors => log.ToString();

            public void InvalidateRow(DataGridViewRow row)
            {
                foreach (DataGridViewRow vr in this.view.Rows)
                {
                    View.InvalidateRow(vr.Index);
                }
            }

            protected void Clear()
            {
                this.View.Rows.Clear();
                this.items.Clear();
            }

            protected void SelectRows(IList<DataGridViewRow> list)
            {
                this.view.ClearSelection();
                foreach (DataGridViewRow vr in list)
                {
                    vr.Selected = true;
                }
            }

            public bool IsSamePath(string a, string b)
            {
                try
                {
                    if (string.IsNullOrEmpty(a)) return string.IsNullOrEmpty(b);
                    Uri ua = new Uri(a);
                    Uri ub = new Uri(b);
                    return ua == ub;
                }
                catch
                {
                    return a == b;
                }
            }

            public DataGridViewRow FindExistingRow(string schema)
            {
                foreach (DataGridViewRow row in this.view.Rows)
                {
                    DataGridViewCell cell = row.Cells[2];
                    string path = cell.Value as string;
                    if (IsSamePath(path, schema))
                    {
                        // already there!!
                        return row;
                    }
                }
                return null;
            }

            public SchemaItem FindExistingItem(string schema)
            {
                foreach (SchemaItem row in this.items)
                {
                    if (IsSamePath(row.Filename, schema))
                    {
                        return row;
                    }
                }
                return null;
            }

            public DataGridViewRow InsertRow(string schema)
            {
                XmlSchema s = LoadSchema(schema);
                if (s != null)
                {
                    int i = InsertRow(false, s.TargetNamespace, schema);
                    return this.view.Rows[i];
                }
                return null;
            }

            public int InsertRow(bool disabled, string targetNamespace, string filename)
            {
                SchemaItem item = new SchemaItem(disabled, targetNamespace, filename);
                int i = this.view.Rows.Add(item.Values);
                DataGridViewRow row = this.view.Rows[i];
                AttachItem(row, item);
                return i;
            }

            public void InsertRow(int i, DataGridViewRow row)
            {
                this.view.Rows.Insert(i, row);
                if (row.Tag != null)
                {
                    AttachItem(row, row.Tag as SchemaItem);
                }
            }

            public void AttachItem(DataGridViewRow row, SchemaItem item)
            {
                row.Tag = item;
                this.items.Insert(row.Index, item);
            }

            public delegate void DataRowHandler(DataGridViewRow row, SchemaItem item);

            public void ProcessSelectedRows(DataRowHandler handler)
            {
                this.view.SuspendLayout();
                foreach (DataGridViewRow row in this.view.SelectedRows)
                {
                    handler(row, row.Tag as SchemaItem);
                }
                this.view.ResumeLayout();
            }

            public void AddEscapedUri(StringBuilder sb, string filename)
            {
                if (!string.IsNullOrEmpty(filename))
                {
                    try
                    {
                        Uri uri = new Uri(filename);
                        if (sb.Length > 0)
                        {
                            sb.Append("\r\n");
                        }
                        sb.Append(uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped));
                    }
                    catch
                    {
                    }
                }
            }

            public void AddRows(IList<DataGridViewRow> rows)
            {
                DataGridViewRowCollection col = this.view.Rows;
                foreach (DataGridViewRow row in rows)
                {
                    int i = col.Add(row);
                    SchemaItem item = row.Tag as SchemaItem;
                    if (item != null)
                    {
                        items.Insert(i, item);
                    }
                }
                SelectRows(rows);
            }

            protected IEnumerable<DataGridViewRow> AddItems(IEnumerable<SchemaItem> itemsAdded)
            {
                foreach (var item in itemsAdded)
                {
                    int i = this.view.Rows.Add(item.Values);
                    DataGridViewRow row = this.view.Rows[i];
                    row.Tag = item;
                    row.DefaultCellStyle.BackColor = System.Drawing.Color.GreenYellow;
                    items.Insert(i, item);
                    yield return row;
                }
            }

            public DataGridViewRow RemoveRow(DataGridViewRow row)
            {
                if (row.Index != -1)
                {
                    this.view.Rows.Remove(row);
                }
                SchemaItem item = row.Tag as SchemaItem;
                if (item != null)
                {
                    this.items.Remove(item);
                }
                return row;
            }

            public IList<DataGridViewRow> RemoveRows(IList<DataGridViewRow> rows)
            {
                DataGridViewRowCollection col = this.view.Rows;
                foreach (DataGridViewRow row in rows)
                {
                    col.Remove(row);
                    SchemaItem item = row.Tag as SchemaItem;
                    if (item != null)
                    {
                        this.items.Remove(item);
                    }
                }
                return rows;
            }

            protected void Verify()
            {
                foreach (DataGridViewRow row in this.view.Rows)
                {
                    string matches = "null";
                    if (row.Tag != null)
                    {
                        SchemaItem item = (SchemaItem)row.Tag;
                        if (row.Index < items.Count && item != items[row.Index])
                        {
                            matches = "false";
                        }
                        else
                        {
                            matches = "true";
                        }
                    }
                    string name = row.Cells[2].Value as string;
                    Trace.WriteLine("row[" + name + "]=" + matches);
                }
            }

            public XmlSchema ValidateSchema(DataGridViewRow row, string filename)
            {
                try
                {
                    XmlSchema schema = this.LoadSchema(filename); // make sure we can load it!            
                    return schema;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(string.Format(SR.SchemaLoadError, filename, ex.Message),
                        SR.SchemaError, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }
            }

            public XmlSchema LoadSchema(string filename)
            {
                if (string.IsNullOrEmpty(filename)) return null;
                try 
                {
                    using (var r = XmlHelpers.ReadXml(filename))
                    {
                        return XmlSchema.Read(r, (sender, args) =>
                        {
                            if (args.Exception is XmlSchemaException se)
                            {
                                this.LogError($"{args.Message} See line {se.LineNumber} pos {se.LinePosition} of {se.SourceUri}");
                            }
                            else
                            {
                                this.LogError(args.Message);
                            }
                        });
                    }
                }
                catch (XmlException xe)
                {
                    // The files that do not meet the basic XML structure,
                    // such as empty files or files with unclosed tags
                    this.LogError($"{xe.Message} See line {xe.LineNumber} pos {xe.LinePosition} of {xe.SourceUri}");
                    return null;
                }
                catch (Exception e)
                {
                    this.LogError(e.Message);
                    return null;
                }
            }

            protected bool SaveSchema(XmlSchema schema, string fileName)
            {
                try
                {
                    using (FileStream fs = File.Create(fileName))
                    {
                        schema.Write(fs);
                    }
                    schema.SourceUri = fileName;
                    return true;
                }
                catch (Exception e)
                {
                    MessageBox.Show(string.Format(SR.SchemaSaveError, fileName, e.Message),
                        SR.SchemaError, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }

        }

        class SchemaDialogNewRow : SchemaDialogCommand
        {
            DataGridViewRow row;
            int index;
            public SchemaDialogNewRow(DataGridView view, List<SchemaItem> items, DataGridViewRow row)
                : base(view, items)
            {
                this.row = row;
            }

            public override string Name
            {
                get { return "New Row"; }
            }

            public override bool IsNoop
            {
                get
                {
                    return this.index == View.Rows.Count;
                }
            }

            public override void Do()
            {
                this.index = row.Index;
                Verify();
            }

            public override void Undo()
            {
                RemoveRow(row);
                Verify();
            }

            public override void Redo()
            {
                InsertRow(index, row);
                this.index = row.Index;
                Verify();
            }
        }

        class SchemaDialogClearCommand: SchemaDialogCommand
        {
            private readonly List<SchemaItem> _saved;

            public SchemaDialogClearCommand(DataGridView view, List<SchemaItem> items)
                : base(view, items)
            {
                this._saved = new List<SchemaItem>(items);
            }

            public override string Name
            {
                get { return "Clear"; }
            }

            public override bool IsNoop
            {
                get
                {
                    return this.View.Rows.Count == 0;
                }
            }

            public override void Do()
            {
                this.Clear();
                Verify();
            }

            public override void Undo()
            {
                foreach (var item in this._saved)
                {
                    InsertRow(item.Disabled, item.TargetNamespace, item.Filename);
                }
                Verify();
            }

            public override void Redo()
            {
                this.Do();
            }
        }

        class SchemaDialogAddSchemaSetCommand: SchemaDialogCommand
        {
            readonly XmlSchemaSet set;
            List<DataGridViewRow> rowsAdded = new List<DataGridViewRow>();

            public SchemaDialogAddSchemaSetCommand(DataGridView view, List<SchemaItem> items, XmlSchemaSet set)
                : base(view, items)
            {
                this.set = set;
            }

            public override string Name
            {
                get { return "New Row"; }
            }

            public override bool IsNoop
            {
                get
                {
                    return this.set.Schemas().Count == 0;
                }
            }

            public override void Do()
            {
                List<SchemaItem> items = new List<SchemaItem>();
                foreach (var schema in this.set.Schemas().Cast<XmlSchema>())
                {
                    if (!XmlStandardUris.IsStandardNamespace(schema.TargetNamespace))
                    {
                        SchemaItem item = new SchemaItem(false, schema.TargetNamespace, schema.SourceUri);
                        item.Schema = schema;
                        items.Add(item);
                    }
                }
                this.rowsAdded = new List<DataGridViewRow>(this.AddItems(items));
                Verify();
            }

            public override void Undo()
            {
                foreach (var row in this.rowsAdded)
                {
                    RemoveRow(row);
                }
                this.rowsAdded.Clear();
                Verify();
            }

            public override void Redo()
            {
                this.Do();
            }
        }

        class SchemaDialogEditCommand : SchemaDialogCommand
        {
            DataGridViewRow row;
            string newSchema;
            string newNamespace;
            string oldSchema;
            XmlSchema schema;
            string oldNamespace;
            bool isNewRow;
            int index;

            public SchemaDialogEditCommand(DataGridView view, List<SchemaItem> items, DataGridViewRow row, string newSchema)
                : base(view, items)
            {
                this.newSchema = newSchema;
                this.row = row;
                SchemaItem item = row.Tag as SchemaItem;
                if (item != null)
                {
                    oldSchema = item.Filename;
                    oldNamespace = item.TargetNamespace;
                    schema = item.Schema;
                }
                if (string.IsNullOrEmpty(oldSchema) && schema != null)
                {
                    // then user wants to save the schema with this new filename.
                    if (this.SaveSchema(schema, newSchema) && item != null)
                    {
                        item.Filename = newSchema;
                    }
                }
                else
                {
                    // should succeed because previous code already validated the filename.
                    schema = this.LoadSchema(newSchema);
                }
                newNamespace = schema == null ? "" : schema.TargetNamespace;
                index = row.Index;
            }

            public override string Name
            {
                get { return SR.EditSchemaCommand; }
            }

            public override bool IsNoop
            {
                get
                {
                    return newSchema == oldSchema;
                }
            }

            public bool IsNewRow
            {
                get { return isNewRow; }
                set { isNewRow = value; }
            }

            public override void Do()
            {
                SchemaItem item = row.Tag as SchemaItem;
                if (row.Index == this.View.Rows.Count - 1)
                {
                    isNewRow = true;
                }
                this.View.CurrentCell = row.Cells[2];
                this.View.NotifyCurrentCellDirty(true);
                row.Cells[1].Value = newNamespace;
                if (item == null)
                { // then it was a new row
                    item = new SchemaItem(false, newNamespace, newSchema);
                    item.Schema = schema;
                    AttachItem(row, item);
                }
                else
                {
                    item.TargetNamespace = newNamespace;
                    item.Filename = newSchema;
                }
                InvalidateRow(row);
                this.View.NotifyCurrentCellDirty(false);
                Verify();
            }

            public override void Undo()
            {
                if (IsNewRow)
                {
                    row = RemoveRow(row);
                }
                else
                {
                    row.Cells[2].Value = oldSchema;
                    row.Cells[1].Value = oldNamespace;
                    SchemaItem item = row.Tag as SchemaItem;
                    if (item != null)
                    {
                        item.Filename = oldSchema;
                        item.TargetNamespace = oldNamespace;
                    }
                    InvalidateRow(row);
                }
                Verify();
            }

            public override void Redo()
            {
                if (IsNewRow)
                {
                    this.InsertRow(index, row);
                }
                else
                {
                    row.Cells[2].Value = newSchema;
                    row.Cells[1].Value = newNamespace;
                    InvalidateRow(row);
                }
                Verify();
            }
        }

        class SchemaDialogCutCommand : SchemaDialogCommand
        {
            string clip;
            IList<DataGridViewRow> deletedRows = new List<DataGridViewRow>();

            public SchemaDialogCutCommand(DataGridView view, List<SchemaItem> items)
                : base(view, items)
            {
            }

            public string Clip
            {
                get { return clip; }
                set { clip = value; }
            }

            public override string Name
            {
                get { return SR.CutSchemaCommand; }
            }

            public override void Do()
            {
                // This builds what should go on clipboard, but doesn't actually
                // mess with the clipboard - the caller does that so this command
                // can also be used for plain delete operation.
                StringBuilder sb = new StringBuilder();
                ProcessSelectedRows(delegate (DataGridViewRow row, SchemaItem item)
                {
                    string uri = row.Cells[2].Value as string;
                    AddEscapedUri(sb, uri);
                    if (!string.IsNullOrEmpty(uri))
                    {
                        deletedRows.Add(row);
                        this.RemoveRow(row);
                    }
                });
                this.clip = sb.ToString();
                Verify();
            }

            public override void Undo()
            {
                AddRows(deletedRows);
                Verify();
            }

            public override void Redo()
            {
                deletedRows = RemoveRows(deletedRows);
                Verify();
            }
        }

        class SchemaDialogAddFiles : SchemaDialogCommand
        {
            string[] files;
            IList<DataGridViewRow> newRows = new List<DataGridViewRow>();

            public SchemaDialogAddFiles(DataGridView view, List<SchemaItem> items, string[] files)
                : base(view, items)
            {
                this.files = files;
            }
            public override string Name
            {
                get { return SR.AddSchemaCommand; }
            }

            public override void Do()
            {
                StringBuilder errors = new StringBuilder();
                List<DataGridViewRow> list = new List<DataGridViewRow>();
                foreach (string file in this.files)
                {
                    try
                    {
                        Uri uri = new Uri(file);
                        string path = uri.IsFile ? uri.LocalPath : uri.AbsoluteUri;
                        DataGridViewRow row = FindExistingRow(path);
                        if (row != null)
                        {
                            XmlSchema s = LoadSchema(path);
                            if (s != null)
                            {
                                SchemaItem item = row.Tag as SchemaItem;
                                if (item == null)
                                {
                                    item = new SchemaItem(false, s.TargetNamespace, path);
                                    AttachItem(row, item);
                                }
                                row.Cells[1].Value = s.TargetNamespace;
                                item.TargetNamespace = s.TargetNamespace;
                                row.Cells[2].Value = path;
                                item.Filename = path;
                            }
                        }
                        else
                        {
                            row = InsertRow(path);
                            if (row != null)
                            {
                                newRows.Add(row);
                            }
                        }
                        if (row != null)
                        {
                            list.Add(row);
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.AppendLine(ex.Message);
                    }
                }
                SelectRows(list);
                Verify();
                if (!string.IsNullOrEmpty(this.Errors))
                {                    
                    errors.Append(this.Errors);
                }
                if (errors.Length > 0)
                {
                    throw new Exception(errors.ToString());
                }
            }

            public override void Undo()
            {
                newRows = RemoveRows(newRows);
                Verify();
            }

            public override void Redo()
            {
                AddRows(newRows);
                Verify();
            }
        }

        private void generateXMLInstanceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!this.Commit())
            {
                return;
            }

            if (this.dataGridView1.SelectedRows.Count == 0)
            {
                if (this.dataGridView1.SelectedCells.Count > 0)
                {
                    var row = this.dataGridView1.SelectedCells[0].OwningRow;
                    if (row != null)
                    {
                        GenerateXmlFrom(row.Tag as SchemaItem);
                    }
                    return;
                }
            }
            else if (this.dataGridView1.SelectedRows.Count == 1)
            {
                var row = this.dataGridView1.SelectedRows[0];
                GenerateXmlFrom(row.Tag as SchemaItem);
                return;
            }
            
            MessageBox.Show(this, "Please select the top level schema you want to generate an instance from.", "Generate XML error", MessageBoxButtons.OK, MessageBoxIcon.Error);            
        }

        private void GenerateXmlFrom(SchemaItem item)
        {
            if (!this.Commit() || item == null)
            {
                return;
            }
            try
            {
                List<XmlSchemaElement> names = new List<XmlSchemaElement>();
                foreach (var e in this._cache.GetPossibleTopLevelElements())
                {
                    if ((item.TargetNamespace != null && e.QualifiedName.Namespace == item.TargetNamespace) ||
                       (string.IsNullOrEmpty(item.TargetNamespace) && string.IsNullOrEmpty(e.QualifiedName.Namespace)))
                    {
                        names.Add(e);
                    }
                }

                XmlSchemaElement selected = names.FirstOrDefault();

                if (names.Count == 0)
                {
                    MessageBox.Show(this, $"Could not find any top level Element definitions in your schemas with selected namespace {item.TargetNamespace}.", 
                        "Generate XML error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                else if (names.Count > 1)
                {
                    names.Sort(new Comparison<XmlSchemaElement>((a, b) =>
                    {
                        return a.Name.CompareTo(b.Name);
                    }));

                    var menu = new ContextMenuStrip();
                    foreach (var e in names)
                    {
                        var menuItem = new ToolStripMenuItem(e.Name);
                        menuItem.Tag = e;
                        menuItem.Click += OnSelectElement;
                        menu.Items.Add(menuItem);
                    }
                    this.ContextMenuStrip = menu;
                    menu.Closed += OnMenuClose;
                    menu.Show(this, new System.Drawing.Point(100, 100));
                    return;
                }
                GenerateXmlInstance(selected);
                return;
            } 
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Schema Compile Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnMenuClose(object sender, ToolStripDropDownClosedEventArgs e)
        {
            this.ContextMenuStrip = null;
        }

        private void GenerateXmlInstance(XmlSchemaElement e)
        {
            XmlSchema s = XsdInstanceGenerator.GetSchema(e);
            var temp = new XmlDocument();
            var xmlCache = (XmlCache)GetService(typeof(XmlCache));
            IXmlNamespaceResolver resolver = new MyXmlNamespaceResolver(temp.NameTable);
            XsdInstanceGenerator generator = new XsdInstanceGenerator(s, resolver, xmlCache.SchemaResolver);
            var doc = generator.Generate(e);
            if (doc != null)
            {
                if (xmlCache.IsEmpty())
                {
                    xmlCache.Load(doc);
                }
                else
                {
                    // Open the new form in proc, so it gets the same settings and therefore XmlSchemaCache.
                    var path = Path.GetTempFileName();
                    path = Path.Combine(Path.GetDirectoryName(path),
                        Path.GetFileNameWithoutExtension(path) + ".xml");
                    doc.Save(path);
                    FormMain newForm = new FormMain(SettingsLocation.Auto);
                    newForm.Show();
                    Application.DoEvents();
                    if (!string.IsNullOrEmpty(path))
                    {
                        _ = newForm.Open(path);
                    }
                }
            }
            else
            {
                MessageBox.Show($"Could not generate instance from element {e.QualifiedName}", "Generate XML error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSelectElement(object sender, EventArgs args)
        {
            ToolStripMenuItem item = (ToolStripMenuItem)sender;
            XmlSchemaElement e = (XmlSchemaElement)item.Tag;
            try
            {
                GenerateXmlInstance(e);
            } 
            catch (Exception ex)
            {
                MessageBox.Show("Error generating schema instance: " + ex.Message, "Generate XML error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void inferXSDSchemasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using OpenFileDialog od = new OpenFileDialog();
            od.Filter = SR.XmlFileFilter;
            od.Multiselect = true;
            od.Title = SR.InferSchemaOpenCaption;
            if (od.ShowDialog() == DialogResult.OK)
            {
                string[] xmlFiles = od.FileNames;
                if (xmlFiles != null && xmlFiles.Length > 0)
                {
                    try
                    {
                        var inference = new XmlSchemaInference();
                        XmlSchemaSet schemas = new XmlSchemaSet();
                        foreach (var xmlFile in xmlFiles)
                        {
                            using (var reader = XmlReader.Create(xmlFile))
                            {
                                schemas = inference.InferSchema(reader, schemas);
                            }
                        }

                        var count = schemas.Schemas().Count;
                        if (count == 0)
                        {
                            MessageBox.Show(this, SR.InferSchemaNoSchemas, SR.InferSchemaErrorCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        else
                        {
                            ShowStatus(string.Format(SR.InferSchemasPrompt, count), 10000);
                            this.Push(new SchemaDialogAddSchemaSetCommand(this.dataGridView1, this._items, schemas));
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, SR.InferSchemaErrorCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            AppAnalytics analytics = this.Site.GetService(typeof(AppAnalytics)) as AppAnalytics;
            if (analytics != null)
            {
                analytics.RecordFormInferSchema();
            }
        }

        private void ShowStatus(string text, int timeoutMilliseconds)
        {
            this.statusText.Text = text;
            if (timeoutMilliseconds != 0)
            {
                actions.StartDelayedAction("ClearStatus", OnClearStatus, TimeSpan.FromMilliseconds(timeoutMilliseconds));
            }
        }

        private void OnClearStatus()
        {
            ShowStatus("", 0);
        }

    }

}