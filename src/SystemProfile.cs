using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Luna;

internal partial class Desk
{
    static readonly string[] Profile = ["lua/luna_emoji.lua", "luna_local.dict.yaml", "luna_local.schema.yaml", "luna.ico", "luna-zh.ico", "luna-en.ico",
        "zh-hans-t-essay-bgc.gram", "luna_priority.txt", "weasel.custom.yaml", "default.custom.yaml"];

    static string Source(string file) => Path.Combine(AppContext.BaseDirectory,"Weasel",file);
    internal static string WeaselUser =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Rime\Weasel","RimeUserDir",null) is string path &&
        !string.IsNullOrWhiteSpace(path) ? Path.GetFullPath(path) :
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Rime");

    static string? Deployer
    {
        get
        {
            foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
            {
                using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var install = machine.OpenSubKey(@"SOFTWARE\Rime\Weasel");
                if (install?.GetValue("WeaselRoot") is not string root) continue;
                var exe = Path.Combine(root, "WeaselDeployer.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }
    }

    const string Schema = "luna_local.schema.yaml";
    internal static byte[] TraditionalData()
    {
        var source = File.ReadAllText(Source(Schema));
        var next = source.Replace("name: luna_traditional\n    reset: 0","name: luna_traditional\n    reset: 1")
                         .Replace("name: luna_traditional\r\n    reset: 0","name: luna_traditional\r\n    reset: 1");
        if (source == next) throw new IOException("缺少繁体输入配置。");
        return System.Text.Encoding.UTF8.GetBytes(next);
    }
    static bool IsTraditional(string path) =>
        File.Exists(path) && new FileInfo(path).Length < 65536 &&
        File.ReadAllBytes(path).SequenceEqual(TraditionalData());
    internal static bool TraditionalEnabled => IsTraditional(Path.Combine(WeaselUser,Schema));

    static bool Matches(string file, string dest)
    {
        if (file == Schema && IsTraditional(dest)) return true;
        if (!File.Exists(dest) || new FileInfo(dest).Length != new FileInfo(Source(file)).Length) return false;
        using var a = File.OpenRead(Source(file));
        using var b = File.OpenRead(dest);
        return System.Security.Cryptography.SHA256.HashData(a).SequenceEqual(System.Security.Cryptography.SHA256.HashData(b));
    }

    const string OldTraditional = "E0C842814ECA9597CE5F4F2E9F4D5180611249B826E91A4DA3A91268EC0A3C44";
    static string Digest(byte[] bytes) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    const string PriorTraditional = "69DB347C633F7EC6FACEEB67F46347D10E400B958FC0D5B7B6FAA52E51F8BA86";
    // Upgrade only exact stock 0.3.0 through 0.3.9 files. Never replace a user edit.
    static bool PreviousStock(string file, byte[] bytes)
    {
        var sha = Digest(bytes);
        if (file == Schema && sha is OldTraditional or PriorTraditional or "18A72BD3D45CB2C2280888A70FB93B86637664CDE6F8EE403637DAC112481B9F" or "25DC92BE7087DE915019287851C17D26342A57AB0D82AEEDCEAB28269D95C83D") return true;
        if (file == "luna_priority.txt" && sha == "D7FC925B0CBFF6178DB6E2D5AFB396563B9D9C76539C5D6FC9DDED5841D085B9") return true;
        if (file == "weasel.custom.yaml" && sha == "2BBD3EFE768A38ABCEE1CA40E77D12D02ECD73C722AE9308FF91CEB24393A01E") return true;
        if (file == Schema && sha == "680B14012EDB1D8AE26546F88AB2FF5E1A734162385003102507E6962FF07A03") return true;
        var known = file switch
        {
            "weasel.custom.yaml" => "E18FA0ED19D2AD3F0E4626A1DC90DEB606BD76F32D737E23577DAE33ACC36629",
            "luna_local.schema.yaml" => "9410F40F822FC5ADB4AB1728B2C551418AAC38B1A76C6B0787AAD127EAF9CB27",
            _ => null
        };
        return known == sha;
    }

    internal static void Export(string target, bool allowIdentical = false)
    {
        Directory.CreateDirectory(target);
        if (File.GetAttributes(target).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("请使用真实的 Luna 用户目录。");
        var lua = Path.Combine(target,"lua");
        if (File.Exists(lua) || (Directory.Exists(lua) && File.GetAttributes(lua).HasFlag(FileAttributes.ReparsePoint)))
            throw new IOException("Lua 目录冲突 " + lua);
        var changes = new List<(string file,string dest,byte[]? prior)>();
        foreach (string file in Profile)
        {
            var dest = Path.Combine(target,file);
            if (!File.Exists(Source(file))) throw new IOException("安装包缺少 " + file);
            bool exists = File.Exists(dest);
            if (Directory.Exists(dest) || (exists && File.GetAttributes(dest).HasFlag(FileAttributes.ReparsePoint)))
                throw new IOException("路径冲突 " + dest);
            if (allowIdentical && Matches(file,dest)) continue;
            byte[]? prior = null;
            if (exists)
            {
                if (file is "weasel.custom.yaml" or "default.custom.yaml" or "luna_local.schema.yaml" or "luna_priority.txt" &&
                    new FileInfo(dest).Length < 65536)
                    prior = File.ReadAllBytes(dest);
                if (prior == null || (!(prior.Length == 0 && file.EndsWith(".custom.yaml")) &&
                    !(allowIdentical && PreviousStock(file,prior))))
                    throw new IOException("为保护已有配置，已停止导入。请先备份并手动合并 " + dest);
            }
            changes.Add((file,dest,prior));
        }
        var rollback = new Stack<(string dest,byte[]? prior)>();
        var backup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LunaIME","WeaselBackups","before-0310-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        try
        {
            Directory.CreateDirectory(lua);
            foreach (var (file,dest,prior) in changes)
            {
                using Stream source = file == Schema && prior != null && Digest(prior) is (OldTraditional or PriorTraditional)
                    ? new MemoryStream(TraditionalData(),false) : File.OpenRead(Source(file));
                using var output = new FileStream(dest,prior == null ? FileMode.CreateNew : FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                if (prior != null)
                {
                    var current = new byte[prior.Length];
                    if (output.Length != prior.Length) throw new IOException("文件已发生变化 " + dest);
                    output.ReadExactly(current);
                    if (!current.SequenceEqual(prior)) throw new IOException("文件已发生变化 " + dest);
                    if (prior.Length != 0)
                    {
                        Directory.CreateDirectory(backup);
                        File.WriteAllBytes(Path.Combine(backup,file),prior);
                    }
                    output.Position = 0;
                }
                rollback.Push((dest,prior));
                output.SetLength(0);
                source.CopyTo(output);
            }
        }
        catch
        {
            foreach (var (dest,prior) in rollback)
            {
                if (prior != null) File.WriteAllBytes(dest,prior);
                else File.Delete(dest);
            }
            throw;
        }
    }

    internal static void DeployWeasel(bool? traditional = null)
    {
        var exe = Deployer ?? throw new IOException("请先安装 Luna 所需的 Rime Windows 前端。");
        using var guard = new Mutex(true, @"Local\LunaWeaselDeploy", out bool first);
        if (!first) throw new IOException("已有部署正在进行。");
        Export(WeaselUser, true);
        var schema = Path.Combine(WeaselUser,Schema);
        byte[]? prior = null, replacement = null;
        if (traditional.HasValue && traditional.Value != TraditionalEnabled)
        {
            prior = File.ReadAllBytes(schema);
            replacement = traditional.Value ? TraditionalData() : File.ReadAllBytes(Source(Schema));
            ChangeMode(schema,prior,replacement);
        }
        try
        {
            CompileAndReload(exe);
        }
        catch
        {
            if (prior != null && replacement != null)
            {
                ChangeMode(schema,replacement,prior);
                CompileAndReload(exe);
            }
            throw;
        }
    }

    static void ChangeMode(string schema, byte[] expected, byte[] data)
    {
        if (File.GetAttributes(schema).HasFlag(FileAttributes.ReparsePoint) ||
            !(expected.SequenceEqual(TraditionalData()) || expected.SequenceEqual(File.ReadAllBytes(Source(Schema)))))
            throw new IOException("已保留自定义方案。");
        // The two versions only differ in a single reset byte.
        int pos = -1;
        if (data.Length != expected.Length) throw new IOException("方案长度异常。");
        for (int i = 0; i < data.Length; ++i)
            if (expected[i] != data[i]) { if (pos >= 0) throw new IOException("方案不匹配。"); pos = i; }
        using var stream = new FileStream(schema,FileMode.Open,FileAccess.ReadWrite,FileShare.None);
        var current = new byte[expected.Length];
        stream.ReadExactly(current);
        if (stream.Length != expected.Length || !current.SequenceEqual(expected) || pos < 0)
            throw new IOException("配置已变更。");
        stream.Position = pos;
        stream.WriteByte(data[pos]);
    }

    static void CompileAndReload(string exe)
    {
        var dir = Path.GetDirectoryName(exe)!;
        var server = Path.Combine(dir,"WeaselServer.exe");
        if (!File.Exists(server)) throw new IOException("找不到 Luna 输入服务。");
        using var p = Process.Start(new ProcessStartInfo(exe, "/deploy") {
            UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)!
        }) ?? throw new IOException("无法启动 Luna 部署工具。");
        if (!p.WaitForExit(120000) || p.ExitCode != 0)
            throw new IOException("尚未收到部署完成通知。请查看托盘状态，稍后重新部署。");
        VerifyWeasel();
        // A successful /deploy alone can leave an old service unable to map the
        // newly generated prism. Use Weasel's own graceful single-instance handoff.
        using var fresh = Process.Start(new ProcessStartInfo(server) {
            UseShellExecute = false, WorkingDirectory = dir
        }) ?? throw new IOException("无法重新加载 Luna 输入服务。");
        if (!fresh.WaitForInputIdle(10000) || fresh.WaitForExit(350))
            throw new IOException("Luna 输入服务未就绪，请稍后重新部署。");
    }

    internal static void VerifyIndexes(string build)
    {
        static byte[] Header(string path, string signature)
        {
            using var stream = File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite | FileShare.Delete);
            var data = new byte[40];
            stream.ReadExactly(data);
            if (stream.Length < 64 || !data.AsSpan().StartsWith(System.Text.Encoding.ASCII.GetBytes(signature)))
                throw new IOException("无法读取 Luna 索引 " + Path.GetFileName(path));
            return data;
        }
        // Rime Table 4 and Prism 3 both carry their dictionary checksum at byte 32.
        var table = Header(Path.Combine(build,"luna_local.table.bin"),"Rime::Table/");
        var prism = Header(Path.Combine(build,"luna_local.prism.bin"),"Rime::Prism/");
        if (table.AsSpan().StartsWith("Rime::Table/4."u8) && prism.AsSpan().StartsWith("Rime::Prism/3."u8)
            && !table.AsSpan(32,4).SequenceEqual(prism.AsSpan(32,4)))
            throw new IOException("词库与拼音索引不匹配，请重新部署。");
    }

    internal static void VerifyWeasel()
    {
        if (Deployer == null) throw new IOException("没有找到 Luna 部署工具。");
        string dir = WeaselUser;
        foreach (string file in Profile)
            if (!Matches(file,Path.Combine(dir,file))) throw new IOException("未部署或已自定义 " + file);
        string build = Path.Combine(dir,"build");
        foreach (string file in new[]{"luna_local.table.bin","luna_local.prism.bin","luna_local.schema.yaml"})
            if (!File.Exists(Path.Combine(build,file)) || new FileInfo(Path.Combine(build,file)).Length==0)
                throw new IOException("未生成 " + file + "，请重新部署。");
        VerifyIndexes(build);
        void Require(string file, string value)
        {
            if (!File.ReadAllText(Path.Combine(build,file)).Contains(value))
                throw new IOException($"部署结果缺少 {value}，请重新部署。");
        }
        Require("default.yaml","luna_local");
        Require("luna_local.schema.yaml","luna-zh.ico");
        Require("luna_local.schema.yaml","luna-en.ico");
        Require("weasel.yaml","candidate_spacing: 26");
        Require("weasel.yaml","luna_day");
        Require("weasel.yaml","display_tray_icon: false");
        Require("weasel.yaml","inline_preedit: true");
        Require(Schema,"version: 0.3.10");
        Require(Schema,"lua_filter@*luna_emoji");
        Require(Schema,"derive/^([dt])ing$/$1in/");
        Require(Schema,"fuzz/^([bjlmnpqxy])ing$/$1in/");
        var flag = TraditionalEnabled ? "1" : "0";
        if (!System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(Path.Combine(build,Schema)),
            @"name: luna_traditional\s+reset: " + flag + @"\b"))
            throw new IOException("简繁状态未生效。");
        Require(Schema,"s2t.json");
        Require(Schema,"simplifier@luna_convert");
        if (File.ReadAllText(Path.Combine(build, "luna_local.schema.yaml")).Contains("Control+space"))
            throw new IOException("检测到重复的中英文快捷键，请重新部署。");
    }

}
