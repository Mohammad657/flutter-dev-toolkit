using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    public static class Cli
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length < 2 || args[0] != "create" && args[0] != "preview" && args[0] != "analyze" && args[0] != "feature-plan" && args[0] != "feature")
            {
                Console.WriteLine("Usage: authgen <analyze|preview|create|feature-plan|feature> config.json");
                return 2;
            }
            try
            {
                if (args[0].StartsWith("feature"))
                {
                    var f = new JavaScriptSerializer().Deserialize<FeatureConfig>(File.ReadAllText(args[1]));
                    f.ProjectDir = Path.GetFullPath(f.ProjectDir);
                    var plan = Features.Plan(f);
                    Console.WriteLine(plan.Summary);
                    if (args[0] == "feature-plan") return 0;
                    var ok = plan.Apply(f.FlutterPath.Length == 0 ? Generator.FindFlutter() : f.FlutterPath, Console.WriteLine, new Runner(Console.WriteLine));
                    if (plan.Route != null) Console.WriteLine(plan.Route);
                    return ok ? 0 : 1;
                }
                var c = new JavaScriptSerializer().Deserialize<GenConfig>(File.ReadAllText(args[1]));
                if (c.OutputDir.Length > 0) c.OutputDir = Path.GetFullPath(c.OutputDir);
                if (c.FlutterPath.Length == 0) c.FlutterPath = Generator.FindFlutter();
                if (args[0] == "analyze") { Console.WriteLine(Analyzer.Run(c).Summary()); return 0; }
                if (args[0] == "preview") { Generator.Preview(c, Console.WriteLine); return 0; }
                return Generator.Create(c, Console.WriteLine, new Runner(Console.WriteLine)) ? 0 : 1;
            }
            catch (Exception e)
            {
                if (!(e is InputException || e is IOException || e is ArgumentException || e is InvalidOperationException)) throw;
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }
    }
}