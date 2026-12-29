using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace penartis.Services;

internal static class Distribution
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder name);

    static string? PackageFamily()
    {
        uint length = 128;
        var name = new StringBuilder((int)length);
        int result = GetCurrentPackageFamilyName(ref length, name);
        return result switch
        {
            0 => name.ToString(),
            15700 => null, // APPMODEL_ERROR_NO_PACKAGE
            _ => throw new Win32Exception(result)
        };
    }

    public static readonly string? Family = PackageFamily();
    public static string ToolbarTitle => Family == null ? "Penartis" : "Penartis · MSIX";
    public static bool ShowSupport => Family == null || File.Exists(Path.Combine(AppContext.BaseDirectory, "support.enabled"));

    internal static string DataFolder(string local, string? family) => family == null
        ? Path.Combine(local, "penartis")
        : Path.Combine(local, "Packages", family, "LocalState", "penartis");
}
