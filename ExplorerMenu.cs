using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Viewfy;

internal static class ExplorerMenu
{
    const string Images = @"Software\Classes\SystemFileAssociations\image";
    const string Legacy = Images + @"\shell\Viewfy.View";
    const string Handler = Images + @"\shellex\ContextMenuHandlers\Viewfy.View";
    const string Id = "{6573AA7C-B705-4B2F-810F-EDF969493E44}";
    const string Server = @"Software\Classes\CLSID\" + Id + @"\InprocServer32";
    static readonly string Dll = Path.Combine(AppContext.BaseDirectory, "ViewfyMenu.dll");
    static readonly string Exe = Path.Combine(AppContext.BaseDirectory, "Viewfy.exe");

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int change, uint flags, nint first, nint second);

    static bool Matches(string key, string value)
    {
        using var entry = Registry.CurrentUser.OpenSubKey(key);
        return string.Equals(entry?.GetValue("") as string, value, StringComparison.OrdinalIgnoreCase);
    }

    static bool LegacyEnabled => Matches(Legacy + @"\command", $"\"{Exe}\" \"%1\"");
    internal static bool Enabled => Matches(Handler, Id) && Matches(Server, Dll);

    internal static void Upgrade()
    {
        if (LegacyEnabled && File.Exists(Dll)) Set(true);
    }

    internal static bool PreviewEnabled =>
        Enabled && Registry.GetValue(@"HKEY_CURRENT_USER\" + Handler, "ShowPreview", 1) is not 0;

    internal static void SetPreview(bool visible)
    {
        if (!Enabled)
        {
            if (!visible) return;
            Set(true);
        }
        using var handler = Registry.CurrentUser.OpenSubKey(Handler, writable: true);
        if (handler == null) throw new IOException("Viewfy 메뉴 설정을 열 수 없습니다.");
        handler.SetValue("ShowPreview", visible ? 1 : 0, RegistryValueKind.DWord);
        SHChangeNotify(0x08000000, 0, 0, 0);
    }

    internal static void Set(bool enabled)
    {
        var user = Registry.CurrentUser;
        if (enabled)
        {
            if (!File.Exists(Dll)) throw new FileNotFoundException("ViewfyMenu.dll");
            using var server = user.CreateSubKey(Server);
            server.SetValue("", Dll);
            server.SetValue("ThreadingModel", "Apartment");
            using var handler = user.CreateSubKey(Handler);
            handler.SetValue("", Id);
        }
        else if (Enabled)
        {
            user.DeleteSubKeyTree(Handler, false);
            user.DeleteSubKeyTree(Server, false);
            using var clsid = user.OpenSubKey(@"Software\Classes\CLSID\" + Id);
            if (clsid is { SubKeyCount: 0, ValueCount: 0 })
                user.DeleteSubKey(@"Software\Classes\CLSID\" + Id, false);
        }
        if (LegacyEnabled) user.DeleteSubKeyTree(Legacy, false);
        SHChangeNotify(0x08000000, 0, 0, 0);
    }
}
