using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using FlutterAuthGen;
using Toolkit;

namespace AuthServersApp
{
    /// <summary>One event in the builder. Only the fields that its action uses are shown.</summary>
    public class StepRow : Notify
    {
        string on, times, seconds, status; int action;
        public StepRow(ScenarioStep s) { on = s.On; action = Math.Max(0, Array.IndexOf(ScenarioStep.Actions, s.Do)); times = s.Times + ""; seconds = s.Seconds.ToString(CultureInfo.InvariantCulture); List = Statuses.With(s.Status); status = Statuses.Name(s.Status); Answer.Text = s.Response; }

        public List<string> Actions => ScenarioStep.Actions.Select(Name).ToList(); public string[] Targets => ScenarioStep.Targets; public List<string> List { get; }
        static string Name(string action) => action switch
        {
            "expire" => Lang.T("ينتهي التوكن"), "revoke" => Lang.T("تُلغى الجلسة"), "together" => Lang.T("تنتظر الطلبات بعضها ثم ينتهي التوكن"), "answer" => Lang.T("يرد السيرفر بحالة أخرى"), "delay" => Lang.T("يتأخر الرد"), "timeout" => Lang.T("ينتظر ثم يُغلق دون رد"), _ => Lang.T("ينقطع الاتصال")
        };
        public string On { get => on; set => Set(ref on, value); }
        public int Action { get => action; set { if (value >= 0 && Set(ref action, value)) Raise(nameof(HasStatus), nameof(HasSeconds)); } }
        public string Times { get => times; set => Set(ref times, value); } public string Seconds { get => seconds; set => Set(ref seconds, value); } public string Status { get => status; set { if (value != null) Set(ref status, value); } }
        public JsonText Answer { get; } = new();
        public bool HasStatus => ScenarioStep.Actions[action] == "answer"; public bool HasSeconds => ScenarioStep.Actions[action] is "delay" or "timeout";
        string number = ""; public string Number { get => number; set => Set(ref number, value); } bool now; public bool Now { get => now; set => Set(ref now, value); }

        public ScenarioStep Read()
        {
            var s = new ScenarioStep { On = (on ?? "").Trim(), Do = ScenarioStep.Actions[action], Status = Statuses.Of(status), Response = HasStatus ? Answer.Text.Trim() : "" };
            if (!int.TryParse((times ?? "").Trim(), out s.Times)) throw new InputException(Lang.T("عدد الطلبات في خطوة السيناريو يجب أن يكون بين 1 و1000."));
            if (HasSeconds && !double.TryParse((seconds ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out s.Seconds)) throw new InputException(Lang.T("مدة خطوة السيناريو يجب أن تكون بين 0 و300 ثانية."));
            s.Validate(); return s;
        }
    }

    public class PresetRow { public ScenarioPreset Item; public string Title => Item.Title; public string Description => Item.Description; public string Id => "preset_" + Item.Id; }
    public class Target { public string Id; public string Title { get; init; } public override string ToString() => Title; }

    /// <summary>The page that lets things go wrong on purpose.</summary>
    public class ScenariosModel : Notify
    {
        readonly ServersModel model; string error = "", state = ""; Target target; AuthServer playing;
        /// <summary>Called with the steps after each start, to keep them for the next time.</summary>
        internal Action<List<ScenarioStep>> Keep = _ => { };
        public ScenariosModel(ServersModel model) { this.model = model; Translate(); }

        public ObservableCollection<PresetRow> Presets { get; } = new(); public ObservableCollection<StepRow> Steps { get; } = new(); public ObservableCollection<Target> Targets { get; } = new();
        public Target Target { get => target; set { if (Set(ref target, value)) Raise(nameof(CanStart)); } }
        public string Error { get => error; private set { if (Set(ref error, value)) Raise(nameof(HasError)); } } public bool HasError => error.Length > 0;
        public string State { get => state; private set => Set(ref state, value); }
        public bool Playing => playing != null; public bool CanStart => target != null && Steps.Count > 0; public bool HasServer => Targets.Count > 0; public bool NoServer => !HasServer; public bool HasSteps => Steps.Count > 0;

        public void Translate()
        {
            Presets.Clear(); foreach (var p in ScenarioPreset.All) Presets.Add(new PresetRow { Item = p });
            Fill(Steps.Select(s => { try { return s.Read(); } catch (InputException) { return new ScenarioStep(); } }).ToList()); Error = ""; ServersChanged(); Tick();
        }
        internal void Fill(IEnumerable<ScenarioStep> steps) { var list = steps.ToList(); Steps.Clear(); foreach (var s in list) Steps.Add(new StepRow(s)); Numbers(); }
        void Numbers() { for (var i = 0; i < Steps.Count; i++) Steps[i].Number = i + 1 + ""; Raise(nameof(CanStart), nameof(HasSteps)); }

        /// <summary>Only a server that runs can play a scenario.</summary>
        internal void ServersChanged()
        {
            var before = target?.Id; Targets.Clear(); foreach (var s in model.Running.Values) Targets.Add(new Target { Id = s.Kind.Id, Title = AuthKind.Find(s.Kind.Id).Title });
            Target = Targets.FirstOrDefault(t => t.Id == before) ?? Targets.FirstOrDefault(); if (playing != null && !model.Running.ContainsValue(playing)) { playing = null; Raise(nameof(Playing)); }
            Raise(nameof(HasServer), nameof(NoServer)); Tick();
        }

        public void Choose(PresetRow p) { Fill(p.Item.Steps); Error = ""; if (target != null) Start(); }
        public void AddStep() { Steps.Add(new StepRow(new ScenarioStep())); Numbers(); }
        public void Remove(StepRow s) { Steps.Remove(s); Numbers(); }
        public void Up(StepRow s) { var i = Steps.IndexOf(s); if (i > 0) { Steps.Move(i, i - 1); Numbers(); } }

        public void Start()
        {
            if (!CanStart || !model.Running.TryGetValue(target.Id, out var server)) return;
            try { var steps = Steps.Select(s => s.Read()).ToList(); server.SetScenario(steps); Error = ""; playing = server; Keep(steps); model.Write("[" + target.Title + Lang.T("] بدأ السيناريو")); }
            catch (InputException e) { Error = e.Message; }
            Raise(nameof(Playing)); Tick();
        }
        public void Stop() { playing?.SetScenario(null); playing = null; Raise(nameof(Playing)); Tick(); }

        /// <summary>Shows which step waits.</summary>
        public void Tick()
        {
            if (playing == null) { foreach (var s in Steps) s.Now = false; State = NoServer ? Lang.T("شغّل سيرفرًا أولًا.") : Lang.T("اختر سيناريو جاهزًا، أو عدّل الخطوات ثم ابدأ."); return; }
            var at = playing.ScenarioStepNow; var count = playing.ScenarioLength; var refreshes = playing.RefreshesAfterTogether;
            for (var i = 0; i < Steps.Count; i++) Steps[i].Now = i == at;
            State = at < count ? Lang.T("تنتظر الخطوة ") + (at + 1) + Lang.T(" من ") + count + "." : Lang.T("انتهى السيناريو، وعاد السيرفر إلى ردوده المعتادة.");
            if (refreshes == 1) State += " " + Lang.T("وصل طلب تجديد واحد، وهذا صحيح."); else if (refreshes > 1) State += " " + Lang.T("طلبات التجديد: ") + refreshes + Lang.T(". يجب أن يشترك التطبيق في تجديد واحد.");
        }
    }

    /// <summary>A conditional answer in the editor of a route.</summary>
    public class RuleRow : Notify
    {
        string when, status, delay;
        public RuleRow(AnswerRule r) { when = r.When; List = Statuses.With(r.Status); status = Statuses.Name(r.Status); Response.Text = r.Response; delay = r.DelaySeconds.ToString(CultureInfo.InvariantCulture); }
        public string When { get => when; set => Set(ref when, value); } public List<string> List { get; } public string Status { get => status; set { if (value != null) Set(ref status, value); } }
        public JsonText Response { get; } = new(); public string Delay { get => delay; set => Set(ref delay, value); }
        public AnswerRule Read()
        {
            var r = new AnswerRule { When = (when ?? "").Replace("\r", "").Trim(), Status = Statuses.Of(status), Response = Response.Text.Trim() }; var d = (delay ?? "").Trim();
            if (!double.TryParse(d.Length == 0 ? "0" : d, NumberStyles.Float, CultureInfo.InvariantCulture, out r.DelaySeconds)) throw new InputException(Lang.T("التأخير يجب أن يكون رقمًا، مثل 2 أو 0.5."));
            return r;
        }
    }
}
