using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

public class Period
{
    public double? usedPercent { get; set; }
    public int? windowDurationMins { get; set; }
    public long? resetsAt { get; set; }

    public string Describe(string name)
    {
        if (!usedPercent.HasValue || !(usedPercent >= 0 && usedPercent <= 100))
            return "";
        int n = windowDurationMins ?? 0;
        string title = n == 10080 ? "每周" : n <= 0 ? name : n % 1440 == 0 ? n / 1440 + " 天" : n % 60 == 0 ? n / 60 + " 小时" : n + " 分钟";
        return title + "剩余 " + (100 - usedPercent.Value).ToString("0.#") + "%" + (resetsAt > 0 ? "  ·  " + DateTimeOffset.FromUnixTimeSeconds(resetsAt.Value).ToLocalTime().ToString("MM/dd HH:mm") + " 重置" : "");
    }
}

public class Limits
{
    public Period primary { get; set; }
    public Period secondary { get; set; }
}

public class Buckets
{
    public Limits codex { get; set; }
}

public class Result
{
    public Limits rateLimits { get; set; }
    public Buckets rateLimitsByLimitId { get; set; }
}

public class Reply
{
    public int? id { get; set; }
    public Result result { get; set; }
    public object error { get; set; }
}

public static class Quota
{
    public static string Format(Result r)
    {
        var b = r?.rateLimitsByLimitId?.codex ?? r?.rateLimits;
        string s = ((b?.primary?.Describe("主额度") ?? "") + "\n" + (b?.secondary?.Describe("次额度") ?? "")).Trim();
        return s == "" ? "暂无可用数据 · 请查官方用量页" : s;
    }

    public static string Find()
    {
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try
            {
                string root = dir.Trim().Trim('"');
                if (!Path.IsPathRooted(root))
                    continue;
                string path = Path.Combine(root, "codex.exe");
                if (File.Exists(path))
                    return path;
                if (File.Exists(Path.Combine(root, "codex.cmd")))
                {
                    string npm = Path.Combine(root, "node_modules", "@openai", "codex");
                    foreach (var arch in new[]
                    {
                        "x86_64",
                        "aarch64"
                    }

                    )
                    {
                        string tail = Path.Combine("vendor", arch + "-pc-windows-msvc", "codex", "codex.exe");
                        foreach (string f in new[]
                        {
                            Path.Combine(npm, tail),
                            Path.Combine(npm, "node_modules", "@openai", "codex-win32-" + (arch == "x86_64" ? "x64" : "arm64"), tail),
                            Path.Combine(root, "node_modules", "@openai", "codex-win32-" + (arch == "x86_64" ? "x64" : "arm64"), tail)
                        }

                        )
                            if (File.Exists(f))
                                return f;
                    }
                }
            }
            catch (ArgumentException)
            {
            }
        }

        return null;
    }

    public static Reply Parse(string line)
    {
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(line)))
            return (Reply)new DataContractJsonSerializer(typeof(Reply)).ReadObject(stream);
    }

    static async Task<Reply> Read(Process p, int id)
    {
        string s;
        while ((s = await p.StandardOutput.ReadLineAsync().ConfigureAwait(false)) != null)
        {
            Reply r;
            try
            {
                r = Parse(s);
            }
            catch
            {
                continue;
            }

            if (r != null && r.id == id)
                return r;
        }

        throw new IOException();
    }

    static async Task<string> Exchange(Process p)
    {
        p.StandardInput.AutoFlush = true;
        p.StandardInput.WriteLine(@"{""method"":""initialize"",""id"":1,""params"":{""clientInfo"":{""name"":""lumi_pet"",""title"":""Lumi"",""version"":""1.3""}}}");
        if ((await Read(p, 1).ConfigureAwait(false)).error != null)
            return "请更新 Codex CLI";
        p.StandardInput.WriteLine(@"{""method"":""initialized""}");
        p.StandardInput.WriteLine(@"{""method"":""account/rateLimits/read"",""id"":2}");
        var reply = await Read(p, 2).ConfigureAwait(false);
        return reply.error != null ? "查询失败 · 请检查 Codex 登录和网络" : Format(reply.result);
    }

    public static async Task<string> Run()
    {
        string exe = Find();
        if (exe == null)
            return "未找到 Codex CLI · 可打开官方用量页";
        using (var p = new Process())
        {
            p.StartInfo = new ProcessStartInfo(exe, "app-server")
            {
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            p.Start();
            try
            {
                p.BeginErrorReadLine();
                var q = Exchange(p);
                if (await Task.WhenAny(q, Task.Delay(15000)) != q)
                    return "查询超时 · 请稍后再试";
                return await q;
            }
            finally
            {
                try
                {
                    p.StandardInput.Close();
                    if (!p.WaitForExit(400))
                        p.Kill();
                }
                catch
                {
                }
            }
        }
    }
}
