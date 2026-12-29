using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace XmlNotepad.Controls
{
    [Serializable]
    internal class ClipboardData : IDataObject, ITypedDataObject
    {
        TreeData data;

        public ClipboardData(TreeData data)
        {
            this.data = data;
        }

        public static bool HasData
        {
            get
            {
                try
                {
                    IDataObject data = Clipboard.GetDataObject();
                    if (data.GetDataPresent(typeof(string)))
                        return true;

                    foreach (string format in data.GetFormats())
                    {
                        if (format == typeof(ClipboardData).FullName)
                            return true;
                        if (format.ToUpper().StartsWith("XML"))
                            return true;
                    }
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                }
                catch (System.Threading.ThreadStateException)
                {
                }
                return false;
            }
        }

        public static TreeData GetData()
        {
            try
            {
                IDataObject data = Clipboard.GetDataObject();
                try
                {
                    if (data.GetDataPresent(typeof(ClipboardData)))
                    {
                        ClipboardData cd = data.GetData(typeof(ClipboardData)) as ClipboardData;
                        return cd.data;
                    }
                    foreach (string format in data.GetFormats())
                    {
                        if (format.ToUpper().StartsWith("XML"))
                        {
                            MemoryStream raw = data.GetData(format) as MemoryStream;
                            return new TreeData(raw);
                        }
                    }
                }
                catch (Exception)
                {
                }
                if (data.GetDataPresent(typeof(string)))
                {
                    string xml = data.GetData(typeof(string)).ToString();
                    // We don't want to actually parse the XML at this point, 
                    // because we don't have the namespace context yet.
                    // So we just sniff the XML to determine the node type.
                    return new TreeData(xml);
                }
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
            }
            catch (System.Threading.ThreadStateException)
            {
            }
            return null;
        }


        #region IDataObject Members

        public object GetData(Type format)
        {
            if (format == typeof(string))
            {
                return this.data.ToString();
            }
            else if (format == typeof(ClipboardData))
            {
                return this;
            }
            return null;
        }

        public object GetData(string format)
        {
            if (format == DataFormats.Text || format == DataFormats.UnicodeText ||
                format == DataFormats.GetFormat("XML").Name)
            {
                return this.data.ToString(); 
            }
            else if (format == DataFormats.GetFormat(typeof(ClipboardData).FullName).Name)
            {
                return this;
            }
            return null;
        }

        public object GetData(string format, bool autoConvert)
        {
            return GetData(format);
        }

        public bool GetDataPresent(Type format)
        {
            return (format == typeof(string) ||
                format == typeof(ClipboardData));
        }

        public bool GetDataPresent(string format)
        {
            return (format == DataFormats.Text || format == DataFormats.UnicodeText ||
                format == DataFormats.GetFormat("XML").Name ||
                format == DataFormats.GetFormat(typeof(ClipboardData).FullName).Name);
        }

        public bool GetDataPresent(string format, bool autoConvert)
        {
            return GetDataPresent(format);
        }

        public string[] GetFormats()
        {
            return new string[] {
                 DataFormats.Text,
                 DataFormats.UnicodeText,
                 DataFormats.GetFormat("XML").Name,
                 DataFormats.GetFormat(typeof(ClipboardData).FullName).Name
             };
        }
        
        public string[] GetFormats(bool autoConvert)
        {
            return GetFormats();
        }

        public void SetData(object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(Type format, object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(string format, object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(string format, bool autoConvert, object data)
        {
            throw new NotImplementedException();
        }

        public bool TryGetData<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>([MaybeNullWhen(false), NotNullWhen(true)] out T data)
        {
            throw new NotImplementedException();
        }

        public bool TryGetData<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(string format, [MaybeNullWhen(false), NotNullWhen(true)] out T data)
        {
            throw new NotImplementedException();
        }

        public bool TryGetData<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(string format, bool autoConvert, [MaybeNullWhen(false), NotNullWhen(true)] out T data)
        {
            throw new NotImplementedException();
        }

        public bool TryGetData<[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)(-1))] T>(string format, Func<TypeName, Type> resolver, bool autoConvert, [MaybeNullWhen(false), NotNullWhen(true)] out T data)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}

