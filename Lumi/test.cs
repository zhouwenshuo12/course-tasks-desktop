using System;

class Test
{
    static void Main()
    {
        foreach (string s in new[]
        {
            "ok",
            "empty",
            "error",
            "bad"
        }

        )
        {
            Environment.SetEnvironmentVariable("CASE", s);
            var x = Quota.Run().GetAwaiter().GetResult();
            Console.WriteLine(x);
            if (!(s == "ok" ? x.Contains("75%") && x.Contains("每周剩余 0%") && x.Contains("重置") : s == "error" ? x.Contains("失败") : x.Contains("暂无")))
                throw new Exception();
        }
    }
}
