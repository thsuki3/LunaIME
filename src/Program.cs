using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Luna;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--ensure-service"] or ["--check-service"])
        {
            try
            {
                using var check = new Mutex(true,@"Local\LunaIME.LoginCheck",out bool firstCheck);
                return firstCheck ? Desk.LoginCheck(args[0]=="--ensure-service").GetAwaiter().GetResult() : 3;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name); return 1; }
        }
        if (args is ["--enable-tray"])
        {
            try { Tray.Enable(); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
        if (args is ["--deploy-weasel"] or ["--check-weasel"] or ["--tray-deploy"])
        {
            try
            {
                if (args[0] == "--check-weasel") Desk.VerifyWeasel();
                else Desk.DeployWeasel();
                Console.WriteLine($"Luna 全拼已部署到 {Desk.WeaselUser}");
                return 0;
            }
            catch (Exception ex)
            {
                if (args[0] == "--tray-deploy") MessageBox.Show(ex.Message,"Luna",MessageBoxButton.OK,MessageBoxImage.Warning);
                else Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
        if (args.Length != 0 && args is not (["--system"] or ["--preview"]) && !args.Contains("--test")) return 2;
        var test = args.Contains("--test");
        bool preview = !test && args.Contains("--preview");
        var root = test || preview ? Path.Combine(Path.GetTempPath(), "Luna-" + Guid.NewGuid()) :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LunaIME", "Rime02");
        try
        {
            using var guard = new Mutex(true, test || preview ? null : @"Local\LunaTestDesk02", out bool first);
            const string name = @"Local\Luna.Settings.0310";
            bool settings = args is ["--system"];
            if (!first)
            {
                if (settings && EventWaitHandle.TryOpenExisting(name, out var running))
                {
                    using (running) running.Set();
                    return 0;
                }
                // Older versions can keep their own editor open. Never attach the
                // new Rime engine to that editor's user database concurrently.
                if (settings)
                {
                    using var gate=new Mutex(true,@"Local\Luna.StandaloneSettings.0310",out bool acquired);
                    if (!acquired) return 0;
                    var manager=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                    try { Settings.Edit(null); return 0; }
                    finally { manager.Shutdown(); }
                }
                MessageBox.Show("试打窗口已在运行。", "Luna");
                return 0;
            }
            if (test)
            {
                if (args.Contains("--traditional"))
                {
                    Directory.CreateDirectory(root);
                    File.WriteAllBytes(Path.Combine(root,"luna_local.schema.yaml"),Desk.TraditionalData());
                    using var check = new Rime(root);
                    foreach (var c in "zhongguo") check.Key(c,out _);
                    if (check.Finish() != "中國") throw new Exception("Traditional default did not apply");
                    Console.WriteLine("Traditional schema startup passed");
                    return 0;
                }
                using var trial = new Rime(root);
                if (args.Contains("--school-test")) return SchoolTest.Check(trial);
                Desk.TestLogin();
                var code = Check(trial);
                Desk.Smoke(trial,args.Contains("--capture"));
                return code;
            }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Desk? window = null;
            using var signal = preview ? null : new EventWaitHandle(false, EventResetMode.AutoReset, name);
            var listener = signal == null ? null : ThreadPool.RegisterWaitForSingleObject(signal,
                (_,_) => app.Dispatcher.BeginInvoke(new Action(() => {
                    if (!Settings.FocusExisting()) window?.OpenSettings();
                })), null, Timeout.Infinite, false);
            try
            {
                // Opening settings alone never starts the trial engine.
                if (settings) { Settings.Edit(null); app.Shutdown(); return 0; }
                using var engine = new Rime(root);
                window = new Desk(engine);
                window.UseSettings();
                if (preview) window.Title += "  ·  临时预览";
                app.MainWindow = window;
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                return app.Run(window);
            }
            finally { listener?.Unregister(null); }
        }
        catch (Exception ex)
        {
            if (test) Console.Error.WriteLine(ex);
            else MessageBox.Show(ex.Message, "Luna");
            return 1;
        }
        finally
        {
            if ((test || preview) && Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
    static int Check(Rime e)
    {
        int fails = 0;
        var times = new List<double>();
        void Feed(string s)
        {
            e.Clear();
            foreach (char c in s)
            {
                var start = Stopwatch.GetTimestamp();
                if (!e.Key(c, out var early) || early != "") throw new Exception("丢键 " + s);
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
        }
        // Test initial ranking before other commits establish sentence context.
        foreach (var (code, first, visible) in new (string,string,string)[] {
            ("tin","挺","听"), ("ting","听","挺"), ("tinhao","挺好","听好"),
            ("tinshuo","听说","听说"), ("tinjian","听见","听见"), ("dinwei","定位","定位"),
            ("ti'n","体内","替你"), ("wojuedetinhao","我觉得挺好","我觉得挺好"),
            ("jin","进","经"), ("xin","新","信"), ("yin","因","应"), ("nin","您","宁"),
            ("min","民","明"), ("pin","品","平"), ("qin","亲","请"), ("bin","斌","并"),
            ("lin","林","领"), ("mintian","明天","明天"), ("minbai","明白","明白"),
            ("pinyin","拼音","拼音"), ("jintian","今天","今天"), ("yinwei","因为","因为") })
        {
            Feed(code);
            Console.WriteLine($"{code} [{e.Preedit}] {string.Join(' ',e.Items)}");
            if (e.Items.FirstOrDefault() != first || !e.Items.Contains(visible)) {
                Console.WriteLine($"unexpected: {code} expected {first} / {visible}");
                fails++;
            }
        }
        foreach (var (input, correction) in new (string,string)[] {
            ("shuangxiangbenfu",""), ("shuangxiangbf",""), ("sxbf",""),
            ("zhonfhuarmghg","zhonf:zhong"), ("zhonf","zhonf:zhong"), ("zhonfguo","zhonf:zhong"),
            ("zhonfhuarenmingongheguo","zhonf:zhong"), ("gonfzuo","gonf:gong"), ("nijao","jao:hao"),
            ("nihoa","hoa:hao"), ("nihhao","hhao:hao"), ("niihao","nii:ni"), ("zhongugo","ugo:guo"),
            ("wojintianxiangcjifan","cji:chi"), ("zhonghuarmghg",""), ("zhongguo",""), ("zhong",""),
            ("zhon",""), ("zhrmghg",""), ("nihao",""), ("xinfa",""), ("xi'an",""), ("nv",""),
            ("zhonf'huarmghg","zhonf:zhong"), ("zhonfugo","zhonf:zhong,ugo:guo")
        })
        {
            Feed(input);
            var actual = string.Join(",", e.Corrections.Select(f => f.Typed+":"+f.Reading));
            if (correction != actual)
            {
                Console.WriteLine($"Unexpected marks: {input} [{e.Preedit}] {actual} expected {correction}");
                fails++;
            }
        }
        foreach (var (code, expected) in new (string,string)[] {
            ("shuangxiangbenfu","双向奔赴"), ("shuang'xiang'ben'fu","双向奔赴"),
            ("sxbf","双向奔赴"), ("shuangxiangbf","双向奔赴"), ("nandedeshuangxiangbenfu","难得的双向奔赴"),
            ("qingxujiazhi","情绪价值"), ("xianghuchengjiu","相互成就"),
            ("lusishuishou","鹿死谁手"), ("lusisheishou","鹿死谁手"), ("cunwangweibu","存亡未卜"),
            ("shuangxiang","双向"), ("benfu","奔赴"), ("shuangxiangxuanze","双向选择"),
            ("zhonfhuarmghg","中华人民共和国"), ("zhonfguo","中国"), ("zhonf","中"),
            ("zhonfhuarenmingongheguo","中华人民共和国"), ("zhonghuarmghg","中华人民共和国"),
            ("zhonfwen","中文"), ("gonfzuo","工作"),
            ("babailifenhuixiazhi","八百里分麾下炙"),("wushixianfansaiwaisheng","五十弦翻塞外声"),
            ("babailifenhuixiazhiwushixianfansaiwaisheng","八百里分麾下炙五十弦翻塞外声"),
            ("jiaru","假如"), ("li","里"), ("buquan","补全"),
            ("danshaoxianrenruliangrenzheer","但少闲人如两人者耳"), ("chuangqianmingyueguang","床前明月光"),
            ("mingyuejishiyou","明月几时有"), ("guanguanjujiu","关关雎鸠"), ("danyuanrenchangjiu","但愿人长久"),
            ("nijao","你好"), ("nihao","你好"), ("nihoa","你好"), ("nihhao","你好"),
            ("niihao","你好"), ("zhongguo","中国"), ("zhongugo","中国"), ("woaini","我爱你"),
            ("shurufa","输入法"), ("zidongbuquan","自动补全"), ("wojintianxiangchifan","我今天想吃饭"),
            ("wojintianxiangcjifan","我今天想吃饭"), ("wojintianxiangchifna","我今天想吃饭"),
            ("zhinengjiucuo","智能纠错"), ("xi'an","西安") })
        {
            Feed(code);
            Console.Write($"{code}  [{e.Preedit}] {string.Join(" ",e.Items)}");
            e.Key(' ',out string value);
            Console.WriteLine($" => {value}");
            if (value != expected || e.Composing) fails++;
        }
        foreach (var (code, expected) in new (string,string)[] {
            ("wo","我"), ("ni","你"), ("ta","他"), ("you","有"), ("zai","在"), ("de","的"),
            ("shi","是"), ("le","了"), ("hao","好"), ("xiang","想"), ("he","和"), ("bu","不"),
            ("ye","也"), ("yi","一"), ("kan","看"), ("liyou","理由"), ("lijie","理解"),
            ("jiaruwomen","加入我们"), ("jiaruqun","加入群"), ("limian","里面"), ("lixiang","理想"),
            ("lianxi","联系"), ("zhongwen","中文"), ("xianzai","现在"), ("weixin","微信") })
        {
            Feed(code);
            if (e.Items.FirstOrDefault() != expected)
            {
                Console.WriteLine($"unexpected: {code} {string.Join(' ',e.Items)}");
                fails++;
            }
        }
        Feed("shengqi");
        var firstPage = e.Items;
        Console.WriteLine("Emoji: " + string.Join(" ",firstPage));
        if (firstPage.ElementAtOrDefault(4)!="😡") fails++;
        e.Key('=', out _);
        if (e.Page != 1 || e.Items.Contains("😡")) fails++;
        e.Key('-', out _);
        if (e.Page != 0 || !firstPage.SequenceEqual(e.Items)) fails++;
        var original = e.Items[0];
        e.Key(' ',out var word);
        if (word != original) fails++;
        foreach(var (code,emoji) in new (string,string)[] {
            ("shengqi","😡"), ("sheng'qi","😡"), ("kaixin","😄"), ("dianzan","👍"),
            ("yueliang","🌙"), ("aixin","❤️"), ("xiexie","🙏"), ("shengrikuaile","🎂") })
        {
            Feed(code);
            if(e.Items.Length!=5 || e.Items[4]!=emoji) { Console.WriteLine("Emoji order: "+code); fails++; }
            e.Key('5',out var icon);
            if(icon!=emoji || e.Composing) fails++;
        }
        Feed("shengqilai");
        if(e.Items.Contains("😡")) fails++;
        e.SetTraditional(true);
        Feed("shengqi");
        if(e.Items.ElementAtOrDefault(4)!="😡") fails++;
        e.Clear();
        e.SetTraditional(false);
        Feed("tin"); e.Key(' ',out var tin);
        if (tin != "挺") fails++;
        Feed("jiaru");
        if (!e.Items.Contains("加入")) fails++;
        Feed("buquan");
        if (!e.Items.Contains("不全")) fails++;
        Feed("shi"); e.Key('=', out _);
        if (e.Page != 1) fails++;
        e.Key('-',out _);
        if (e.Page != 0 || e.Items.Length < 2) fails++;
        var second = e.Items[1];
        e.Key('2',out var chosen);
        if (chosen != second) fails++;
        Feed("nihaop"); e.Key(0xff08,out _); e.Key(' ',out var corrected);
        if (corrected != "你好") fails++;
        Feed("abc"); e.Key(0xff0d,out var raw);
        if (raw != "abc") fails++;
        Feed("ni"); e.Key(0xff1b,out _);
        if (e.Composing) fails++;
        for (int i = 0; i < 100; i++)
        {
            Feed("wojintianxiangchifan");
            e.Key(' ',out var s);
            if (s != "我今天想吃饭") fails++;
        }
        times.Sort();
        Console.WriteLine($"keys={times.Count}, p95={times[times.Count*95/100]:F2} ms, failures={fails}");
        return fails == 0 ? 0 : 1;
    }
}
