using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XmlNotepad
{
    public class XmlStandardUris
    {
        public const string XsiUri = "http://www.w3.org/2001/XMLSchema-instance";
        public const string XsdUri = "http://www.w3.org/2001/XMLSchema";
        public const string XslUri = "http://www.w3.org/1999/XSL/Transform";
        public const string XmlnsUri = "http://www.w3.org/2000/xmlns/";
        public const string XmlUri = "http://www.w3.org/XML/1998/namespace";

        private static HashSet<string> _stdNamespaces;

        public static bool IsStandardNamespace(string ns)
        {
            if (_stdNamespaces == null)
            {
                _stdNamespaces = new HashSet<string>();
                _stdNamespaces.Add(XmlStandardUris.XmlnsUri);
                _stdNamespaces.Add(XmlStandardUris.XsdUri);
                _stdNamespaces.Add(XmlStandardUris.XslUri);
                _stdNamespaces.Add(XmlStandardUris.XmlnsUri);
                _stdNamespaces.Add(XmlStandardUris.XmlUri);
            }
            return _stdNamespaces.Contains(ns);
        }
    }
}
