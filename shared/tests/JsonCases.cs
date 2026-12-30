using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

/// <summary>Prints what JavaScriptSerializer does. .NET Framework and core/JavaScriptSerializer.cs must print the same. Errors only have to be errors: .NET Framework has a different class for almost each one.</summary>
public static class JsonCases
{
    public class Item { public string Name = "n"; public int Count = 3; public double Wait; public bool On; public string[] Tags = { "a" }; public Dictionary<string, string> Map = new Dictionary<string, string>(); }
    public class Box { public string Title = ""; public List<Item> Items = new List<Item>(); public int Port { get; set; } }

    static string Show(object v)
    {
        if (v == null) return "null";
        var d = v as IDictionary<string, object>;
        if (d != null) return "{" + string.Join(", ", d.Select(p => p.Key + ": " + Show(p.Value))) + "}";
        var list = v as object[];
        if (list != null) return "[" + string.Join(", ", list.Select(Show)) + "]";
        return v.GetType().Name + " " + Convert.ToString(v, CultureInfo.InvariantCulture);
    }
    static void Try(string name, Func<string> f) { string s; try { s = f(); } catch (Exception) { s = "error"; } Console.WriteLine(name + " => " + s); }

    public static int Main()
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var j = new JavaScriptSerializer();
        foreach (var s in new[] { "{}", "[]", "", "  ", "null", "true", "1", "-7", "2147483647", "2147483648", "9223372036854775807", "9223372036854775808", "1.0", "1.50", "10.25", "1e3", "1E-2", "0.1", "\"a\\u0041\\n\\/\"", "\"قلم 😀\"",
            "{\"b\":1,\"a\":[1,2.5,\"x\",null,{\"c\":false}]}", "{\"a\":1,\"a\":2}", "{", "{oops", "[1,", "{\"a\"}", "nul", "\"open", "{\"a\":1} x" })
        {
            Try("read " + s, () => Show(j.DeserializeObject(s)));
            Try("write " + s, () => j.Serialize(j.DeserializeObject(s)));
        }
        Try("escapes", () => j.Serialize("\" \\ / ' < > & \b\f\n\r\t \u0001 \u001f \u007f \u0085 \u00a0 \u2028 \u2029 é ع"));
        foreach (var v in new object[] { 1.5, 1.0, 0.1, 1e21, 1e-7, 100000000.0, 1.0f, 2.50m, 5L, 'c', true, new[] { 1, 2 }, new List<string> { "a", null } }) Try("write " + v.GetType().Name + " " + Convert.ToString(v, CultureInfo.InvariantCulture), () => j.Serialize(v));
        Try("write object", () => j.Serialize(new Item()));
        Try("write nested", () => j.Serialize(new Box { Title = "t", Port = 5, Items = { new Item { Map = { { "k", "v" } } } } }));
        Func<string, string> box = s => { var b = j.Deserialize<Box>(s); return b == null ? "null" : j.Serialize(b); };
        foreach (var s in new[] { "{}", "null", "{\"title\":\"x\",\"PORT\":7}", "{\"Title\":5,\"Port\":\"8\"}", "{\"Title\":true}", "{\"Title\":1.50}", "{\"Title\":null}", "{\"Unknown\":1}", "{\"Port\":\"x\"}", "{\"Port\":null}", "{\"Port\":1.6}",
            "{\"Items\":[{\"Name\":\"a\",\"Count\":2,\"Wait\":1,\"On\":true,\"Tags\":[\"x\",\"y\"],\"Map\":{\"200\":\"{}\"}}]}", "{\"Items\":[{\"Wait\":1.5,\"On\":\"true\"}]}", "{\"Items\":[{\"Map\":{\"200\":5}}]}", "{\"Items\":{}}", "{\"Items\":5}", "{\"Title\":{}}", "{\"Title\":[1]}", "[]", "5" })
            Try("object " + s, () => box(s));
        Try("dictionary", () => Show(j.Deserialize<Dictionary<string, object>>("{\"a\":1,\"b\":\"x\"}")));
        Try("too long", () => Show(new JavaScriptSerializer { MaxJsonLength = 5 }.DeserializeObject("[1,2,3,4]")));
        return 0;
    }
}
