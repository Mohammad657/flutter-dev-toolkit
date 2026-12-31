using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    public static class Cli
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length < 2 || Array.IndexOf(new[] { "create", "preview", "analyze", "feature-plan", "feature-diff", "feature", "feature-undo" }, args[0]) < 0)
            {
                Console.WriteLine("Usage: authgen <analyze|preview|create|feature-plan|feature-diff|feature> config.json\n       authgen feature-undo <project folder> [--force]\nThe config of the feature commands is one request, or a list of requests that are added together.");
                return 2;
            }
            try
            {
                if (args[0] == "feature-undo")
                {
                    var last = FeatureChange.For(args[1]).FirstOrDefault();
                    if (last == null) throw new InputException(Lang.T("لا توجد إضافة محفوظة لهذا المشروع."));
                    last.Undo(args.Contains("--force")); Console.WriteLine(Lang.T("أُزيلت الإضافة، وعاد المشروع كما كان.") + "\n" + last.Time + "  " + last.Title); return 0;
                }
                if (args[0].StartsWith("feature"))
                {
                    var json = new JavaScriptSerializer(); var given = json.DeserializeObject(File.ReadAllText(args[1])); var many = given as object[] ?? new[] { given };
                    var all = many.Select(x => json.ConvertToType<FeatureConfig>(x)).ToList(); foreach (var x in all) x.ProjectDir = Path.GetFullPath(x.ProjectDir);
                    var f = all.FirstOrDefault() ?? new FeatureConfig(); var plan = Features.Plan(all);
                    if (args[0] == "feature-diff") { Console.Write(plan.Diff()); return 0; }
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