using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using System.IO;

namespace XmlNotepad
{
    internal class AppHelpers
    {
        internal static string GetWritableApplicationPath()
        {
            var path = Path.GetDirectoryName(Application.ExecutablePath);
            try
            {
                File.WriteAllText(Path.Combine(path, "names.txt"), "test");
                return path;
            }
            catch (Exception)
            {
                // nope! 
            }
            return GetApplicationTempPath();
        }

        internal static string GetApplicationTempPath()
        {
            // Ok, try the %USERPROFILE%\AppData\Local\Programs.
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var path = Path.Combine(local, "Programs");
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                path = Path.Combine(path, "XmlNotepad");
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                File.WriteAllText(Path.Combine(path, "names.txt"), "test");
                return path;
            }
            catch (Exception)
            {
                // nope?!
            }

            // fall back on last resort!
            var temp = Path.GetTempPath();
            var scratch = Path.Combine(temp, "XmlNotepad");
            Directory.CreateDirectory(scratch);
            return scratch;
        }

    }
}
