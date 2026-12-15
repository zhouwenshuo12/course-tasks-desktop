using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.IO;

partial class Lumi
{
    // Map pose names to embedded 3x2 sprite cells. Individual PNGs next to the EXE override each entry.
    readonly Dictionary<string, int> STATE_IMAGES = new Dictionary<string, int>
    {
        {
            "idle",
            0
        },
        {
            "blink",
            1
        },
        {
            "cup",
            2
        },
        {
            "sip",
            5
        },
        {
            "stride",
            6
        },
        {
            "stand",
            7
        },
        {
            "step",
            8
        },
        {
            "heel",
            9
        },
        {
            "pause",
            10
        },
        {
            "knee",
            11
        },
        {
            "drag",
            12
        },
        {
            "horn",
            13
        },
        {
            "happy",
            14
        },
        {
            "yawn",
            15
        },
        {
            "stretch",
            16
        },
        {
            "sleep",
            17
        },
        {
            "left",
            18
        },
        {
            "right",
            19
        },
        {
            "cookie",
            20
        },
        {
            "chew",
            21
        },
        {
            "tail",
            22
        },
        {
            "wink",
            23
        }
    };
    void Overrides()
    {
        foreach (var pair in STATE_IMAGES)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sprites", pair.Key + ".png");
            if (!File.Exists(path))
                continue;
            try
            {
                var img = new BitmapImage();
                using (var file = File.OpenRead(path))
                {
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = file;
                    img.EndInit();
                }

                img.Freeze();
                frames[pair.Value] = img;
            }
            catch (IOException)
            {
            }
            catch (NotSupportedException)
            {
            }
            catch (FileFormatException)
            {
            }
        }
    }

    enum Mode
    {
        Rest,
        Act,
        Drag,
        Sleep
    }

    Mode mode;
    DateTime touched = DateTime.UtcNow, nextIdle;
    readonly RotateTransform gaze = new RotateTransform();
    readonly DispatcherTimer pulse = new DispatcherTimer
    {
        Interval = TimeSpan.FromMilliseconds(60)
    };
    [StructLayout(LayoutKind.Sequential)]
    struct CursorXY
    {
        public int x, y;
    }

    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out CursorXY p);
    CursorXY lastCursor;
    int generation;
    bool holding;
    string zone;
    void Schedule()
    {
        touched = DateTime.UtcNow;
        nextIdle = touched.AddSeconds(30 + random.Next(1, 7));
    }

    void Wake()
    {
        Schedule();
        if (mode == Mode.Sleep)
        {
            StopPose();
            ++tick;
            cloud.Visibility = Visibility.Hidden;
        }
    }

    async void Express(string key, string words, int duration = 2400)
    {
        StopPose();
        mode = key == "sleep" ? Mode.Sleep : key == "drag" ? Mode.Drag : Mode.Act;
        int ticket = generation;
        fairy.Source = frames[STATE_IMAGES[key]];
        if (words != null)
            Say(words, duration);
        if (mode != Mode.Act)
            return;
        Track(tilt, RotateTransform.AngleProperty, duration, 0, key == "horn" ? -8 : 3, 0, -2, 0);
        await System.Threading.Tasks.Task.Delay(duration);
        if (ticket == generation)
            StopPose();
    }

    void Observe()
    {
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;
        CursorXY pos;
        if (GetCursorPos(out pos))
        {
            bool moved = pos.x != lastCursor.x || pos.y != lastCursor.y;
            lastCursor = pos;
            if (moved && mode == Mode.Sleep)
                Wake();
            var local = PointFromScreen(new Point(pos.x, pos.y));
            double target = mode == Mode.Rest ? Math.Max(-4, Math.Min(4, (local.X - Width / 2) / 95)) : 0;
            gaze.Angle += (target - gaze.Angle) * .17;
            gaze.CenterY = -fairy.Height * .21;
            if (mode == Mode.Rest && !eyes)
            {
                int look = gaze.Angle < -1.3 ? 18 : gaze.Angle > 1.3 ? 19 : 0;
                if (fairy.Source != frames[look])
                    fairy.Source = frames[look];
            }

            if (moved && IsMouseOver)
                Schedule();
        }

        if (holding || mode != Mode.Rest || busy || chatting || ring.IsVisible || editor.IsVisible || ContextMenu.IsOpen || tap.IsEnabled)
            return;
        DateTime now = DateTime.UtcNow;
        if ((now - touched).TotalSeconds >= 180)
        {
            Express("sleep", "Zzz … 小声一点呀。", 86400000);
            return;
        }

        if (now < nextIdle)
            return;
        nextIdle = now.AddSeconds(random.Next(18, 32));
        rest = Pick(rest, 7);
        switch (rest)
        {
            case 0:
                Express("horn", "龙角今天也要擦得亮亮的。");
                break;
            case 1:
                Express("yawn", "哈啊……才没有困呢。", 3200);
                break;
            case 2:
                Express("stretch", "伸个懒腰，翅膀也放松一下！");
                break;
            case 3:
                LookAround();
                break;
            case 6:
                Express("tail", "把尾巴梳得蓬松一点。", 3300);
                break;
            case 4:
                Play(7);
                Say("咕嘟……也给你留了一杯。");
                break;
            case 5:
                Play(8);
                Say("我去旁边巡视一下。");
                break;
        }
    }

    async void LookAround()
    {
        Express("left", "咦，刚才那颗星星去哪了？", 3000);
        int id = generation;
        await System.Threading.Tasks.Task.Delay(1300);
        if (id == generation)
            fairy.Source = frames[19];
    }

    void Pet()
    {
        Wake();
        if (zone == "horn")
            Express("horn", "龙角很敏感的，只许摸一下！");
        else if (zone == "head")
            Express("happy", "唔……再摸一下也可以。");
        else if (zone == "tail")
            Express("tail", "尾巴要留给我当枕头呀。");
        else
        {
            Play(2);
            Say("我在呢，今天想一起做什么？");
        }

        ToggleRing();
    }

    void BindPet(Grid stage)
    {
        tap.Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime());
        tap.Tick += (s, e) =>
        {
            tap.Stop();
            Pet();
        };
        Point down = new Point();
        bool second = false;
        stage.MouseLeftButtonDown += (s, e) =>
        {
            var at = e.GetPosition(stage);
            double x = at.X / stage.ActualWidth, y = at.Y / stage.ActualHeight;
            zone = mode == Mode.Sleep && y > .58 ? "tail" : y < .24 && Math.Abs(x - .5) > .055 ? "horn" : y < .46 ? "head" : y > .69 && Math.Abs(x - .5) > .19 ? "tail" : "body";
            Wake();
            StopPose();
            second = tap.IsEnabled;
            tap.Stop();
            down = e.GetPosition(this);
            holding = stage.CaptureMouse();
            fairy.Opacity = holding ? .88 : 1;
        };
        stage.LostMouseCapture += (s, e) =>
        {
            holding = false;
            fairy.Opacity = 1;
            Schedule();
        };
        stage.MouseMove += (s, e) =>
        {
            if (!holding || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - down).Length <= 5)
                return;
            stage.ReleaseMouseCapture();
            Dismiss();
            Express("drag", "呜哇，轻一点！", 1800);
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                Clamp();
                StopPose();
                Schedule();
                Track(move, TranslateTransform.YProperty, 520, -9, 4, -3, 1, 0);
                Track(stretch, ScaleTransform.ScaleYProperty, 520, 1.04, .93, 1.03, .99, 1);
            }
        };
        stage.MouseLeftButtonUp += (s, e) =>
        {
            if (!holding)
                return;
            stage.ReleaseMouseCapture();
            if (second)
            {
                Dismiss();
                Express("wink", null, 1300);
                Query();
            }
            else
                tap.Start();
        };
        stage.PreviewMouseRightButtonUp += (s, e) =>
        {
            e.Handled = true;
            Close();
        };
        PreviewMouseRightButtonDown += (s, e) =>
        {
            tap.Stop();
            Wake();
            Dismiss();
            StopPose();
        };
        pulse.Tick += (s, e) => Observe();
        pulse.Start();
        Schedule();
        Closed += (s, e) =>
        {
            pulse.Stop();
            tap.Stop();
        };
    }
}
