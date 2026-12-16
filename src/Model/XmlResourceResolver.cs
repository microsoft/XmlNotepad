using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Xml;

namespace XmlNotepad
{
    public class XmlResourceResolver : XmlResolver
    {
        private readonly XmlResolver _resolver;

        public XmlResourceResolver() : this(new XmlUrlResolver())
        {
        }

        public XmlResourceResolver(XmlResolver resolver)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        public override ICredentials Credentials
        {
            set => _resolver.Credentials = value;
        }

        public override Uri ResolveUri(Uri baseUri, string relativeUri)
        {
            return _resolver.ResolveUri(baseUri, relativeUri);
        }

        public override bool SupportsType(Uri absoluteUri, Type type)
        {
            return _resolver.SupportsType(absoluteUri, type);
        }

        public override object GetEntity(Uri absoluteUri, string role, Type ofObjectToReturn)
        {
            ValidateUri(absoluteUri, GetDriveType);
            return _resolver.GetEntity(absoluteUri, role, ofObjectToReturn);
        }

        public override Task<object> GetEntityAsync(Uri absoluteUri, string role, Type ofObjectToReturn)
        {
            ValidateUri(absoluteUri, GetDriveType);
            return _resolver.GetEntityAsync(absoluteUri, role, ofObjectToReturn);
        }

        public static void ValidateUri(Uri absoluteUri)
        {
            ValidateUri(absoluteUri, GetSystemDriveType);
        }

        protected virtual DriveType GetDriveType(string root)
        {
            return GetSystemDriveType(root);
        }

        internal static bool IsRestrictedFileUri(Uri absoluteUri)
        {
            return IsRestrictedFileUri(absoluteUri, GetSystemDriveType);
        }

        private static void ValidateUri(Uri absoluteUri, Func<string, DriveType> getDriveType)
        {
            if (absoluteUri == null)
            {
                throw new ArgumentNullException(nameof(absoluteUri));
            }
            if (IsRestrictedFileUri(absoluteUri, getDriveType))
            {
                throw new XmlException(string.Format(Strings.ExternalFileResourceBlocked, absoluteUri));
            }
        }

        private static bool IsRestrictedFileUri(Uri absoluteUri, Func<string, DriveType> getDriveType)
        {
            if (!absoluteUri.IsFile)
            {
                // HTTP is allowed.
                return false;
            }

            if (Settings.Instance.GetBoolean("EnableUncPaths"))
            {
                return false;
            }

            if (!absoluteUri.IsUnc)
            {
                return false; // not UNC is also ok.
            }

            string path = ResolveLocalUncPath(absoluteUri);

            absoluteUri = new Uri(path, UriKind.RelativeOrAbsolute);
            if (absoluteUri.IsUnc || path.StartsWith(@"\\", StringComparison.Ordinal) ||
                path.StartsWith("//", StringComparison.Ordinal))
            {
                return true;
            }

            string root = Path.DirectorySeparatorChar.ToString();
            if (Path.DirectorySeparatorChar == '\\')
            {
                if (path.Length < 3 || path[1] != ':' || (path[2] != '\\' && path[2] != '/'))
                {
                    return true;
                }
                root = path.Substring(0, 2) + "\\";
            }
            else if (path.Length == 0 || path[0] != Path.DirectorySeparatorChar)
            {
                return true;
            }
            // Framework path normalization can probe short names, so classify the lexical root first.
            DriveType driveType = getDriveType(root);
            return driveType == DriveType.Network || driveType == DriveType.Unknown ||
                driveType == DriveType.NoRootDirectory;
        }

        public static string ResolveLocalUncPath(Uri uri)
        {
            string path = uri.LocalPath;
            if (!path.StartsWith("\\") || uri.Segments.Length < 2)
            {
                return path;
            }
            string server = uri.Host;
            var parts = path.TrimStart('\\').Split('\\');

            // Only resolve paths pointing to this computer.
            if (!server.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase) &&
                !server.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                parts.Length < 2)
                return path;

            string share = parts[1];

            // Administrative drive shares: C$, D$, etc.
            if (share.Length == 2 && parts.Length >= 2 && 
                char.IsLetter(share[0]) &&
                share[1] == '$')
            {
                string drive = char.ToUpperInvariant(share[0]) + ":";
                var newPath = new List<string>(parts.Skip(2));
                newPath.Insert(0, drive);

                return string.Join("\\", newPath.ToArray());
            }

            return path;
        }

        private static DriveType GetSystemDriveType(string root)
        {
            return new DriveInfo(root).DriveType;
        }
    }
}
