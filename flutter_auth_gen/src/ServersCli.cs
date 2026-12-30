using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    public static class ServersCli
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string requests = null;
            var option = Array.IndexOf(args, "--requests");
            if (option >= 0)
            {
                if (option + 1 >= args.Length) { Console.Error.WriteLine("--requests needs a file."); return 2; }
                requests = args[option + 1];
                args = args.Where((a, i) => i != option && i != option + 1).ToArray();
            }
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: authserver <kind> [config.json] [--requests file.jsonl]   (Ctrl+C stops it)\n--requests adds every request and its answer to the file, one JSON object in each line, with tokens and passwords hidden.");
                foreach (var k in AuthKind.All) Console.WriteLine("  " + k.Id.PadRight(12) + " port " + k.Defaults.Port + "  " + k.Title);
                return 2;
            }
            try
            {
                var config = AuthKind.Find(args[0]).Defaults;
                if (args.Length > 1)
                {
                    // Keys that are not in the file keep the defaults of this kind.
                    var json = new JavaScriptSerializer();
                    var file = Analyzer.Parse(File.ReadAllText(args[1]), args[1]) as System.Collections.Generic.Dictionary<string, object>;
                    if (file == null) throw new InputException("The config file must be a JSON object.");
                    foreach (var kv in file)
                    {
                        var field = typeof(ServerConfig).GetField(kv.Key);
                        if (field == null) throw new InputException("Unknown key in the config file: " + kv.Key);
                        if (kv.Key == "Apis") foreach (var api in ((kv.Value as System.Collections.IEnumerable) ?? new object[0]).OfType<Dictionary<string, object>>())
                        {
                            object x;
                            if (api.TryGetValue("Request", out x) && x != null && !(x is string)) api["Request"] = json.Serialize(x);
                            var replies = api.TryGetValue("Responses", out x) ? x as Dictionary<string, object> : null;
                            if (replies != null) foreach (var k in replies.Keys.ToList()) if (!(replies[k] is string)) replies[k] = json.Serialize(replies[k]);
                        }
                        // Request and response samples may be written as JSON, not only as text.
                        var value = kv.Value is System.Collections.IDictionary ? json.Serialize(kv.Value) : kv.Value;
                        field.SetValue(config, json.ConvertToType(value, field.FieldType));
                    }
                }
                config.Kind = args[0];
                var server = new AuthServer(config, Console.WriteLine);
                if (requests != null)
                {
                    var file = new StreamWriter(new FileStream(requests, FileMode.Append, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
                    server.Seen = e => { lock (file) file.WriteLine(e.ToJson()); };
                }
                server.Start();
                Console.WriteLine("http://localhost:" + config.Port + "/");
                foreach (var line in server.Describe()) Console.WriteLine("  " + line);
                Thread.Sleep(Timeout.Infinite);
                return 0;
            }
            catch (Exception e)
            {
                if (!(e is InputException || e is IOException || e is ArgumentException || e is InvalidOperationException || e is UnauthorizedAccessException)) throw;
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }
    }
}
