using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using FlutterAuthGen;

namespace ApiContract
{
    /// <summary>The type of a value. A field can contain itself, for example a category with sub-categories.</summary>
    public class Field
    {
        /// <summary>string, integer, number, boolean, object, array or any.</summary>
        public string Type = "any";
        public string Format = "", Description = "";
        /// <summary>The name of a shared type, or empty.</summary>
        public string Name = "";
        public bool Nullable;
        public readonly List<Property> Properties = new();
        public Field Items;
        /// <summary>The type of the values when an object has free keys.</summary>
        public Field Values;
        public List<object> Enum = new();
        public object Example;
        public Property Find(string name) => Properties.FirstOrDefault(p => p.Name == name);
        public override string ToString() => (Type == "array" ? "list of " + (Items?.Name.Length > 0 ? Items.Name : Items?.Type ?? "any") : Name.Length > 0 ? Name : Type) + (Format.Length > 0 ? " (" + Format + ")" : "") + (Nullable ? ", may be null" : "");
    }

    public class Property { public string Name; public Field Field; public bool Required; }

    public class Parameter { public string Name = "", In = "query", Description = ""; public bool Required; public Field Field = new(); }

    public class Answer { public string Description = ""; /// <summary>Not JSON but a file, such as a PDF.</summary>
        public bool File; /// <summary>Server-Sent Events. Body is one message.</summary>
        public bool Stream; public Field Body; /// <summary>A whole example that the file gives.</summary>
        public object Example; }

    public class Operation
    {
        public string Method = "GET", Path = "/", Id = "", Summary = "", Tag = ""; public bool Secured; /// <summary>Marked with x-websocket, because OpenAPI has no word for it.</summary>
        public bool Socket;
        public readonly List<Parameter> Parameters = new();
        public Field Body; public object BodyExample; public bool BodyRequired;
        /// <summary>json, multipart or urlencoded.</summary>
        public string BodyType = "json";
        public readonly SortedDictionary<int, Answer> Answers = new();
        /// <summary>The same for two paths that match the same requests, whatever their variables are called.</summary>
        public string Shape => Method + " " + Regex.Replace(Path, @"\{[^}]*\}", "{}");
        public override string ToString() => Method + " " + Path;
    }

    /// <summary>bearer, basic, apiKey, oauth2 or cookie.</summary>
    public class Security { public string Kind = "bearer", Name = "", TokenUrl = ""; }

    /// <summary>The operations of an API, read from OpenAPI, Swagger or Postman. Parts that are not understood are in Notes and never left out in silence.</summary>
    public class Contract
    {
        public string Title = "API", Version = "1.0.0", BaseUrl = "", Source = "";
        public readonly List<Operation> Operations = new(); public readonly List<Security> Security = new(); public readonly List<string> Notes = new();
        internal void Note(string text) { if (!Notes.Contains(text)) Notes.Add(text); }
        public Operation Find(string method, string path) { var s = new Operation { Method = method, Path = path }.Shape; return Operations.FirstOrDefault(o => o.Shape == s); }
    }

    public static class Examples
    {
        /// <summary>A value that fits the type. A type that contains itself ends after one round.</summary>
        public static object Of(Field f, string name = "") { return Of(f, name, new List<Field>()); }

        static object Of(Field f, string name, List<Field> open)
        {
            if (f == null) return null;
            if (f.Example != null) return f.Example;
            if (f.Enum.Count > 0) return f.Enum.FirstOrDefault(e => e != null);
            if (open.Count(x => x == f) > 0) return f.Type == "array" ? Array.Empty<object>() : null;
            open.Add(f);
            try
            {
                switch (f.Type)
                {
                    case "object":
                        var d = new Dictionary<string, object>();
                        foreach (var p in f.Properties) d[p.Name] = Of(p.Field, p.Name, open);
                        if (f.Properties.Count == 0 && f.Values != null) d["key"] = Of(f.Values, "", open);
                        return d;
                    case "array":
                        if (f.Items == null || open.Contains(f.Items)) return Array.Empty<object>();
                        var item = Of(f.Items, name, open); return item == null ? Array.Empty<object>() : new[] { item };
                    case "integer": return 1;
                    case "number": return 1.5m;
                    case "boolean": return true;
                    case "string": return Text(f.Format, name);
                    default: return null;
                }
            }
            finally { open.RemoveAt(open.Count - 1); }
        }

        static string Text(string format, string name)
        {
            var n = Analyzer.Norm(name);
            switch (format)
            {
                case "date-time": return "2026-01-15T10:30:00Z";
                case "date": return "2026-01-15";
                case "time": return "10:30:00";
                case "email": return "user@example.com";
                case "uuid": return "3fa85f64-5717-4562-b3fc-2c963f66afa6";
                case "uri": case "url": return "https://example.com/1";
                case "password": return "secret123";
                case "binary": case "byte": return "file";
            }
            return n.Contains("email") ? "user@example.com" : n.Contains("password") ? "secret123" : n.Contains("phone") || n.Contains("mobile") ? "+9647700000000" : n.EndsWith("url") || n.Contains("image") || n.Contains("avatar") ? "https://example.com/1" : n == "code" || n == "otp" ? "123456" : name.Length > 0 ? name : "text";
        }

        /// <summary>The type of an example.</summary>
        public static Field Type(object v)
        {
            switch (v)
            {
                case null: return new Field { Nullable = true };
                case string s: return new Field { Type = "string", Example = s, Format = Regex.IsMatch(s, @"\A\d{4}-\d\d-\d\dT\d\d:\d\d") ? "date-time" : Regex.IsMatch(s, @"\A\d{4}-\d\d-\d\d\z") ? "date" : "" };
                case bool: return new Field { Type = "boolean", Example = v };
                case int or long: return new Field { Type = "integer", Example = v };
                case IDictionary<string, object> d:
                    var o = new Field { Type = "object" }; foreach (var p in d) o.Properties.Add(new Property { Name = p.Key, Field = Type(p.Value), Required = p.Value != null }); return o;
                case IList l:
                    // Every item counts, because one of them can have a field that the others do not have.
                    return new Field { Type = "array", Items = l.Count == 0 ? new Field() : l.Cast<object>().Select(Type).Aggregate(Join) };
                default: return new Field { Type = "number", Example = v };
            }
        }

        static Field Join(Field a, Field b)
        {
            if (a.Type == "any") { b.Nullable |= a.Nullable; return b; }
            if (b.Type == "any") { a.Nullable |= b.Nullable; return a; }
            if (a.Type != b.Type) return new[] { a.Type, b.Type }.All(t => t is "integer" or "number") ? new Field { Type = "number", Nullable = a.Nullable || b.Nullable, Example = a.Type == "number" ? a.Example : b.Example } : new Field();
            a.Nullable |= b.Nullable;
            if (a.Type == "array") a.Items = Join(a.Items, b.Items);
            if (a.Type != "object") return a;
            foreach (var p in a.Properties) { var q = b.Find(p.Name); if (q == null) p.Required = false; else { p.Field = Join(p.Field, q.Field); p.Required &= q.Required; } }
            foreach (var q in b.Properties.Where(q => a.Find(q.Name) == null).ToList()) { q.Required = false; a.Properties.Add(q); }
            return a;
        }
    }
}
