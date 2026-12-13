using System.IO;
using System.Runtime.InteropServices;
using Ptr = System.IntPtr;

namespace Luna;

internal sealed class Rime : IDisposable
{
    // librime 1.18.0 x64 C ABI. All string outputs are borrowed until Free*.
    [StructLayout(LayoutKind.Sequential)]
    struct Traits
    {
        public int Size;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Shared;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string User;
        public Ptr Name, Code, Version;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string App;
        public Ptr Modules;
        public int Level;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Logs;
        public Ptr Prebuilt, Staging;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Context
    {
        public int Size;
        // RimeComposition begins on an 8-byte boundary in the native x64 RimeContext.
        private int padding;
        public int Length, Cursor, Start, End;
        public Ptr Preedit;
        public int PageSize, Page, Last, Highlight, Count;
        public Ptr Items, Keys, Preview, Labels;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Output { public int Size; public Ptr Text; }
    const string Lib = "rime.dll";
    [DllImport(Lib)] static extern void RimeSetup(ref Traits traits);
    [DllImport(Lib)] static extern void RimeInitialize(ref Traits traits);
    [DllImport(Lib)] static extern int RimeStartMaintenance(int full);
    [DllImport(Lib)] static extern void RimeJoinMaintenanceThread();
    [DllImport(Lib)] static extern Ptr RimeCreateSession();
    [DllImport(Lib)] static extern int RimeSelectSchema(Ptr id, string name);
    [DllImport(Lib)] static extern int RimeDestroySession(Ptr id);
    [DllImport(Lib)] static extern void RimeFinalize();
    [DllImport(Lib)] static extern int RimeProcessKey(Ptr id, int key, int mask);
    [DllImport(Lib)] static extern int RimeCommitComposition(Ptr id);
    [DllImport(Lib)] static extern void RimeClearComposition(Ptr id);
    [DllImport(Lib)] static extern int RimeGetContext(Ptr id, ref Context context);
    [DllImport(Lib)] static extern int RimeFreeContext(ref Context context);
    [DllImport(Lib)] static extern int RimeGetCommit(Ptr id, ref Output output);
    [DllImport(Lib)] static extern int RimeFreeCommit(ref Output output);
    [DllImport(Lib)] static extern void RimeSetOption(Ptr id, string name, int value);
    public void SetTraditional(bool value) => RimeSetOption(session, "luna_traditional", value ? 1 : 0);
    readonly Ptr session;
    public string Preedit { get; private set; } = "";
    public Correction[] Corrections { get; private set; } = [];
    public int Cursor { get; private set; }
    public string[] Items { get; private set; } = [];
    public int Highlight, Page;
    public bool Last;
    public bool Composing => Preedit.Length > 0;
    public Rime(string user)
    {
        Directory.CreateDirectory(user);
        var t = new Traits { Size = Marshal.SizeOf<Traits>() - 4,
            Shared = Path.Combine(AppContext.BaseDirectory, "data"), User = user,
            App = "rime.luna", Level = 2, Logs = "" };
        RimeSetup(ref t);
        RimeInitialize(ref t);
        if (RimeStartMaintenance(1) != 0) RimeJoinMaintenanceThread();
        session = RimeCreateSession();
        if (session == 0 || RimeSelectSchema(session, "luna_local") == 0)
            throw new InvalidOperationException("无法加载 Luna 全拼，请检查 data 目录和词库。");
    }
    public void Clear()
    {
        RimeClearComposition(session);
        Preedit = "";
        Corrections = [];
        Items = [];
    }
    public bool Key(int code, out string commit) =>
        ReadResult(RimeProcessKey(session, code, 0) != 0, out commit);

    public string Finish()
    {
        if (!Composing) return "";
        ReadResult(RimeCommitComposition(session) != 0, out string commit);
        return commit;
    }

    bool ReadResult(bool used, out string commit)
    {
        commit = "";
        Output o = new() { Size = Marshal.SizeOf<Output>() - 4 };
        if (RimeGetCommit(session, ref o) != 0)
        {
            try { commit = Marshal.PtrToStringUTF8(o.Text) ?? ""; }
            finally { RimeFreeCommit(ref o); }
        }
        Context c = new() { Size = Marshal.SizeOf<Context>() - 4 };
        if (RimeGetContext(session, ref c) == 0)
            throw new InvalidOperationException("Rime 读取失败");
        try
        {
            Preedit = Marshal.PtrToStringUTF8(c.Preedit) ?? "";
            // librime reports the preedit cursor as a byte index in UTF-8.
            var bytes = System.Text.Encoding.UTF8.GetBytes(Preedit);
            Cursor = System.Text.Encoding.UTF8.GetCharCount(bytes, 0, Math.Clamp(c.Cursor,0,bytes.Length));
            Highlight = c.Highlight;
            Page = c.Page;
            Last = c.Last != 0;
            // RimeCandidate = { text, comment, reserved }. Read the active
            // candidate's pronunciation before releasing the native context.
            var hint = Highlight >= 0 && Highlight < c.Count
                ? Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(c.Items,(3*Highlight+1)*Ptr.Size)) : null;
            Corrections = Correction.Find(Preedit, hint);
            Items = new string[c.Count];
            for (int i = 0; i < c.Count; ++i)
                Items[i] = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(c.Items, i * 3 * Ptr.Size)) ?? "";
        }
        finally { RimeFreeContext(ref c); }
        return used;
    }
    public void Dispose()
    {
        RimeDestroySession(session);
        RimeFinalize();
    }
}
