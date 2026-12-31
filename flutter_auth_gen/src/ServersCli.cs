using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace FlutterAuthGen
{
    public static class ServersCli
    {
        static void Usage()
        {
            Console.WriteLine("Usage: authserver <kind> [config.json] [options]   (Ctrl+C stops it)\n       authserver --project servers.json [options]   starts every server of a project file\n\nOptions:");
            Console.WriteLine("  --requests <file>    adds every request and its answer to the file, one JSON object in each line, with tokens and passwords hidden");
            Console.WriteLine("  --scenario <name>    " + string.Join(", ", ScenarioPreset.All.Select(p => p.Id)));
            Console.WriteLine("  --reset              starts with the first items again, also when they are kept in a file");
            Console.WriteLine("  --lan                other devices can connect too. Only for your own network, or inside a container\n\nKinds:");
            foreach (var k in AuthKind.All) Console.WriteLine("  " + k.Id.PadRight(12) + " port " + k.Defaults.Port + "  " + k.Title);
        }

        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string requests = null, scenario = null, project = null; bool lan = false, reset = false; var rest = new List<string>();
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "--lan") { lan = true; continue; }
                if (args[i] == "--reset") { reset = true; continue; }
                if (args[i] != "--requests" && args[i] != "--scenario" && args[i] != "--project")
                {
                    if (args[i].StartsWith("-")) { Console.Error.WriteLine("Unknown option: " + args[i]); return 2; }
                    rest.Add(args[i]); continue;
                }
                if (i + 1 >= args.Length) { Console.Error.WriteLine(args[i] + " needs a value."); return 2; }
                if (args[i] == "--requests") requests = args[++i]; else if (args[i] == "--scenario") scenario = args[++i]; else project = args[++i];
            }
            if (project == null ? rest.Count == 0 || rest.Count > 2 : rest.Count > 0) { Usage(); return 2; }
            var servers = new List<AuthServer>();
            try
            {
                List<ServerConfig> configs;
                if (project != null)
                {
                    var file = ServersFile.Load(project);
                    configs = file.Ready();
                    if (configs.Count == 0) throw new InputException("The project file has no servers.");
                }
                else
                {
                    var values = new Dictionary<string, object>();
                    if (rest.Count > 1) values = Analyzer.Parse(File.ReadAllText(rest[1]), rest[1]) as Dictionary<string, object>;
                    if (values == null) throw new InputException("The config file must be a JSON object.");
                    configs = new List<ServerConfig> { ServersFile.ReadConfig(AuthKind.Find(rest[0]), values) };
                }
                StreamWriter saved = null;
                if (requests != null) saved = new StreamWriter(new FileStream(requests, FileMode.Append, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
                foreach (var config in configs)
                {
                    if (scenario != null) config.Scenario = ScenarioPreset.Find(scenario);
                    if (lan) config.Lan = true;
                    var name = configs.Count > 1 ? "[" + config.Kind + "] " : "";
                    var server = new AuthServer(config, line => Console.WriteLine(name + line));
                    if (saved != null) server.Seen = e => { lock (saved) saved.WriteLine(e.ToJson()); };
                    if (reset) server.ResetData();
                    server.Start(); servers.Add(server);
                    Console.WriteLine(name + "http://localhost:" + config.Port + "/");
                    foreach (var line in server.Describe()) Console.WriteLine("  " + line);
                }
                Thread.Sleep(Timeout.Infinite);
                return 0;
            }
            catch (Exception e)
            {
                foreach (var s in servers) s.Stop();
                if (!(e is InputException || e is IOException || e is ArgumentException || e is InvalidOperationException || e is UnauthorizedAccessException)) throw;
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }
    }
}
