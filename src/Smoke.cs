using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Luna;

internal partial class Desk
{
    internal static void Smoke(Rime r, bool capture)
    {
        var dir = Directory.CreateTempSubdirectory("LunaProfile");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName,"default.custom.yaml"),"personal");
            try { Export(dir.FullName,true); throw new Exception("non-empty profile overwritten"); }
            catch (IOException) { }
            if (dir.GetFiles().Length!=1 || File.ReadAllText(Path.Combine(dir.FullName,"default.custom.yaml"))!="personal")
                throw new Exception("profile conflict left files");
            File.WriteAllText(Path.Combine(dir.FullName,"default.custom.yaml"),"");
            File.WriteAllText(Path.Combine(dir.FullName,"weasel.custom.yaml"),"");
            Export(dir.FullName);
            Export(dir.FullName,true);
            try { Export(dir.FullName); throw new Exception("repeat export should fail"); }
            catch (IOException) { }
            var priority = Path.Combine(dir.FullName,"luna_priority.txt");
            var original = File.ReadAllText(priority);
            File.AppendAllText(priority,"个人词条");
            try { Export(dir.FullName,true); throw new Exception("custom priorities overwritten"); }
            catch (IOException) { }
            if (File.ReadAllText(priority) != original + "个人词条") throw new Exception("custom priorities modified");
            File.WriteAllText(priority,original);
            var file = Path.Combine(dir.FullName, Schema);
            var standard = File.ReadAllBytes(file);
            ChangeMode(file,standard,TraditionalData());
            Export(dir.FullName,true);
            if (!IsTraditional(file)) throw new Exception("Redeploy lost traditional setting");
            ChangeMode(file,TraditionalData(),standard);
            if (!File.ReadAllBytes(file).SequenceEqual(standard)) throw new Exception("Simplified reset");
            if (dir.GetFiles("*",SearchOption.AllDirectories).Length != Profile.Length) throw new Exception("Weasel profile");
            string index = Path.Combine(dir.FullName,"luna_local.prism.bin");
            var header = new byte[80];
            "Rime::Table/4.0"u8.CopyTo(header);
            File.WriteAllBytes(Path.Combine(dir.FullName,"luna_local.table.bin"),header);
            void RejectIndex()
            {
                try { VerifyIndexes(dir.FullName); }
                catch (IOException) { return; }
                throw new Exception("Invalid prism accepted");
            }
            RejectIndex();
            File.WriteAllBytes(index,[1,2,3]);
            RejectIndex();
            "Rime::Prism/3.0"u8.CopyTo(header);
            header[32] = 7;
            File.WriteAllBytes(index,header);
            RejectIndex();
            header[32] = 0;
            File.WriteAllBytes(index,header);
            VerifyIndexes(dir.FullName);
            Console.WriteLine("Missing, truncated and mismatched Rime index tests passed");
            var schema = File.ReadAllText(Path.Combine(dir.FullName,"luna_local.schema.yaml"));
            var theme = File.ReadAllText(Path.Combine(dir.FullName,"weasel.custom.yaml"));
            // Weasel on Windows handles Ctrl+Space itself. A second toggle cancels it.
            if (schema.Contains("Control+space") || !schema.Contains("icon: luna-zh.ico") || !schema.Contains("ascii_icon: luna-en.ico") || !theme.Contains("candidate_spacing: 26") ||
                !schema.Contains("Shift_L: commit_text") || !theme.Contains("style/display_tray_icon: false") ||
                !theme.Contains("style/inline_preedit: true")) throw new Exception("system defaults");
            Console.WriteLine("Weasel profile, conflict protection and system bindings passed");
        }
        finally { dir.Delete(true); }
        var app = new Application();
        var d = new Desk(r);
        var panel = new Settings(true,false);
        if (panel.Traditional.IsChecked != false || panel.Login.IsChecked != true)
            throw new Exception("Settings defaults");
        void PreviewSettings(string filename)
        {
            var view = panel.Body;
            view.Measure(new Size(358,double.PositiveInfinity));
            view.Arrange(new Rect(new Size(358,Math.Ceiling(view.DesiredSize.Height))));
            view.UpdateLayout();
            if (!capture) return;
            var bmp = new RenderTargetBitmap(358,(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
            bmp.Render(view);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var output = File.Create(filename);
            png.Save(output);
        }
        PreviewSettings("settings.png");
        panel.Close();
        r.Clear();
        r.SetTraditional(true);
        foreach (var c in "zhongguo") r.Key(c,out _);
        if (r.Items.FirstOrDefault() != "中國" || r.Finish() != "中國") throw new Exception("Traditional: " + string.Join(",",r.Items));
        r.SetTraditional(false);
        foreach (var c in "zhongguo") r.Key(c,out _);
        if (r.Finish() != "中国") throw new Exception("Simplified");
        Console.WriteLine("Settings defaults and 中国 / 中國 passed");
        var surface = (FrameworkElement)d.Content;
        d.Content = null;
        var wrapper = new Border { Child = surface, Background = d.Background, Resources = d.Resources,
            Width=834, Height=530, UseLayoutRounding = true };
        TextElement.SetForeground(wrapper, d.Foreground);
        TextElement.SetFontFamily(wrapper, d.FontFamily);
        TextElement.SetFontSize(wrapper, d.FontSize);
        void Layout()
        {
            wrapper.Background = d.Background;
            TextElement.SetForeground(wrapper, d.Foreground);
            wrapper.Measure(new Size(834,530));
            wrapper.Arrange(new Rect(0,0,834,530));
            wrapper.UpdateLayout();
            d.Place();
            wrapper.Measure(new Size(834,530));
            wrapper.Arrange(new Rect(0,0,834,530));
            wrapper.UpdateLayout();
            if (r.Composing && d.Choices.ActualWidth + 1 < d.Choices.DesiredSize.Width) throw new Exception("candidate overflow");
        }
        void Capture(string name)
        {
            Layout();
            if (!capture) return;
            var bmp = new RenderTargetBitmap((int)wrapper.ActualWidth,(int)wrapper.ActualHeight,96,96,PixelFormats.Pbgra32);
            bmp.Render(wrapper);
            var encoder = new PngBitmapEncoder();
            if (name == "phrases")
            {
                var sample = new PngBitmapEncoder();
                sample.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,new Int32Rect(33,84,595,106))));
                using var strip = File.Create("phrases-strip.png");
                sample.Save(strip);
            }
            if (name == "typo")
            {
                var sample = new PngBitmapEncoder();
                sample.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,new Int32Rect(33,84,765,106))));
                using var output = File.Create("typo-strip.png");
                sample.Save(output);
            }
            if (name is "jiushi" or "spacing")
            {
                var sample = new PngBitmapEncoder();
                sample.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,new Int32Rect(33,84,(int)Math.Ceiling(d.Panel.ActualWidth)+38,106))));
                using var file = File.Create(name == "spacing" ? "spacing-strip.png" : "candidates.png");
                sample.Save(file);
            }
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using var f = File.Create(name + ".png");
            encoder.Save(f);
        }
        Layout();
        if (d.dark) d.ToggleTheme(d,new());
        d.Editor.Text = "难得的";
        d.Editor.CaretIndex = d.Editor.Text.Length;
        foreach (var c in "shuangxiangbenfu") d.Send(c);
        Capture("phrases");
        if (r.Items[0]!="双向奔赴" || r.Corrections.Length!=0 || Waves()!=0)
            throw new Exception("phrase candidate");
        d.Send(32);
        if (d.Editor.Text!="难得的双向奔赴" || r.Composing)
            throw new Exception("phrase commit");
        d.Editor.Clear();
        int Waves() => d.Marks.Children.OfType<System.Windows.Shapes.Polyline>().Count();
        foreach (var c in "zhonfhuarmghg") d.Send(c);
        Capture("typo");
        if (r.Items[0] != "中华人民共和国" || Waves()!=1 || r.Corrections[0].Start!=0 ||
            !d.PreviewText.Text.StartsWith("zhonf'") || !d.Tip.Text.Contains("zhonf → zhong"))
            throw new Exception("mixed typo");
        var firstButton = (Button)d.Choices.Children[0];
        var firstLabel = (TextBlock)((DockPanel)firstButton.Content).Children[2];
        if (firstLabel.Text!="中华人民共和国" || firstLabel.ActualWidth<105)
            throw new Exception("long first candidate");
        d.Send(32);
        if (d.Editor.Text!="中华人民共和国" || Waves()!=0 || r.Corrections.Length!=0) throw new Exception("commit correction");
        d.Editor.Clear();
        foreach (var c in "zhonf") d.Send(c);
        d.Send(0xff08);
        d.Send('g');
        Layout();
        if (Waves()!=0 || d.PreviewText.Text!="zhong") throw new Exception("backspace");
        d.Reset();
        foreach (var c in "zhonfhuarmghg") d.Send(c);
        d.Send(0xff0d);
        if (d.Editor.Text!="zhonfhuarmghg") throw new Exception("preserve input");
        d.Editor.Clear();
        foreach (var c in "zhonfugo") d.Send(c);
        Layout();
        if (Waves()!=2) throw new Exception("two typos");
        d.Reset();
        d.Send('k');
        Capture("short");
        double shortWidth = d.Panel.ActualWidth;
        if (shortWidth < 100 || d.Editor.Text.Length != 0 || d.PreviewText.Text != "k")
            throw new Exception("inline preview");
        d.Reset();
        foreach (char c in "xuanxiang") d.Send(c);
        Capture("spacing");
        if (d.Choices.Children.Count != 5 || ((Button)d.Choices.Children[0]).Margin.Right < 8)
            throw new Exception("candidate spacing");
        d.Reset();
        foreach (char c in "jiushi") d.Send(c);
        Capture("jiushi");
        d.Send(0xff51);
        Layout();
        if (r.Cursor >= r.Preedit.Length) throw new Exception("inline cursor");
        d.Send(0xff53);
        d.Send(0xff54);
        Layout();
        if (r.Highlight == 0) throw new Exception("highlight");
        var row = (DockPanel)((Button)d.Choices.Children[r.Highlight]).Content;
        if (row.Children[0].Visibility != Visibility.Visible || ((Border)row.Children[0]).Background != Brushes.Black)
            throw new Exception("selection bar");
        d.Send(0xff56);
        Layout();
        if (r.Page != 1 || !d.Previous.IsEnabled) throw new Exception("next page");
        d.Previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (r.Page != 0) throw new Exception("previous page");
        d.Reset();
        foreach (var c in "shengqi") d.Send(c);
        Capture("emoji");
        ((Button)d.Choices.Children[4]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (d.Editor.Text!="😡" || r.Composing) throw new Exception("Emoji click");
        d.Editor.Clear();
        d.Reset();
        foreach (var c in "nijao")
        {
            var composition = new System.Windows.Input.TextComposition(System.Windows.Input.InputManager.Current, d.Editor, c.ToString());
            var args = new System.Windows.Input.TextCompositionEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, composition)
                { RoutedEvent = UIElement.PreviewTextInputEvent };
            d.Editor.RaiseEvent(args);
            if (!args.Handled) throw new Exception("unhandled key");
        }
        Capture("light");
        if (Waves()!=1 || r.Corrections[0].Start!=3) throw new Exception("nijao underline");
        if (r.Items[0] != "你好" || d.Panel.Visibility != Visibility.Visible) throw new Exception("candidate");
        ((Button)d.Choices.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (d.Editor.Text != "你好") throw new Exception("click");
        d.Editor.Clear();
        d.ToggleTheme(d,new());
        foreach (var c in "zhonfguo") d.Send(c);
        Capture("typo-dark");
        if (Waves()!=1) throw new Exception("dark mode");
        d.Reset();
        foreach (var c in "wojintianxiangchifan") d.Send(c);
        Capture("dark");
        d.Send(32);
        if (d.dark) d.ToggleTheme(d,new());
        d.Editor.Clear();
        foreach (var c in "danshaoxianrenruliangrenzheer")
        {
            d.Send(c);
            Layout();
            if (d.Panel.ActualWidth > d.Overlay.ActualWidth - 14 || d.Panel.ActualHeight > 45)
                throw new Exception("menu size");
        }
        Capture("verse");
        Console.WriteLine($"Menu widths {shortWidth:F0} / {d.Panel.ActualWidth:F0}");
        if (d.Panel.ActualWidth <= shortWidth+50) throw new Exception("auto width");
        d.Send(32);
        if (d.Editor.Text != "但少闲人如两人者耳") throw new Exception("classics");
        d.Editor.Clear();
        foreach (var c in "chuangqianmingyueguang") d.Send(c);
        d.Send(32);
        if (!d.ShowVerse(Poetry.Verse(d.Editor.Text))) throw new Exception("offline");
        Capture("couplet");
        d.Accept();
        if (d.Editor.Text != "床前明月光，疑是地上霜" || Poetry.Verse("但愿人长久，") != "千里共婵娟")
            throw new Exception("poem");
        d.Editor.Text = new string('月',32);
        d.Editor.CaretIndex = d.Editor.Text.Length;
        Layout();
        d.Ghost.Text = "，五十弦翻塞外声，沙场秋点兵。";
        Capture("overflow");
        if (d.Fallback.Visibility != Visibility.Visible || d.Suggestion.Text != d.Ghost.Text)
            throw new Exception("fallback");
        d.Accept();
        if (!d.Editor.Text.EndsWith("沙场秋点兵。")) throw new Exception("fallback accept");
        d.Editor.Clear();
        if (d.dark) d.ToggleTheme(d,new());
        foreach (char c in "babailifenhuixiazhi") d.Send(c);
        Capture("pozhenzi");
        d.Send(32);
        if (d.Editor.Text != "八百里分麾下炙" || !d.ShowVerse(Poetry.Verse(d.Editor.Text)) ||
            d.Ghost.Text != "，五十弦翻塞外声" || Poetry.Verse(d.Editor.Text + "，") != "五十弦翻塞外声")
            throw new Exception("school verse");
        Capture("nextline");
        d.Accept();
        if (d.Editor.Text != "八百里分麾下炙，五十弦翻塞外声") throw new Exception("school completion");
        d.Editor.Text = "输入法";
        d.Editor.Select(1,1);
        foreach (char c in "jiushi") d.Send(c);
        Layout();
        if (!d.PreviewText.Text.EndsWith("法") || d.Editor.Text != "输入法") throw new Exception("preedit");
        d.Reset();
        if (d.Editor.Text != "输入法" || d.Composition.Visibility != Visibility.Collapsed) throw new Exception("cancel");
        d.Editor.Text = new string('月',33);
        d.Editor.CaretIndex = d.Editor.Text.Length;
        foreach (char c in "danshaoxianrenruliangrenzheer") d.Send(c);
        Capture("wrap");
        d.Reset();
        foreach (var c in "zhonfhuarmghg") d.Send(c);
        Capture("typo-wrap");
        if (Waves()<1) throw new Exception("wrapped correction");
        d.Reset();
        d.Everyday(Capture);
        d.Switch(d,new());
        if (d.chinese) throw new Exception("mode");
        d.Close();
        app.Shutdown();
        Console.WriteLine("UI and local poetry passed");
    }

    void Everyday(Action<string> capture)
    {
        void Type(string input)
        {
            foreach (var c in input)
            {
                var composition = new TextComposition(InputManager.Current, Editor, c.ToString());
                var args = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                    { RoutedEvent = UIElement.PreviewTextInputEvent };
                Editor.RaiseEvent(args);
                if (!args.Handled) Insert(c.ToString());
            }
        }
        void Expect(string expected)
        {
            if (Editor.Text != expected || engine.Composing)
                throw new Exception($"Expected <{expected}>, got <{Editor.Text}> [{engine.Preedit}]");
        }
        Editor.Clear();
        Type("nihao,shijie!");
        Expect("你好，世界！");
        Type("2026/12/12 18:30 3.14 50%");
        Expect("你好，世界！2026/12/12 18:30 3.14 50%");
        Editor.Clear();
        Type("nihao6");
        Expect("你好6");
        Editor.Clear();
        Type("shi");
        HandleKey(Key.Down,ModifierKeys.None,false);
        string highlighted = engine.Items[1];
        var click = new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseDownEvent };
        Editor.RaiseEvent(click);
        Expect(highlighted);
        Editor.Clear();
        Type("nihao");
        HandleKey(Key.A,ModifierKeys.Control,false);
        Expect("你好");
        Type("jiaru");
        if (!HandleKey(Key.Z,ModifierKeys.Control,false)) throw new Exception("undo not captured");
        Expect("你好");
        Type("zhonfguo");
        HandleKey(Key.Escape,ModifierKeys.None,false);
        Expect("你好");
        Editor.Clear();
        Type("shuangxiangbenfu2");
        if (!engine.Composing || !NeedsCopy) throw new Exception("partial conversion");
        string copy = "";
        if (!CopyAll(s => copy=s) || copy!="双向奔赴" || NeedsCopy) throw new Exception("finish and copy");
        Expect("双向奔赴");
        Type("!");
        if (CopyAll(_=>throw new System.Runtime.InteropServices.COMException()) || !NeedsCopy)
            throw new Exception("clipboard busy");
        Expect("双向奔赴！");
        Type("zhonfguo");
        ClearText(this,new());
        Expect("");
        if (NeedsCopy || !Editor.CanUndo) throw new Exception("empty state");
        Editor.Undo();
        Expect("双向奔赴！中国");
        Editor.Text = "开头占位末尾";
        Editor.Select(2,2);
        Type("nihao");
        FinishComposition();
        Expect("开头你好末尾");
        if (CountCharacters("😀\r\n你好👩‍💻e\u0301")!=5) throw new Exception("grapheme count");
        Editor.Clear();
        Type("luna");
        HandleKey(Key.LeftShift,ModifierKeys.Shift,false);
        HandleKey(Key.LeftShift,ModifierKeys.Shift,true);
        ReleaseKey(Key.LeftShift);
        if (chinese || !Tip.Text.Contains("英文直输") || !Empty.Text.Contains("英文")) throw new Exception("held shift");
        Expect("luna");
        Type("Test.");
        Expect("lunaTest.");
        HandleKey(Key.Space,ModifierKeys.Control,false);
        HandleKey(Key.Space,ModifierKeys.Control,true);
        if (!chinese) throw new Exception("ctrl-space");
        HandleKey(Key.RightShift,ModifierKeys.Shift,false);
        HandleKey(Key.A,ModifierKeys.Shift,false);
        ReleaseKey(Key.RightShift);
        if (!chinese) throw new Exception("shift chord toggled");
        bool queued = false;
        var job = pending = Dispatcher.BeginInvoke(new Action(()=>queued=true));
        HandleKey(Key.Escape,ModifierKeys.None,false);
        if (queued || job.Status != System.Windows.Threading.DispatcherOperationStatus.Aborted)
            throw new Exception("verse survived escape");
        Editor.Clear();
        Type("2026/12/12 18:30");
        Insert("\r\n");
        Type("nihao,shijie!");
        Insert("\r\n");
        Type("nandedeshuangxiangbenfu");
        capture("everyday");
        HandleKey(Key.Space, ModifierKeys.None, false);
        Expect("2026/12/12 18:30\r\n你好，世界！\r\n难得的双向奔赴");
        Editor.Text = string.Concat(Enumerable.Repeat("第十行以后也应能看清候选词。\r\n",80));
        Editor.CaretIndex = Editor.Text.Length;
        Editor.ScrollToEnd();
        Type("zhonfhuarmghg");
        capture("everyday-scroll");
        if (Canvas.GetTop(Panel) < 0 || Canvas.GetTop(Panel)+Panel.ActualHeight > Area.ActualHeight+Area.Margin.Top ||
            !Marks.Children.OfType<System.Windows.Shapes.Polyline>().Any())
            throw new Exception("scrolled candidate");
        Reset();
        Editor.Clear();
        Console.WriteLine("Everyday input + copy + undo + mode + verse cancellation passed");
    }
}
