using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using SR = XmlNotepad.StringResources;

namespace XmlNotepad
{

    public delegate void NavigateEventHandler(object sender, Task task);

    public partial class TaskList : UserControl
    {

        public event NavigateEventHandler Navigate;
        public event KeyEventHandler GridKeyDown;

        private ImageList _imageList = new ImageList();
        private DataGridViewRow _navigated;

        public TaskList()
        {
            InitializeComponent();
            // NOTE: do not dispose this stream - it belongs to the image.
            Stream stream = this.GetType().Assembly.GetManifestResourceStream("XmlNotepad.Resources.errorlist.bmp");
            Image strip = Image.FromStream(stream);
            _imageList.Images.AddStrip(strip);
            _imageList.TransparentColor = Color.FromArgb(0, 255, 0);
            dataGridView1.DoubleClick += new EventHandler(dataGridView1_DoubleClick);
            dataGridView1.KeyDown += new KeyEventHandler(dataGridView1_KeyDown);

        }

        void dataGridView1_KeyDown(object sender, KeyEventArgs e)
        {
            if (GridKeyDown != null) GridKeyDown(sender, e);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Task this[int index]
        {
            get
            {
                if (this.dataGridView1.Rows.Count == 0) return null;
                DataGridViewRow row = this.dataGridView1.Rows[index];
                return row.Tag as Task;
            }
            set
            {
                DataGridViewRow row = this.dataGridView1.Rows[index];
                row.SetValues(GetValues(value));
                row.Tag = value; // keep mapping to original task!
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public ImageList Images
        {
            get { return this._imageList; }
            set { this._imageList = value; }
        }

        static object[] GetValues(Task t)
        {
            return new object[] { t.SeverityImage, t.Description, t.FileName, t.Line, t.Column };
        }

        public int Add(Task t)
        {
            t.Parent = this;
            int index = this.dataGridView1.Rows.Add(GetValues(t));
            SetupTooltips(index);
            DataGridViewRow row = this.dataGridView1.Rows[index];
            row.Tag = t; // keep mapping to original task!
            return index;
        }

        private void SetupTooltips(int row)
        {
            // set help tooltips on all but the description field, the description field needs its
            // own tool tip to show long paragraphs that are clipped.
            for (int col = 0; col < this.dataGridView1.ColumnCount; col++)
            {
                if (col != 1)
                {
                    this.dataGridView1[col, row].ToolTipText = SR.TaskListTooltip;
                }
            }

        }

        public int GetTaskIndex(Task t)
        {
            for (int i = 0, n = this.Count; i < n; i++)
            {
                DataGridViewRow row = this.dataGridView1.Rows[i];
                if (row.Tag == t)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool Remove(Task t)
        {
            int i = GetTaskIndex(t);
            if (i >= 0)
            {
                t.Parent = null;
                if (_navigated != null && _navigated.Index == i)
                    _navigated = null;
                this.dataGridView1.Rows.RemoveAt(i);
                return true;
            }
            return false;
        }

        public bool Contains(Task t)
        {
            foreach (DataGridViewRow row in this.dataGridView1.Rows)
            {
                Task o = row.Tag as Task;
                if (o != null && o.Equals(t))
                {
                    return true;
                }
            }
            return false;
        }

        public void Insert(int index, Task t)
        {
            t.Parent = this;
            this.dataGridView1.Rows.Insert(index, GetValues(t));
            SetupTooltips(index);
            DataGridViewRow row = this.dataGridView1.Rows[index];
            row.Tag = t;
        }

        public void Clear()
        {
            _navigated = null;
            foreach (DataGridViewRow row in this.dataGridView1.Rows)
            {
                Task t = row.Tag as Task;
                t.Parent = null;
            }
            this.dataGridView1.Rows.Clear();
        }

        public int Count
        {
            get { return this.dataGridView1.Rows.Count; }
        }

        internal void OnTaskChanged(Task t)
        {
            int i = GetTaskIndex(t);
            if (i >= 0)
            {
                t.Parent = this;
                this.dataGridView1.Rows[i].SetValues(GetValues(t));
            }
        }

        public bool NavigateNextError()
        {
            int index = -1;
            if (_navigated != null)
            {
                index = _navigated.Index;
            }
            if (index + 1 >= this.dataGridView1.Rows.Count)
            {
                index = -1; // wrap around
            }
            if (index + 1 < this.dataGridView1.Rows.Count)
            {
                this.dataGridView1.ClearSelection();
                this.dataGridView1.Rows[index + 1].Selected = true;
                NavigateSelectedError();
                return true;
            }
            return false;
        }

        public void NavigateSelectedError()
        {
            if (this.dataGridView1.SelectedRows.Count > 0)
            {
                DataGridViewRow row = this.dataGridView1.SelectedRows[0];
                Task task = this[row.Index];
                if (task != null && this.Navigate != null)
                {
                    Navigate(this, task);
                    _navigated = row;
                }
            }
        }

        void dataGridView1_DoubleClick(object sender, EventArgs e)
        {
            NavigateSelectedError();
        }

        public void Save(string filename)
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            EncodingHelpers.InitializeWriterSettings(settings, this.Site as IServiceProvider);
            using (XmlWriter w = XmlWriter.Create(filename, settings))
            {
                w.WriteStartElement("ErrorList");
                foreach (DataGridViewRow row in this.dataGridView1.Rows)
                {
                    Task t = row.Tag as Task;
                    w.WriteStartElement("Error");
                    w.WriteElementString("Severity", t.Severity.ToString());
                    w.WriteElementString("Description", t.Description);
                    w.WriteElementString("Line", t.Line.ToString());
                    w.WriteElementString("Column", t.Column.ToString());
                    w.WriteElementString("FileName", t.FileName.ToString());
                    w.WriteEndElement();
                }
            }
        }
    }

    public class Task
    {
        Severity severity;
        string description;
        string fileName;
        int line;
        int column;
        TaskList parent;
        object data;
        Image img;
        int hash;

        internal Task()
        {
        }

        public Task(Severity sev, string description, string fileName, int line, int column, object data)
        {
            this.severity = sev;
            this.description = description;
            this.fileName = fileName;
            this.line = line;
            this.column = column;
            this.data = data;
            this.hash = GetHashCode();
        }

        public TaskList Parent
        {
            get { return this.parent; }
            set { this.parent = value; }
        }

        [System.ComponentModel.Browsable(false)]
        public Severity Severity
        {
            get { return this.severity; }
            set
            {
                if (this.severity != value)
                {
                    this.severity = value;
                    OnChanged();
                }
            }
        }

        public Image SeverityImage
        {
            get
            {
                if (img == null)
                {
                    if (this.parent != null && this.parent.Images != null)
                    {
                        return this.parent.Images.Images[(int)this.Severity];
                    }
                }
                return img;
            }
            set
            {
                this.img = value;
            }
        }

        public string Description
        {
            get { return this.description; }
            set
            {
                if (this.description != value)
                {
                    this.description = value;
                    OnChanged();
                }
            }
        }
        public string FileName
        {
            get { return this.fileName; }
            set
            {
                if (this.fileName != value)
                {
                    this.fileName = value;
                    OnChanged();
                }
            }
        }
        public int Line
        {
            get { return this.line; }
            set
            {
                if (this.line != value)
                {
                    this.line = value;
                    OnChanged();
                }
            }
        }
        public int Column
        {
            get { return this.column; }
            set
            {
                if (this.column != value)
                {
                    this.column = value;
                    OnChanged();
                }
            }
        }

        public object Data
        {
            get { return this.data; }
            set { this.data = value; }
        }

        private void OnChanged()
        {

            this.hash = GetHashCode();
            if (this.parent != null)
                this.parent.OnTaskChanged(this);
        }

        public override bool Equals(object obj)
        {
            if (obj is Task)
            {
                Task other = (Task)obj;

                return this.hash == other.hash &&
                    this.line == other.line &&
                    this.column == other.column &&
                    this.severity == other.severity &&
                    this.description == other.description &&
                    this.fileName == other.fileName;
            }
            return false;
        }

        public override int GetHashCode()
        {
            int hash1 = 0;
            int hash2 = 0;
            if (this.description != null) hash1 = this.description.GetHashCode();
            if (this.fileName != null) hash2 = this.fileName.GetHashCode();
            int hash = hash1 ^ hash2 ^ (int)this.severity ^ this.line ^ this.column;
            return hash;
        }

    }

    public class TaskHandler : ErrorHandler
    {
        private TaskList _list;
        private HashSet<Task> _unique;
        private IList<Task> _errors;

        public TaskHandler(TaskList list)
        {
            this._list = list;
        }

        public void Start()
        {
            this._unique = new HashSet<Task>();
            this._errors = new List<Task>();
        }

        public override void HandleError(Severity sev, string reason, string filename, int line, int col, object data)
        {
            Task nt = new Task(sev, reason, filename, line, col, data);
            if (!_unique.Contains(nt))
            {
                _unique.Add(nt);
                _errors.Add(nt); // preserve order
            }
        }

        public void Finish()
        {
            // Now merge the lists.
            System.Collections.Hashtable existing = new System.Collections.Hashtable();
            IList<Task> copy = new List<Task>();
            for (int i = 0, n = _list.Count; i < n; i++)
            {
                Task t = _list[i];
                copy.Add(t);
                existing[t] = t;
            }
            // Remove tasks that are no longer reported.
            foreach (Task t in copy)
            {
                if (!_unique.Contains(t))
                {
                    this._list.Remove(t);
                }
            }

            // Insert any new tasks that have appeared up to a maximum of 1000.
            for (int i = 0, n = _errors.Count; i < n; i++)
            {
                Task t = _errors[i];
                if (!existing.Contains(t))
                {
                    this._list.Insert(i, t);
                }

                // don't let the error list get too long.
                if (_list.Count > 1000)
                {
                    break;
                }
            }
        }
    }
}
