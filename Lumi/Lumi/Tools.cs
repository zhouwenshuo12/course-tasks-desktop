using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

partial class Lumi
{
    readonly Canvas ring = new Canvas
    {
        Visibility = Visibility.Hidden
    };
    readonly StackPanel editor = new StackPanel
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
        Visibility = Visibility.Collapsed
    };
    readonly TextBox input = new TextBox
    {
        Width = 220,
        MaxLength = 800,
        VerticalContentAlignment = VerticalAlignment.Center,
        Padding = new Thickness(8, 2, 8, 2)
    };
    readonly DispatcherTimer dismiss = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(9)
    };
    readonly DispatcherTimer clock = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(1)
    };
    readonly TextBlock countdown = new TextBlock
    {
        Foreground = Brushes.White,
        FontSize = 12,
        HorizontalAlignment = HorizontalAlignment.Center
    };
    readonly Border timerLabel = new Border
    {
        Background = Ink,
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(8, 3, 8, 3),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Hidden
    };
    bool chatting, sound = true;
    DateTime? focus;
    DateTime quiet = DateTime.MinValue;
    int hour = DateTime.Now.Hour, checks;
    void Dismiss()
    {
        ring.Visibility = Visibility.Hidden;
        editor.Visibility = Visibility.Collapsed;
        dismiss.Stop();
    }

    void ToggleRing()
    {
        bool show = !ring.IsVisible;
        Dismiss();
        if (!show)
            return;
        ring.Visibility = Visibility.Visible;
        dismiss.Start();
    }

    void ArrangeRing()
    {
        double radius = Math.Min(151, ring.Height / 2 - 26);
        for (int j = 0; j < ring.Children.Count; j++)
        {
            double a = j * 2 * Math.PI / ring.Children.Count - Math.PI / 2;
            Canvas.SetLeft(ring.Children[j], Width / 2 + radius * Math.Cos(a) - 25);
            Canvas.SetTop(ring.Children[j], ring.Height / 2 + radius * Math.Sin(a) - 25);
        }
    }

    void Orb(string label, Action f)
    {
        var b = Chip(label, () =>
        {
            Dismiss();
            Wake();
            f();
        });
        b.Width = b.Height = 50;
        b.Padding = b.Margin = new Thickness(0);
        b.CornerRadius = new CornerRadius(25);
        b.BorderThickness = new Thickness(2);
        b.BorderBrush = Brushes.Lavender;
        b.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        b.Child.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        ring.Children.Add(b);
    }

    async void Feed()
    {
        Express("cookie", "哼，我只吃一小口哦。", 2700);
        int id = generation;
        await System.Threading.Tasks.Task.Delay(880);
        if (id == generation)
        {
            fairy.Source = frames[STATE_IMAGES["chew"]];
            Say("唔……还有一块吗？", 2300);
        }
    }

    void SetupTools()
    {
        dismiss.Tick += (s, e) => Dismiss();
        Orb("摸头", () => Express("happy", "再摸一下嘛。"));
        Orb("喂食", Feed);
        Orb("喝水", () =>
        {
            Play(7);
            Say("要一起喝水吗？");
        });
        Orb("散步", () => Play(8));
        Orb("对话", () =>
        {
            editor.Visibility = Visibility.Visible;
            input.Focus();
            Say("按回车发送给 OpenAI，API 单独计费。Esc 取消。", 6500);
        });
        Orb("专注", FocusTimer);
        Orb("小睡", () => Express("sleep", "Zzz …", 86400000));
        Orb("收起", () => WindowState = WindowState.Minimized);
        Orb("设置", () => ContextMenu.IsOpen = true);
        editor.Children.Add(input);
        editor.Children.Add(Chip("发送", Send));
        editor.Children.Add(Chip("×", Dismiss));
        input.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Send();
            }
            else if (e.Key == Key.Escape)
                Dismiss();
        };
        timerLabel.Child = countdown;
        timerLabel.Cursor = Cursors.Hand;
        timerLabel.MouseLeftButtonUp += (s, e) => FocusTimer();
        Add("置顶 · 开 / 关", () =>
        {
            Topmost = !Topmost;
            Say(Topmost ? "已置顶" : "已取消置顶");
        });
        Add("登录 Windows 时启动 · 开 / 关", Startup);
        Add("透明度 · 100% / 80% / 60%", () => Opacity = Opacity > .9 ? .8 : Opacity > .7 ? .6 : 1);
        Add("提示音 · 开 / 关", () =>
        {
            sound = !sound;
            Say(sound ? "已开启提醒音" : "已静音");
        });
        Add("番茄钟 · 开始 / 取消", FocusTimer);
        Add("最小化到任务栏", () => WindowState = WindowState.Minimized);
        ContextMenu.Opened += (s, e) =>
        {
            Dismiss();
            Wake();
            StopPose();
        };
        clock.Tick += (s, e) => TickClock();
        clock.Start();
        Closed += (s, e) =>
        {
            clock.Stop();
            dismiss.Stop();
        };
    }

    async void Send()
    {
        string text = input.Text.Trim();
        if (chatting || text.Length == 0)
            return;
        Wake();
        Dismiss();
        chatting = true;
        Say("让我想想……", 46000);
        try
        {
            string answer = await Chat.Ask(text);
            Say(answer, 20000);
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENAI_API_KEY")))
                input.Clear();
        }
        catch
        {
            Say("这次没连上，检查网络后再试。", 5500);
        }
        finally
        {
            chatting = false;
        }
    }

    void Startup()
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                const string name = "LumiFairyPet";
                if (k.GetValue(name) == null)
                {
                    k.SetValue(name, "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                    Say("已开启登录自启");
                }
                else
                {
                    k.DeleteValue(name);
                    Say("已关闭登录自启");
                }
            }
        }
        catch
        {
            Say("系统没有允许更改自启设置。");
        }
    }

    void FocusTimer()
    {
        if (focus.HasValue)
        {
            focus = null;
            timerLabel.Visibility = Visibility.Hidden;
            Say("已取消专注。");
            return;
        }

        focus = DateTime.UtcNow.AddMinutes(25);
        timerLabel.Visibility = Visibility.Visible;
        countdown.Text = "专注 25:00 ×";
        Say("25 分钟，我来帮你看时间！");
    }

    void Alert(string s)
    {
        Say(s, 9000);
        if (sound)
            System.Media.SystemSounds.Asterisk.Play();
    }

    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint length, load;
        public ulong physical, available, page, freePage, virtualSize, freeVirtual, extended;
    }

    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MemoryStatus value);
    ulong prevIdle, prevTotal;
    void TickClock()
    {
        DateTime now = DateTime.Now;
        if (focus.HasValue)
        {
            var left = focus.Value - DateTime.UtcNow;
            if (left.TotalSeconds <= 0)
            {
                focus = null;
                timerLabel.Visibility = Visibility.Hidden;
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
                Wake();
                Alert("时间到！站起来伸伸腰吧。");
                return;
            }

            countdown.Text = "专注 " + left.ToString(@"mm\:ss") + " ×";
        }

        if (hour != now.Hour)
        {
            hour = now.Hour;
            if (mode != Mode.Sleep && !chatting && !busy && now.Minute == 0)
            {
                Alert(hour + " 点啦。" + (hour >= 6 && hour <= 9 ? "早安，今天也要好好吃早餐。" : hour == 12 ? "去吃午饭，休息一下。" : hour >= 23 || hour < 5 ? "别熬夜啦，我陪你明天继续。" : "看看远处，放松眼睛吧。"));
                return;
            }
        }

        if (++checks % 15 != 0)
            return;
        ulong i, k, u;
        bool hot = false;
        if (GetSystemTimes(out i, out k, out u))
        {
            ulong total = k + u;
            hot = prevTotal > 0 && total > prevTotal && (i - prevIdle) < .1 * (total - prevTotal);
            prevIdle = i;
            prevTotal = total;
        }

        if (now < quiet || mode != Mode.Rest || busy || chatting || ring.IsVisible || editor.IsVisible || cloud.IsVisible)
            return;
        var mem = new MemoryStatus
        {
            length = (uint)Marshal.SizeOf(typeof(MemoryStatus))
        };
        var battery = Forms.SystemInformation.PowerStatus;
        string warning = battery.PowerLineStatus == Forms.PowerLineStatus.Offline && battery.BatteryLifePercent <= .2f ? "电量不足 20% 啦，快接上电源。" : GlobalMemoryStatusEx(ref mem) && mem.load >= 90 ? "内存快满啦，关几个不用的窗口吧。" : hot ? "CPU 忙得发烫啦，让它歇一会儿吧。" : null;
        if (warning != null)
        {
            quiet = now.AddMinutes(20);
            Express("yawn", warning, 7500);
        }
    }
}
