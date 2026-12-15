using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Lumi : Window
{
    static Brush Ink = new SolidColorBrush(Color.FromRgb(60, 42, 77));
    TextBlock note = new TextBlock
    {
        TextAlignment = TextAlignment.Center,
        FontSize = 13,
        Foreground = Ink,
        TextWrapping = TextWrapping.Wrap
    };
    Border cloud;
    Image fairy;
    TranslateTransform fly = new TranslateTransform();
    RotateTransform tilt = new RotateTransform();
    Random random = new Random();
    int tick;
    bool busy, auto;
    string last = "点下方「查额度」开始查询";
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetDoubleClickTime();
    readonly DispatcherTimer tap = new DispatcherTimer();
    readonly TranslateTransform move = new TranslateTransform(), sparkPath = new TranslateTransform();
    readonly ScaleTransform stretch = new ScaleTransform();
    readonly TextBlock spark = new TextBlock
    {
        IsHitTestVisible = false,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Opacity = 0,
        FontFamily = new FontFamily("Segoe UI Symbol")
    };
    readonly string[] signs =
    {
        "✦",
        "♥",
        "♫",
        "♪",
        "✦",
        "z",
        "♫"
    };
    int rest = -1;
    int Pick(int old, int count)
    {
        return old < 0 ? random.Next(count) : (old + 1 + random.Next(count - 1)) % count;
    }

    void Track(Animatable target, DependencyProperty prop, int ms, params double[] values)
    {
        var keys = new DoubleAnimationUsingKeyFrames
        {
            FillBehavior = FillBehavior.Stop
        };
        for (int i = 0; i < values.Length; i++)
        {
            var time = TimeSpan.FromMilliseconds(ms * i / (values.Length - 1.0));
            keys.KeyFrames.Add(new SplineDoubleKeyFrame(values[i], KeyTime.FromTimeSpan(time), new KeySpline(.32, 0, .5, 1)));
        }

        target.BeginAnimation(prop, keys);
    }

    readonly BitmapSource[] frames = new BitmapSource[24];
    readonly int[] steps =
    {
        10,
        11,
        6,
        9,
        7,
        8
    };
    readonly DispatcherTimer blink = new DispatcherTimer(), motion = new DispatcherTimer();
    readonly Stopwatch watch = new Stopwatch();
    int poseId = -1;
    double origin, distance;
    bool eyes;
    void LoadSheet(string name, int offset)
    {
        var atlas = new BitmapImage();
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            atlas.BeginInit();
            atlas.CacheOption = BitmapCacheOption.OnLoad;
            atlas.StreamSource = stream;
            atlas.EndInit();
        }

        atlas.Freeze();
        int n = atlas.PixelWidth / 3;
        for (int j = 0; j < 6; j++)
        {
            var cell = new CroppedBitmap(atlas, new Int32Rect(j % 3 * n, j / 3 * n, n, n));
            cell.Freeze();
            frames[offset + j] = cell;
        }
    }

    void StopPose()
    {
        generation++;
        mode = Mode.Rest;
        poseId = -1;
        motion.Stop();
        fairy.Source = frames[0];
        stretch.ScaleX = 1;
        tilt.BeginAnimation(RotateTransform.AngleProperty, null);
        move.BeginAnimation(TranslateTransform.XProperty, null);
        move.BeginAnimation(TranslateTransform.YProperty, null);
        stretch.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        spark.BeginAnimation(OpacityProperty, null);
    }

    void InitPoses()
    {
        blink.Interval = TimeSpan.FromSeconds(2.3);
        blink.Tick += (s, e) =>
        {
            eyes = !eyes;
            if (mode == Mode.Rest)
                fairy.Source = frames[eyes ? 1 : 0];
            blink.Interval = TimeSpan.FromMilliseconds(eyes ? 145 : random.Next(2600, 6001));
        };
        blink.Start();
        motion.Interval = TimeSpan.FromMilliseconds(25);
        motion.Tick += (s, e) =>
        {
            double t = watch.Elapsed.TotalMilliseconds;
            if (poseId == 8)
            {
                double p = Math.Min(1, t / 2180);
                Left = origin + p * distance;
                fairy.Source = frames[p == 1 ? 10 : steps[(int)(p * 18) % 6]];
                if (t >= 2400)
                    StopPose();
            }
            else if (poseId == 7)
            {
                double f = t / 3550;
                fairy.Source = frames[(f > .19 && f < .48) || (f > .56 && f < .83) ? 5 : 2];
                if (f >= 1)
                    StopPose();
            }
            else
            {
                double f = t / (poseId == 5 ? 4200 : 1050);
                fairy.Source = frames[f > .12 && f < .87 ? 1 : 0];
                if (f >= 1)
                    StopPose();
            }
        };
        Closed += (s, e) =>
        {
            blink.Stop();
            motion.Stop();
        };
    }

    void Special(int k)
    {
        poseId = k;
        watch.Restart();
        motion.Start();
        if (k == 8)
        {
            var r = SystemParameters.WorkArea;
            origin = Left;
            double right = Math.Max(0, r.Right - Left - Width), left = Math.Max(0, Left - r.Left);
            distance = right > left ? Math.Min(right, 165) : -Math.Min(left, 165);
            stretch.ScaleX = distance < 0 ? -1 : 1;
            Track(move, TranslateTransform.YProperty, 2400, 0, -3, 0, -3, 0, -3, 0, -3, 0, -3, 0, -3, 0);
        }
        else if (k == 7)
        {
            Track(tilt, RotateTransform.AngleProperty, 3550, 0, -2, -1, -2, 0);
            Track(move, TranslateTransform.YProperty, 3550, 0, 2, -2, 1, -2, 0);
        }
    }

    async void Login()
    {
        if (busy)
            return;
        string cli = Quota.Find();
        if (cli == null)
        {
            Say("请先安装 Codex CLI，再点关联 ChatGPT", 6000);
            return;
        }

        busy = true;
        try
        {
            Say("请在官方登录窗口选择 ChatGPT，完成后自动查询", 14000);
            using (var p = Process.Start(new ProcessStartInfo(cli, "login") { UseShellExecute = true, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) }))
            {
                if (p == null || !await Task.Run(() => p.WaitForExit(180000)) || p.ExitCode != 0)
                {
                    Say("登录未确认，完成后可双击查询", 6000);
                    return;
                }
            }
        }
        catch
        {
            Say("请在终端运行 codex login，再双击查询", 6000);
            return;
        }
        finally
        {
            busy = false;
        }

        Query();
    }

    async void Finish(int id, int ms)
    {
        await Task.Delay(ms);
        if (id == generation)
            StopPose();
    }

    void Play(int k)
    {
        StopPose();
        mode = Mode.Act;
        if (k == 1 || k == 5 || k >= 7)
            Special(k);
        else
            Finish(generation, k >= 4 ? 2600 : 1050);
        if (k >= 7)
            return;
        int ms = k == 5 ? 4200 : k >= 4 ? 2600 : 1050;
        double w = fairy.Width, h = w * .065;
        double[][] angles =
        {
            new double[]
            {
                0,
                -7,
                7,
                -3,
                0
            },
            new double[]
            {
                0,
                -11,
                -7,
                -10,
                0
            },
            new double[]
            {
                0,
                6,
                0,
                -6,
                0
            },
            new double[]
            {
                0,
                -11,
                10,
                -6,
                0
            },
            new double[]
            {
                0,
                8,
                -9,
                7,
                0
            },
            new double[]
            {
                0,
                7,
                9,
                10,
                0
            },
            new double[]
            {
                0,
                7,
                -7,
                7,
                -7,
                0
            }
        };
        Track(tilt, RotateTransform.AngleProperty, ms, angles[k]);
        double side = k == 4 || k == 6 ? w * .055 : 0;
        Track(move, TranslateTransform.XProperty, ms, 0, side, -side, side, 0);
        double rise = k == 5 ? 4 : k == 1 ? 2 : -h;
        Track(move, TranslateTransform.YProperty, ms, 0, rise, k == 2 ? 0 : rise * .75, rise * .7, 0);
        Track(stretch, ScaleTransform.ScaleYProperty, ms, 1, k == 5 ? .98 : 1.035, k == 2 ? .96 : 1, 1.02, 1);
        spark.Text = signs[k];
        spark.FontSize = w * .16;
        spark.Foreground = k == 1 ? Brushes.HotPink : k == 5 ? Brushes.MediumPurple : Brushes.Goldenrod;
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms * .5))
        {
            AutoReverse = true,
            FillBehavior = FillBehavior.Stop
        };
        spark.BeginAnimation(OpacityProperty, fade);
        double edge = .39 * w;
        Track(sparkPath, TranslateTransform.XProperty, ms, edge, k == 4 ? -edge : edge * .82, edge);
        Track(sparkPath, TranslateTransform.YProperty, ms, 0, -.34 * w, -.47 * w);
    }

    [STAThread]
    static void Main()
    {
        new Application().Run(new Lumi());
    }

    Border Chip(string label, Action action)
    {
        var b = new Border
        {
            Background = Ink,
            CornerRadius = new CornerRadius(20),
            Margin = new Thickness(2),
            Padding = new Thickness(12, 7, 12, 7),
            Cursor = Cursors.Hand,
            Child = new TextBlock
            {
                Text = label,
                Foreground = Brushes.White,
                FontSize = 14
            }
        };
        b.MouseLeftButtonUp += (s, e) => action();
        b.MouseEnter += (s, e) => b.Opacity = .8;
        b.MouseLeave += (s, e) => b.Opacity = 1;
        return b;
    }

    readonly ProgressBar meter = new ProgressBar
    {
        Height = 5,
        Width = 252,
        Foreground = Brushes.MediumPurple,
        Background = Brushes.Lavender,
        Visibility = Visibility.Collapsed
    };
    readonly ScrollViewer scroll = new ScrollViewer
    {
        MaxHeight = 82,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };
    void Card()
    {
        Say(last + "\n" + Chat.Status, 15000);
        var p = System.Text.RegularExpressions.Regex.Match(last, @"剩余 (\d+(?:[.,]\d+)?)%");
        double n;
        if (p.Success && double.TryParse(p.Groups[1].Value, out n))
        {
            meter.Value = n;
            meter.Visibility = Visibility.Visible;
            meter.ToolTip = "首个周期剩余 " + n + "%";
        }
    }

    async void Say(string s, int ms = 3500)
    {
        int id = ++tick;
        meter.Visibility = Visibility.Collapsed;
        scroll.ScrollToTop();
        note.Text = s;
        cloud.Visibility = Visibility.Visible;
        await Task.Delay(ms);
        if (id == tick)
            cloud.Visibility = Visibility.Hidden;
    }

    async void Query()
    {
        if (busy)
            return;
        Wake();
        busy = true;
        Say("正在查询 Codex…", 16500);
        try
        {
            last = await Task.Run(() => Quota.Run());
            if (last.Contains("%"))
                last += "\nCodex  ·  " + DateTime.Now.ToString("HH:mm") + " 更新";
        }
        catch
        {
            last = "读取失败 · 请检查 CLI 登录或打开官网";
        }
        finally
        {
            busy = false;
        }

        Card();
    }

    void Web()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://chatgpt.com/codex/settings/usage") { UseShellExecute = true });
        }
        catch
        {
            Say("请打开 ChatGPT → 设置 → 用量");
        }
    }

    void Add(string text, Action f)
    {
        var m = new MenuItem
        {
            Header = text
        };
        m.Click += (s, e) => f();
        ContextMenu.Items.Add(m);
    }

    void SizePet(double n)
    {
        StopPose();
        fairy.Width = n;
        fairy.Height = n;
        ring.Height = Math.Max(270, n + 62);
        Height = ring.Height + 178;
        ArrangeRing();
        Clamp();
    }

    void Clamp()
    {
        var r = SystemParameters.WorkArea;
        Left = Math.Max(r.Left, Math.Min(Left, r.Right - Width));
        Top = Math.Max(r.Top, Math.Min(Top, r.Bottom - Height));
    }

    Lumi()
    {
        Title = "露米桌宠";
        AllowsTransparency = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        Background = null;
        Width = 370;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        var panel = new StackPanel();
        Content = panel;
        scroll.Content = note;
        var info = new StackPanel();
        info.Children.Add(scroll);
        info.Children.Add(meter);
        cloud = new Border
        {
            CornerRadius = new CornerRadius(17),
            Background = new SolidColorBrush(Color.FromArgb(249, 255, 249, 242)),
            BorderBrush = Ink,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 8, 10, 8),
            Child = info,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var head = new Grid
        {
            Height = 112
        };
        head.Children.Add(cloud);
        panel.Children.Add(head);
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        row.Children.Add(Chip("✦ 查额度", Query));
        row.Children.Add(Chip("官方用量 ↗", Web));
        row.Children.Add(Chip("•••", () => ContextMenu.IsOpen = true));
        var bar = new Grid
        {
            Height = 39
        };
        bar.Children.Add(row);
        bar.Children.Add(editor);
        panel.Children.Add(bar);
        editor.IsVisibleChanged += (s, e) => row.Visibility = editor.IsVisible ? Visibility.Hidden : Visibility.Visible;
        var footer = new Grid
        {
            Height = 27
        };
        footer.Children.Add(timerLabel);
        panel.Children.Add(footer);
        LoadSheet("poses.png", 0);
        LoadSheet("walk.png", 6);
        LoadSheet("moods.png", 12);
        LoadSheet("details.png", 18);
        Overrides();
        var transforms = new TransformGroup();
        transforms.Children.Add(stretch);
        transforms.Children.Add(tilt);
        transforms.Children.Add(gaze);
        transforms.Children.Add(move);
        transforms.Children.Add(fly);
        fairy = new Image
        {
            Source = frames[0],
            Cursor = Cursors.Hand,
            RenderTransform = transforms,
            RenderTransformOrigin = new Point(.5, .6),
            Margin = new Thickness(0, 12, 0, 0)
        };
        var stage = new Grid
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand
        };
        spark.RenderTransform = sparkPath;
        stage.Children.Add(fairy);
        stage.Children.Add(spark);
        var area = new Grid();
        area.Children.Add(stage);
        area.Children.Add(ring);
        panel.Children.Add(area);
        InitPoses();
        BindPet(stage);
        fly.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -7, TimeSpan.FromSeconds(1.6)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        ContextMenu = new ContextMenu();
        SetupTools();
        Add("喝口水", () =>
        {
            Play(7);
            Schedule();
        });
        Add("散散步", () =>
        {
            Play(8);
            Schedule();
        });
        Add("关联 ChatGPT · 官方 CLI 登录", Login);
        Add("上次查询", Card);
        Add("每 10 分钟查询 · 开 / 关", () =>
        {
            auto = !auto;
            if (auto)
                Query();
            else
                Say("自动查询已关闭");
        });
        Add("迷你", () => SizePet(135));
        Add("标准", () => SizePet(215));
        Add("放大", () => SizePet(295));
        Add("回到右下角", () =>
        {
            StopPose();
            Left = SystemParameters.WorkArea.Right - Width - 12;
            Top = SystemParameters.WorkArea.Bottom - Height - 10;
            Clamp();
        });
        Add("退出露米", Close);
        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(10)
        };
        timer.Tick += (s, e) =>
        {
            if (auto && mode != Mode.Sleep && !chatting && !editor.IsVisible)
                Query();
        };
        timer.Start();
        Closed += (s, e) => timer.Stop();
        Left = SystemParameters.WorkArea.Right - 390;
        Top = SystemParameters.WorkArea.Bottom - 470;
        SizePet(215);
        Say("单击互动，双击查额度，右键点我退出 ♡", 6000);
    }
}
