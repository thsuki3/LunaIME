using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Luna;

internal partial class Desk
{
    enum ServiceState { Missing, Ready, Unavailable, Busy, Unknown }
    readonly record struct Probe(ServiceState State, int Pid = 0);
    [DllImport("kernel32.dll")]
    static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool WaitNamedPipe(string name, uint timeout);

    // Weasel 0.17.4, include/WeaselIPC.h. An independent blank TSF session.
    // No key events, focus messages, current application data or clipboard access.
    static async Task<Probe> InspectService(string server, int desktop)
    {
        int expected = 0;
        foreach (string name in new[]{"WeaselDeployer","WeaselServer"})
        foreach (var p in Process.GetProcessesByName(name))
        using (p)
        {
            if (p.SessionId != desktop) continue;
            if (name == "WeaselDeployer" || expected != 0) return new(ServiceState.Busy);
            if (!string.Equals(p.MainModule?.FileName,server,StringComparison.OrdinalIgnoreCase))
                return new(ServiceState.Unknown);
            expected = p.Id;
        }

        using var channel = new NamedPipeClientStream(".", Environment.UserName + @"\WeaselNamedPipe",
            PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        using var timeout = new CancellationTokenSource(2500);
        var ct = timeout.Token;
        try
        {
            try { await channel.ConnectAsync(650,ct); }
            catch (TimeoutException)
            {
                // An access restriction or a busy pipe is not evidence of a missing server.
                if (WaitNamedPipe(@"\\.\pipe\" + Environment.UserName + @"\WeaselNamedPipe",1) ||
                    Marshal.GetLastWin32Error() != 2) return new(ServiceState.Busy);
                return expected == 0 ? new(ServiceState.Missing) : new(ServiceState.Unavailable,expected);
            }
            if (expected == 0 || !GetNamedPipeServerProcessId(channel.SafePipeHandle,out var pid) || pid != expected)
                return new(ServiceState.Unknown);
            channel.ReadMode = PipeTransmissionMode.Message;
            var request = new byte[12 + 4096];
            BitConverter.TryWriteBytes(request.AsSpan(),0x8002);
            Encoding.Unicode.GetBytes("action=session\nsession.client_app=lunatray.exe\nsession.client_type=tsf\n.\n",
                request.AsSpan(12));
            await channel.WriteAsync(request,ct);
            var response = new byte[65536];
            int n = await channel.ReadAsync(response,ct);
            if (n < 4) return new(ServiceState.Unknown);
            // The server may append a large serialized window style. Drain the
            // whole pipe message before requesting session closure.
            while (!channel.IsMessageComplete)
                if (await channel.ReadAsync(request,ct) == 0) return new(ServiceState.Unknown);
            uint session = BitConverter.ToUInt32(response,0);
            if (session == 0) return new(ServiceState.Unavailable,expected);
            var end = new byte[12];
            BitConverter.TryWriteBytes(end.AsSpan(),0x8003);
            BitConverter.TryWriteBytes(end.AsSpan(8),session);
            await channel.WriteAsync(end,ct);
            await channel.ReadAsync(request,ct);
            var lines = Encoding.Unicode.GetString(response,4,n-4).Split('\0')[0].Split('\n');
            if (lines.Contains("status.schema_id=.default") || lines.Contains("status.disabled=1"))
                return new(ServiceState.Unavailable,expected);
            if (lines.Contains("status.schema_id=luna_local")) return new(ServiceState.Ready,expected);
            // Leave other custom schemes and unrecognized responses untouched.
            return new(ServiceState.Unknown,expected);
        }
        catch (OperationCanceledException) { return new(ServiceState.Busy); }
        catch (IOException) { return new(ServiceState.Busy); }
    }

    static bool CanRecover(Probe previous, Probe current) =>
        previous == current && current.State is ServiceState.Missing or ServiceState.Unavailable;

    internal static void TestLogin()
    {
        foreach (var state in Enum.GetValues<ServiceState>())
        foreach (var next in Enum.GetValues<ServiceState>())
        {
            bool allow = state == next && (state == ServiceState.Missing || state == ServiceState.Unavailable);
            if (CanRecover(new(state,1),new(next,1)) != allow || CanRecover(new(state,1),new(next,2)))
                throw new Exception("Service recovery policy");
        }
        void Scenario(int calls, int result, params Probe[] probes)
        {
            int launch = 0, next = 0;
            int code = RecoveryLoop(true, () => Task.FromResult(probes[next++]),
                () => { ++launch; return true; }, _ => Task.CompletedTask).GetAwaiter().GetResult();
            if (code != result || launch != calls || next != probes.Length) throw new Exception("Login sequence");
        }
        var ready = new Probe(ServiceState.Ready,9);
        var gone = new Probe(ServiceState.Missing);
        var busy = new Probe(ServiceState.Busy);
        var down = new Probe(ServiceState.Unavailable,8);
        Scenario(0,0,ready);
        Scenario(0,0,gone,busy,ready);
        Scenario(0,0,down,new Probe(ServiceState.Unavailable,9),ready);
        Scenario(0,7,busy,busy,busy,busy);
        Scenario(0,4,new Probe(ServiceState.Unknown));
        Scenario(1,0,gone,gone,ready);
        Scenario(1,0,down,down,ready);
        Scenario(1,6,gone,gone,gone);
        Console.WriteLine("Login recovery: missing, slow, unavailable, PID change, unknown and launch limit passed");
    }

    internal static async Task<int> LoginCheck(bool repair)
    {
        using var self = Process.GetCurrentProcess();
        int desktop = self.SessionId;
        var dir = Path.GetDirectoryName(Deployer);
        if (dir == null || !Path.IsPathFullyQualified(dir) || dir.StartsWith(@"\\") ||
            !Path.GetFileName(Path.TrimEndingDirectorySeparator(dir)).Equals("weasel-0.17.4",StringComparison.OrdinalIgnoreCase))
            return 2;
        var server = Path.Combine(dir,"WeaselServer.exe");
        if (!File.Exists(server)) return 2;
        var build = Path.Combine(WeaselUser,"build");
        if (!File.Exists(Path.Combine(build,Schema)) ||
            !File.ReadAllText(Path.Combine(build,"default.yaml")).Contains("schema: luna_local")) return 2;
        VerifyIndexes(build);
        bool Deploying()
        {
            if (!Mutex.TryOpenExisting(@"Local\LunaWeaselDeploy",out var deploying)) return false;
            deploying.Dispose();
            return true;
        }
        Task<Probe> Inspect() => Deploying() ? Task.FromResult(new Probe(ServiceState.Busy)) : InspectService(server,desktop);
        bool Launch()
        {
            if (Deploying()) return false;
            // Use Weasel's own single-instance handoff. Never kill or redeploy.
            using var fresh = Process.Start(new ProcessStartInfo(server) {
                WorkingDirectory=dir,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden
            });
            return fresh != null;
        }
        if (repair) await Task.Delay(1800);
        return await RecoveryLoop(repair,Inspect,Launch,Task.Delay);
    }

    static async Task<int> RecoveryLoop(bool repair, Func<Task<Probe>> inspect, Func<bool> launch, Func<int,Task> wait)
    {
        Probe last = new(ServiceState.Unknown);
        for (int attempt=0; attempt<4; ++attempt)
        {
            if (attempt != 0) await wait(3500);
            var now = await inspect();
            if (now.State == ServiceState.Ready) return 0;
            if (!repair || now.State == ServiceState.Unknown) return 4;
            if (CanRecover(last,now))
            {
                if (!launch()) return 5;
                await wait(2000);
                return (await inspect()).State == ServiceState.Ready ? 0 : 6;
            }
            last = now;
        }
        return 7;
    }
}
