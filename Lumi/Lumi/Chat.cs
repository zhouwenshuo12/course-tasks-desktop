using System;
using System.Text;
using System.Net.Http;
using System.Runtime.Serialization.Json;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;

public static class Chat
{
    public class Content
    {
        public string type { get; set; }
        public string text { get; set; }
    }

    public class Item
    {
        public Content[] content { get; set; }
    }

    public class Usage
    {
        public int total_tokens { get; set; }
    }

    public class Response
    {
        public Item[] output { get; set; }
        public Usage usage { get; set; }
    }

    static readonly HttpClient client = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(45)
    };
    public class Message
    {
        public string role { get; set; }
        public string content { get; set; }
    }

    public class Payload
    {
        public string model { get; set; }
        public bool store { get; set; }
        public string instructions { get; set; }
        public List<Message> input { get; set; }
        public int max_output_tokens { get; set; }
    }

    static readonly List<Message> history = new List<Message>();
    public static string Encode(Payload body)
    {
        using (var stream = new MemoryStream())
        {
            new DataContractJsonSerializer(typeof(Payload)).WriteObject(stream, body);
            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }

    public static string Status = "API · 尚无对话用量";
    public static string Parse(string json, string model, string requests, string tokens)
    {
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
        {
            var data = (Response)new DataContractJsonSerializer(typeof(Response)).ReadObject(stream);
            var reply = new StringBuilder();
            foreach (var entry in data.output ?? new Item[0])
                foreach (var part in entry.content ?? new Content[0])
                    if (part.type == "output_text")
                        reply.Append(part.text);
            Status = model + " · 上次 " + (data.usage?.total_tokens.ToString() ?? "未知") + " tokens";
            if (requests != null)
                Status += " · 余 " + requests + " 请求";
            if (tokens != null)
                Status += " · 余 " + tokens + " tokens";
            Status += " · " + DateTime.Now.ToString("HH:mm");
            return reply.ToString().Trim();
        }
    }

    static string Header(HttpResponseMessage r, string field)
    {
        IEnumerable<string> items;
        if (r.Headers.TryGetValues("x-ratelimit-remaining-" + field, out items))
            foreach (var value in items)
                return value;
        return null;
    }

    public static async Task<string> Ask(string text)
    {
        string key = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            return "请先设置 OPENAI_API_KEY 并重启。API 对话单独计费。";
        string model = Environment.GetEnvironmentVariable("LUMI_MODEL") ?? "gpt-5-mini";
        var user = new Message
        {
            role = "user",
            content = text
        };
        var input = new List<Message>(history)
        {
            user
        };
        var body = new Payload
        {
            model = model,
            store = false,
            instructions = "你是露米，傲娇又黏人的小白龙桌宠。用简短自然的中文回复，尽量在六十字内，偶尔提到龙角或尾巴。不假装看见屏幕。",
            input = input,
            max_output_tokens = 900
        };
        using (var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses"))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
            request.Content = new StringContent(Encode(body), Encoding.UTF8, "application/json");
            using (var r = await client.SendAsync(request))
            {
                if (!r.IsSuccessStatusCode)
                {
                    Status = "API · HTTP " + (int)r.StatusCode + " · " + DateTime.Now.ToString("HH:mm");
                    return (int)r.StatusCode == 429 ? "API 受限，请检查 API 额度或稍后再试。" : Status + "，请检查密钥与模型权限。";
                }

                string answer = Parse(await r.Content.ReadAsStringAsync(), model, Header(r, "requests"), Header(r, "tokens"));
                if (answer.Length == 0)
                    return "这次没有收到文字，换个问法试试？";
                history.Add(user);
                history.Add(new Message { role = "assistant", content = answer });
                while (history.Count > 6)
                    history.RemoveRange(0, 2);
                return answer;
            }
        }
    }
}
