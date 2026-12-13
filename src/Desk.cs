using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Luna;

internal partial class Desk : Window
{
    readonly Rime engine;
    bool chinese = true, dark, shift;
    DispatcherOperation? pending;
    bool copied;
    int characters;
    string Help => chinese ? "空格确认     1–5 选词     − / = 翻页     Enter 输入原文     Shift 切换中英     Esc 取消"
        : "英文直输     Shift 或 Ctrl + 空格切回中文";
    public Desk(Rime r)
    {
        engine = r;
        InitializeComponent();
        Tip.Text = Help;
        Editor.PreviewKeyDown += Press;
        Editor.PreviewKeyUp += (_, e) => ReleaseKey(e.Key);
        Editor.PreviewTextInput += (_,e) =>
        {
            if (!chinese || e.Text.Length != 1 || e.Text[0] > 127) return;
            var c = e.Text[0];
            if (c > 32 || (c == 32 && engine.Composing)) e.Handled = TypeCharacter(c);
        };
        Editor.PreviewMouseDown += (_,e) => {
            shift = false;
            if (e.ChangedButton is MouseButton.Left or MouseButton.Right) FinishComposition();
            Stop();
        };
        Editor.TextChanged += (_,_) => {
            copied = false;
            characters = CountCharacters(Editor.Text);
            Info();
            ScheduleVerse();
        };
        // WPF reports the caret update following a text insertion separately.
        Editor.SelectionChanged += (_,_) => Stop(cancelPending:false);
        Editor.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_,_) => Place()));
        Area.SizeChanged += (_,_) => Place();
        Loaded += (_,_) => { Editor.Focus(); Info(); };
        Deactivated += (_,_) => { shift = false; Stop(); HideComposition(); };
        Activated += (_,_) => { if (engine.Composing) RenderCandidates(); };
        Closing += (_,e) => {
            if (!IsLoaded || !NeedsCopy) return;
            Stop();
            var answer = MessageBox.Show(this,
                "试打内容不会自动保存。要复制全文后再退出吗？\n\n选择“否”会直接丢弃内容，选择“取消”可继续编辑。",
                "退出 Luna", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            e.Cancel = answer == MessageBoxResult.Cancel || (answer == MessageBoxResult.Yes && !CopyAll(Clipboard.SetText));
        };
        Closed += (_,_) => Stop();
        if (Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is 0) ToggleTheme(this, new RoutedEventArgs());
    }

    void ReleaseKey(Key k)
    {
        if (k is not (Key.LeftShift or Key.RightShift)) return;
        if (shift) Switch(this,new());
        shift = false;
    }

    void Press(object sender, KeyEventArgs e)
    {
        e.Handled = HandleKey(e.Key, Keyboard.Modifiers, e.IsRepeat);
    }

    bool HandleKey(Key k, ModifierKeys mods, bool repeat)
    {
        if (k is Key.LeftShift or Key.RightShift)
        {
            if (!repeat) shift = mods == ModifierKeys.Shift;
            return false;
        }
        shift = false;
        if (k == Key.Space && mods == ModifierKeys.Control)
        {
            if (!repeat) Switch(this,new());
            return true;
        }
        if (k == Key.Tab && Ghost.Text.Length > 0 && mods == ModifierKeys.None)
        {
            Accept();
            return true;
        }
        if (k == Key.Escape) { Reset(); return true; }
        if (mods.HasFlag(ModifierKeys.Alt)) return false;
        if (mods.HasFlag(ModifierKeys.Control))
        {
            if (k == Key.C && mods == ModifierKeys.Control && !engine.Composing &&
                Editor.SelectionLength > 0 && Editor.SelectionLength == Editor.Text.Length)
            {
                CopyAll(Clipboard.SetText);
                return true;
            }
            if (engine.Composing && k is (Key.Z or Key.Y))
            {
                Reset(); // Do not undo a previously committed word as well.
                return true;
            }
            if (k is Key.A or Key.V or Key.X or Key.Left or Key.Right or Key.Home or Key.End
                or Key.Up or Key.Down or Key.Back or Key.Delete)
                FinishComposition();
            return false;
        }
        if (mods == ModifierKeys.Shift && k is (Key.Insert or Key.Delete))
        {
            FinishComposition();
            return false;
        }
        if (!chinese || !engine.Composing) return false;
        var code = k switch
        {
            Key.Enter => 0xff0d, Key.Space => 32, Key.Back => 0xff08, Key.Delete => 0xffff,
            Key.Left => 0xff51, Key.Up => 0xff52, Key.Right => 0xff53, Key.Down => 0xff54,
            Key.Home => 0xff50, Key.End => 0xff57, Key.PageUp => 0xff55, Key.PageDown => 0xff56,
            Key.Tab => 0xff09, _ => 0
        };
        if (code == 0) return false;
        Send(code);
        return true;
    }

    bool TypeCharacter(char c)
    {
        // Rime offers punctuation candidates for slash, percent, etc. A following
        // digit would select a symbol instead of entering the date or time.
        int i = Editor.SelectionStart;
        bool numericSeparator = !engine.Composing && i > 0 && c is ('/' or ':' or '.' or '%')
            && char.IsAsciiDigit(Editor.Text[i-1]);
        bool literalDigit = char.IsAsciiDigit(c) && (!engine.Composing || c is '0' or > '5');
        if (numericSeparator || literalDigit || char.IsAsciiLetterUpper(c))
        {
            FinishComposition();
            return false; // Let TextBox insert literal text and handle undo.
        }
        return Send(c);
    }

    void FinishComposition()
    {
        if (!engine.Composing) return;
        var text = engine.Finish();
        if (text.Length > 0) Insert(text);
        RenderCandidates();
    }

    void Accept()
    {
        var text = Ghost.Text;
        Stop();
        Insert(text);
    }
    void Insert(string text)
    {
        int start = Editor.SelectionStart;
        Editor.SelectedText = text;
        Editor.Select(start + text.Length, 0);
        if (Editor.CaretIndex == Editor.Text.Length) Editor.ScrollToEnd();
    }
    bool Send(int key)
    {
        Stop();
        bool used = engine.Key(key, out var text);
        if (text.Length > 0) Insert(text);
        RenderCandidates();
        return used || text.Length > 0;
    }
    void Reset()
    {
        Stop();
        engine.Clear();
        RenderCandidates();
    }
    static int CountCharacters(string text)
    {
        // Count visible text elements, not UTF-16 code units or CR/LF.
        int count = 0;
        for (int i = 0; i < text.Length;)
        {
            if (text[i] is not ('\r' or '\n')) count++;
            i += System.Globalization.StringInfo.GetNextTextElementLength(text.AsSpan(i));
        }
        return count;
    }
    void Info()
    {
        Count.Text = $"{characters} 字";
        Empty.Visibility = Editor.Text.Length == 0 && !engine.Composing ? Visibility.Visible : Visibility.Hidden;
    }
    void PreviousPage(object sender, RoutedEventArgs e) => Send(0xff55);
    void NextPage(object sender, RoutedEventArgs e) => Send(0xff56);

    void HideComposition()
    {
        Panel.Visibility = Composition.Visibility = Visibility.Collapsed;
        Editor.CaretBrush = (Brush)Resources["Ink"];
        Marks.Children.Clear();
        if (PreviewText.Text.Length > 0) PreviewText.Clear();
    }

    void RenderCandidates()
    {
        Info();
        if (!engine.Composing) { HideComposition(); return; }
        Composition.Visibility = Visibility.Visible;
        Editor.CaretBrush = Brushes.Transparent;
        if (engine.Corrections.Length > 0)
        {
            var detail = string.Join("    ", engine.Corrections.Select(c => $"{c.Typed} → {c.Reading}").Distinct().Take(3));
            Tip.Text = $"拼音纠错    {detail}      空格选词     Enter 输入原文";
        }
        else Tip.Text = Help;
        string spelling = engine.Preedit.Replace(' ', (char)39);
        PreviewText.Text = Editor.Text.Remove(Editor.SelectionStart, Editor.SelectionLength)
            .Insert(Editor.SelectionStart, spelling);
        Panel.Visibility = engine.Items.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Previous.IsEnabled = engine.Page > 0;
        Next.IsEnabled = !engine.Last;
        Choices.Children.Clear();
        for (int i = 0; i < engine.Items.Length; i++)
        {
            int index = i;
            var row = new DockPanel();
            var mark = new Border { Background = Brushes.Black, Width = 3, Height = 18,
                CornerRadius = new CornerRadius(1.5), Margin = new Thickness(0,0,8,0),
                Visibility = i == engine.Highlight ? Visibility.Visible : Visibility.Hidden };
            row.Children.Add(mark);
            var number = new TextBlock { Text = (i+1).ToString(), FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,5,0) };
            number.SetResourceReference(ForegroundProperty, "Sub");
            row.Children.Add(number);
            row.Children.Add(new TextBlock { Text = engine.Items[i], FontSize = 16,
                VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var b = new Button { Content = row, ToolTip = engine.Items[i], Padding = new Thickness(0,0,10,0),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0,0,i+1 < engine.Items.Length ? 9 : 2,0) };
            if (i == engine.Highlight) b.SetResourceReference(BackgroundProperty, "Active");
            b.Click += (_,_) => Send('1' + index);
            Choices.Children.Add(b);
        }
        Place();
    }

    void SizePanel(double limit)
    {
        // Let short items keep their natural size. Only trim the longest items if the row overflows.
        double left = limit - 75; // border, padding, divider and two page controls
        var buttons = Choices.Children.OfType<Button>().ToArray();
        // Restore full labels on resize. If several completions repeat a
        // long first item, abbreviate just that prefix in the display.
        var room = new Size(double.PositiveInfinity,30);
        double MeasureLabel(int i, string text)
        {
            var b = buttons[i];
            var row = (DockPanel)b.Content;
            var label = (TextBlock)row.Children[2];
            label.Text = text;
            b.MaxWidth = double.PositiveInfinity;
            row.InvalidateMeasure();
            row.Measure(room);
            return Math.Ceiling(row.DesiredSize.Width + b.Padding.Right + b.Margin.Right + 6);
        }
        var widths = buttons.Select((_,i) => MeasureLabel(i,engine.Items[i])).ToArray();
        if (buttons.Length>1 && widths.Sum()>left && engine.Items[0].Length>=4)
        {
            string prefix = engine.Items[0];
            for (int i=1; i<buttons.Length; i++)
                if (engine.Items[i].StartsWith(prefix,StringComparison.Ordinal))
                    widths[i] = MeasureLabel(i,"…" + engine.Items[i][prefix.Length..]);
        }
        int remaining = buttons.Length;
        foreach (var i in Enumerable.Range(0,buttons.Length).OrderBy(i=>i==0 ? 0 : widths[i]))
        {
            // Reserve a readable minimum for all remaining choices.
            double budget = i==0 ? left - (remaining-1)*71 : Math.Floor(left/remaining);
            double width = Math.Min(widths[i],budget);
            if (width < widths[i]) buttons[i].MaxWidth = Math.Max(1,width - buttons[i].Margin.Right);
            left -= width;
            remaining--;
        }
        Panel.MaxWidth = limit;
        Choices.InvalidateMeasure();
        Panel.InvalidateMeasure();
        Panel.Measure(new Size(limit,100));
    }

    Rect DrawSpelling()
    {
        int start = Editor.SelectionStart, end = start + engine.Preedit.Length;
        int cursor = start + engine.Cursor;
        PreviewText.UpdateLayout();
        PreviewText.ScrollToVerticalOffset(Editor.VerticalOffset);
        PreviewText.UpdateLayout();
        var caret = PreviewText.GetRectFromCharacterIndex(cursor);
        if (caret.IsEmpty) return Rect.Empty;
        if (caret.Bottom > Area.ActualHeight || caret.Top < 0)
        {
            PreviewText.ScrollToLine(PreviewText.GetLineIndexFromCharacterIndex(cursor));
            PreviewText.UpdateLayout();
            caret = PreviewText.GetRectFromCharacterIndex(cursor);
            if (caret.IsEmpty) return Rect.Empty;
        }
        Marks.Children.Clear();
        void Stroke(double x, double y, double width, double height)
        {
            var line = new Border { Width = Math.Max(1,width), Height = height };
            line.SetResourceReference(BackgroundProperty,"Ink");
            Canvas.SetLeft(line,x);
            Canvas.SetTop(line,y);
            Marks.Children.Add(line);
        }
        void Wave(double left, double right, double baseline)
        {
            var wave = new System.Windows.Shapes.Polyline
            {
                Stroke = dark ? new SolidColorBrush(Color.FromRgb(255,107,107)) : new SolidColorBrush(Color.FromRgb(215,35,44)),
                StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false, UseLayoutRounding = false
            };
            int steps = Math.Max(8,(int)Math.Round((right-left)/6)*8);
            for (int j=0;j<=steps;j++)
                wave.Points.Add(new Point(left+(right-left)*j/steps,baseline+1.15*Math.Sin(j*Math.PI/4)));
            Marks.Children.Add(wave);
        }
        for (int i = start; i < end;)
        {
            int line = PreviewText.GetLineIndexFromCharacterIndex(i);
            if (line < 0) break;
            int stop = Math.Min(end,PreviewText.GetCharacterIndexFromLineIndex(line) + PreviewText.GetLineLength(line));
            if (stop <= i) break;
            // Split the normal underline at each corrected syllable and line break.
            void Segment(int from, int to, bool corrected)
            {
                if (from >= to) return;
                var a = PreviewText.GetRectFromCharacterIndex(from);
                var b = PreviewText.GetRectFromCharacterIndex(to-1,true);
                if (a.IsEmpty || b.IsEmpty) return;
                if (corrected) Wave(a.Left,b.Right,a.Bottom-2);
                else Stroke(a.Left,a.Bottom-2,b.Right-a.Left,1);
            }
            int pos = i;
            foreach (var fix in engine.Corrections)
            {
                int left = Math.Max(i,start+fix.Start);
                int right = Math.Min(stop,start+fix.End);
                if (right <= left) continue;
                Segment(pos,left,false);
                Segment(left,right,true);
                pos = right;
            }
            Segment(pos,stop,false);
            i = stop;
        }
        Stroke(caret.Left,caret.Top+2,1.3,Math.Max(1,caret.Height-4));
        var first = PreviewText.GetRectFromCharacterIndex(start);
        // Keep the popup anchored at the start of the composition while typing.
        if (!first.IsEmpty && Math.Abs(first.Top-caret.Top) < 1) return first;
        return caret;
    }

    void Place()
    {
        if (Overlay.ActualWidth < 100) return;
        if (engine.Composing && Composition.Visibility == Visibility.Visible)
        {
            Rect anchor = DrawSpelling();
            if (anchor.IsEmpty || Panel.Visibility != Visibility.Visible) return;
            SizePanel(Overlay.ActualWidth - 16);
            var p = PreviewText.TranslatePoint(anchor.BottomLeft,Overlay);
            Canvas.SetLeft(Panel, Math.Clamp(p.X-7,8,Math.Max(8,Overlay.ActualWidth-Panel.DesiredSize.Width-8)));
            var y = p.Y + 2;
            if (y + Panel.DesiredSize.Height + 8 > Area.ActualHeight + Area.Margin.Top)
                y = p.Y - anchor.Height - Panel.DesiredSize.Height - 3;
            Canvas.SetTop(Panel, Math.Max(6,y));
            return;
        }
        Rect caret = Editor.GetRectFromCharacterIndex(Editor.CaretIndex);
        if (caret.IsEmpty) { Fallback.Visibility=Visibility.Collapsed; Ghost.Visibility=Visibility.Hidden; return; }
        if (Ghost.Text.Length > 0)
        {
            if (caret.Bottom<0 || caret.Top>Area.ActualHeight)
            {
                Fallback.Visibility=Visibility.Collapsed;
                Ghost.Visibility=Visibility.Hidden;
                return;
            }
            Canvas.SetLeft(Ghost,caret.Left + 1);
            Canvas.SetTop(Ghost,caret.Top);
            Ghost.Visibility = Visibility.Visible;
            Ghost.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var inline = Ghost.DesiredSize.Width <= Area.ActualWidth - caret.Left - 16 &&
                caret.Top >= -1 && caret.Bottom <= Area.ActualHeight + 1;
            Fallback.Visibility = inline ? Visibility.Collapsed : Visibility.Visible;
            if (!inline)
            {
                Ghost.Visibility = Visibility.Hidden;
                Suggestion.Text = Ghost.Text;
                Fallback.MaxWidth = Math.Min(512,Overlay.ActualWidth - 20);
                Fallback.Measure(new Size(Fallback.MaxWidth,Overlay.ActualHeight));
                var p = Editor.TranslatePoint(caret.BottomLeft,Overlay);
                Canvas.SetLeft(Fallback,Math.Round(Math.Clamp(p.X,8,Math.Max(8,Overlay.ActualWidth-Fallback.DesiredSize.Width-8))));
                var y = p.Y + 4;
                if (y + Fallback.DesiredSize.Height > Area.ActualHeight)
                    y = p.Y - caret.Height - Fallback.DesiredSize.Height - 4;
                Canvas.SetTop(Fallback, Math.Round(Math.Clamp(y, 8, Math.Max(8,Area.ActualHeight-Fallback.DesiredSize.Height))));
            }
        }
    }
    void Sample(object sender,RoutedEventArgs e)
    {
        Reset();
        if (!chinese) Switch(sender,e);
        Editor.Focus();
        foreach (char c in (string)((Button)sender).Content) Send(c);
    }
    void Switch(object sender,RoutedEventArgs e)
    {
        if (engine.Composing) Send(0xff0d);
        Reset();
        chinese = !chinese;
        Mode.Content = chinese ? "中" : "英";
        Empty.Text = chinese ? "在这里输入拼音…" : "在这里输入英文…";
        Tip.Text = Help;
        Editor.Focus();
    }
    bool NeedsCopy => engine.Composing || (Editor.Text.Length > 0 && !copied);
    void Copy(object sender,RoutedEventArgs e) => CopyAll(Clipboard.SetText);
    bool CopyAll(Action<string> write)
    {
        FinishComposition();
        Stop();
        if (engine.Composing || Editor.Text.Length == 0) return false;
        try
        {
            write(Editor.Text);
            copied = true;
            Tip.Text = "已复制全文";
            return true;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            Tip.Text = "剪贴板被占用，请稍后重试。";
            return false;
        }
    }
    void ClearText(object sender,RoutedEventArgs e)
    {
        bool hadText = engine.Composing || Editor.Text.Length > 0;
        FinishComposition();
        Editor.Clear();
        Stop();
        Editor.Focus();
        if (hadText && Editor.CanUndo) Tip.Text = "已清空，按 Ctrl + Z 可恢复";
    }
    void ToggleTheme(object sender,RoutedEventArgs e)
    {
        dark = !dark;
        Theme.Content = dark ? "\uE706" : "\uE708";
        string[] keys = ["Page","Ink","Paper","Sub","Rule","Hover","Tray","Active"];
        byte[] colors = dark ? [24,248,35,208,70,83,47,96] : [246,25,255,100,223,234,249,237];
        for (int i=0;i<keys.Length;i++)
            Resources[keys[i]] = new SolidColorBrush(Color.FromRgb(colors[i],colors[i],colors[i]));
        if (!engine.Composing) Editor.CaretBrush = (Brush)Resources["Ink"];
        else Place();
    }

    void Stop(bool cancelPending = true)
    {
        if (cancelPending)
        {
            pending?.Abort();
            pending = null;
        }
        Ghost.Text = "";
        Fallback.Visibility = Visibility.Collapsed;
        Suggestion.Text = "";
        Tip.Text = Help;
    }
    void ScheduleVerse()
    {
        // TextBox may report SelectionChanged after TextChanged. Defer until the edit is complete.
        pending?.Abort();
        pending = null;
        if (!IsActive || !Editor.IsKeyboardFocused || Editor.Text.Length == 0) return;
        pending = Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => {
            pending = null;
            if (IsActive && Editor.IsKeyboardFocused && !engine.Composing &&
                Editor.SelectionLength == 0 && Editor.CaretIndex == Editor.Text.Length)
                ShowVerse(Poetry.Verse(Editor.Text));
        }));
    }
    bool ShowVerse(string verse)
    {
        if (verse.Length == 0) return false;
        Ghost.Text = verse;
        Place();
        Tip.Text = "诗词接句  ·  本地     Tab 接受     Esc 忽略";
        return true;
    }
    internal void UseSettings() => engine.SetTraditional(TraditionalEnabled);

    void Guide(object sender, RoutedEventArgs e) => OpenSettings();

    internal void OpenSettings()
    {
        if (Settings.FocusExisting()) return;
        FinishComposition();
        Stop();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Settings.Edit(this);
        UseSettings();
        Editor.Focus();
    }
}
