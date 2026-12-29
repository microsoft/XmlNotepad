using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace XmlNotepad
{
    internal enum DWMWINDOWATTRIBUTE : uint
    {
        DWMWA_NCRENDERING_ENABLED,
        DWMWA_NCRENDERING_POLICY,
        DWMWA_TRANSITIONS_FORCEDISABLED,
        DWMWA_ALLOW_NCPAINT,
        DWMWA_CAPTION_BUTTON_BOUNDS,
        DWMWA_NONCLIENT_RTL_LAYOUT,
        DWMWA_FORCE_ICONIC_REPRESENTATION,
        DWMWA_FLIP3D_POLICY,
        DWMWA_EXTENDED_FRAME_BOUNDS,
        DWMWA_HAS_ICONIC_BITMAP,
        DWMWA_DISALLOW_PEEK,
        DWMWA_EXCLUDED_FROM_PEEK,
        DWMWA_CLOAK,
        DWMWA_CLOAKED,
        DWMWA_FREEZE_REPRESENTATION,
        DWMWA_PASSIVE_UPDATE_MODE,
        DWMWA_USE_HOSTBACKDROPBRUSH,
        DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19,
        DWMWA_USE_IMMERSIVE_DARK_MODE = 20,
        DWMWA_WINDOW_CORNER_PREFERENCE = 33,
        DWMWA_BORDER_COLOR,
        DWMWA_CAPTION_COLOR,
        DWMWA_TEXT_COLOR,
        DWMWA_VISIBLE_FRAME_BORDER_THICKNESS,
        DWMWA_SYSTEMBACKDROP_TYPE,
        DWMWA_LAST
    };


    internal static class Win32Helpers
    {
        [DllImport("Dwmapi")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, DWMWINDOWATTRIBUTE dwAttribute, ref int attrValue, uint cbAttribute);

        internal static bool UseImmersiveDarkMode(IntPtr handle, bool enabled)
        {
            if (IsWindows10OrGreater(17763))
            {
                var attribute = DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
                if (IsWindows10OrGreater(18985))
                {
                    attribute = DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE;
                }

                int useImmersiveDarkMode = enabled ? 1 : 0;
                return DwmSetWindowAttribute(handle, attribute,
                    ref useImmersiveDarkMode, sizeof(int)) == 0;
            }

            return false;
        }

        private static bool IsWindows10OrGreater(int build = -1)
        {
            return Environment.OSVersion.Version.Major >= 10 &&
                Environment.OSVersion.Version.Build >= build;
        }


        [DllImport("User32.dll")]
        private static extern IntPtr GetDC(HandleRef hWnd);

        [DllImport("User32.dll")]
        private static extern int ReleaseDC(HandleRef hWnd, HandleRef hDC);

        const int LOGPIXELSX = 88;    /* Logical pixels/inch in X                 */
        const int LOGPIXELSY = 90;    /* Logical pixels/inch in Y                 */

        [DllImport("GDI32.dll")]
        private static extern int GetDeviceCaps(HandleRef hDC, int nIndex);

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA1806")]
        public static Point GetDpi(IntPtr hwnd)
        {
            HandleRef desktopHwnd = new HandleRef(null, IntPtr.Zero);
            HandleRef windowDC = new HandleRef(null, GetDC(new HandleRef(null, hwnd)));
            var dpix = GetDeviceCaps(windowDC, LOGPIXELSX);
            var dpiy = GetDeviceCaps(windowDC, LOGPIXELSY);
            ReleaseDC(desktopHwnd, windowDC);
            return new Point(dpix, dpiy);
        }

        public static Point ConvertFromDeviceIndependentPixels(IntPtr hwnd, Point pos)
        {
            var dpi = GetDpi(hwnd);
            return new Point((int)((double)pos.X * (double)dpi.X / 96.0), (int)((double)pos.Y * (double)dpi.Y / 96.0));
        }

    }
}
