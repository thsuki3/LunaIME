using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Luna;

internal static class Tray
{
    static readonly string Exe = Path.Combine(AppContext.BaseDirectory, "LunaTray.exe");
    static string Link
    {
        get
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            if (!Path.IsPathFullyQualified(folder)) throw new IOException("无法定位当前用户的启动目录。");
            return Path.Combine(folder, "Luna 托盘.lnk");
        }
    }

    // Only manage our own shortcut. Do not silently redirect other startup entries.
    static bool Startup(bool? enabled = null)
    {
        string path = Link;
        bool exists = File.Exists(path);
        if (!exists && enabled != true) return false;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true)!)!;
        dynamic? link = null;
        try
        {
            link = shell.CreateShortcut(path);
            if (exists && (!string.Equals((string)link.TargetPath, Exe, StringComparison.OrdinalIgnoreCase)
                || (string)link.Arguments is not ("" or "--login")))
                throw new IOException("启动目录已有同名快捷方式指向其他位置，请先核对。");
            if (enabled == null || enabled == exists) return exists;
            if (!enabled.Value) { File.Delete(path); return false; }
            if (!File.Exists(Exe)) throw new IOException("缺少 LunaTray.exe。");
            link.TargetPath = Exe;
            link.Arguments = "--login";
            link.Description = "Luna";
            link.WorkingDirectory = AppContext.BaseDirectory;
            link.IconLocation = Exe + ",0";
            link.Save();
            if (!File.Exists(path)) throw new IOException("创建登录启动快捷方式失败。");
            return true;
        }
        finally
        {
            if (link != null) Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
        }
    }

    internal static void Start()
    {
        using var process = Process.Start(new ProcessStartInfo(Exe) {
            WorkingDirectory = AppContext.BaseDirectory, UseShellExecute = false
        }) ?? throw new IOException("无法启动 Luna 托盘。");
        if (process.WaitForExit(350) && process.ExitCode != 0)
            throw new IOException($"托盘启动失败（{process.ExitCode}）。");
    }

    internal static void Enable()
    {
        Start();
        Startup(true);
    }

    internal static bool LoginEnabled => Startup() || !File.Exists(Path.Combine(Desk.WeaselUser,"luna_local.schema.yaml"));
    internal static void SetLogin(bool value)
    {
        if (value) Enable();
        else Startup(false);
    }
}
