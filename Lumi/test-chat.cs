using System;
using System.Collections.Generic;

class CheckChat
{
    static void Main()
    {
        var json = Chat.Encode(new Chat.Payload { model = "gpt-5-mini", input = new List<Chat.Message> { new Chat.Message { role = "user", content = "你好\"\n" } } });
        if (!json.Contains("\"store\":false") || !json.Contains("你好"))
            throw new Exception(json);
        var output = Chat.Parse("{\"output\":[{\"type\":\"reasoning\"},{\"content\":[{\"type\":\"output_text\",\"text\":\"你好\"}]}],\"usage\":{\"total_tokens\":31}}", "test", "9", "123");
        if (output != "你好" || !Chat.Status.Contains("31 tokens") || !Chat.Status.Contains("9 请求") || !Chat.Status.Contains("123 tokens"))
            throw new Exception();
        Environment.SetEnvironmentVariable("OPENAI_API_KEY", null);
        if (!Chat.Ask("test").GetAwaiter().GetResult().Contains("OPENAI_API_KEY"))
            throw new Exception();
        Console.WriteLine("Chat JSON, usage headers and missing key path passed");
    }
}
