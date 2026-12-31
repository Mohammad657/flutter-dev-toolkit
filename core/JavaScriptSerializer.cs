using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace System.Web.Script.Serialization
{
    /// <summary>
    /// The class of .NET Framework with this name does not exist in modern .NET. The windows still use that one, so this gives the
    /// shared code the same types (int, long, decimal, double, object[], Dictionary) and writes the same text.
    /// </summary>
    public class JavaScriptSerializer
    {
        public int MaxJsonLength = 2097152;

        public object DeserializeObject(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            if (json.Length > MaxJsonLength) throw new ArgumentException("The JSON text is longer than " + MaxJsonLength + " characters.");
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { using (var d = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 100 })) return Read(d.RootElement); }
            catch (JsonException e) { throw new ArgumentException(e.Message, e); }
        }

        public T Deserialize<T>(string json) { return ConvertToType<T>(DeserializeObject(json)); }
        public T ConvertToType<T>(object value) { return value == null && default(T) == null ? default(T) : (T)ConvertToType(value, typeof(T)); }

        static object Read(JsonElement e)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Object:
                    var d = new Dictionary<string, object>();
                    foreach (var p in e.EnumerateObject()) d[p.Name] = Read(p.Value);
                    return d;
                case JsonValueKind.Array: return e.EnumerateArray().Select(Read).ToArray();
                case JsonValueKind.String: return e.GetString();
                case JsonValueKind.True: return true;
                case JsonValueKind.False: return false;
                case JsonValueKind.Number: return Number(e.GetRawText());
                default: return null;
            }
        }

        static object Number(string s)
        {
            var c = CultureInfo.InvariantCulture;
            if (s.IndexOfAny(new[] { 'e', 'E' }) < 0)
            {
                if (s.IndexOf('.') < 0)
                {
                    if (int.TryParse(s, NumberStyles.Integer, c, out var i)) return i;
                    if (long.TryParse(s, NumberStyles.Integer, c, out var l)) return l;
                }
                if (decimal.TryParse(s, NumberStyles.Number, c, out var m)) return m;
            }
            return double.Parse(s, NumberStyles.Float, c);
        }

        public object ConvertToType(object value, Type type)
        {
            var plain = Nullable.GetUnderlyingType(type) ?? type;
            if (value == null)
            {
                if (type.IsValueType && plain == type) throw new InvalidOperationException("null is not a value for " + type.Name + ".");
                return null;
            }
            if (plain.IsInstanceOfType(value)) return value;
            if (value is IDictionary<string, object> d)
            {
                if (plain.IsGenericType && typeof(IDictionary).IsAssignableFrom(plain))
                {
                    var result = (IDictionary)Activator.CreateInstance(plain);
                    foreach (var p in d) result[p.Key] = ConvertToType(p.Value, plain.GetGenericArguments()[1]);
                    return result;
                }
                if (plain == typeof(string) || plain.IsPrimitive) throw new InvalidOperationException("An object is not a value for " + type.Name + ".");
                var o = Activator.CreateInstance(plain);
                const BindingFlags any = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
                foreach (var p in d)
                {
                    var f = plain.GetField(p.Key, any);
                    if (f != null) { f.SetValue(o, ConvertToType(p.Value, f.FieldType)); continue; }
                    var property = plain.GetProperty(p.Key, any);
                    if (property != null && property.CanWrite) property.SetValue(o, ConvertToType(p.Value, property.PropertyType));
                }
                return o;
            }
            if (value is IEnumerable list && !(value is string))
            {
                var item = plain.IsArray ? plain.GetElementType() : plain.IsGenericType ? plain.GetGenericArguments()[0] : null;
                if (item == null) throw new InvalidOperationException("A list is not a value for " + type.Name + ".");
                var result = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item));
                foreach (var x in list) result.Add(ConvertToType(x, item));
                return plain.IsArray ? result.GetType().GetMethod("ToArray").Invoke(result, null) : result;
            }
            try
            {
                if (plain.IsEnum) return value is string name ? Enum.Parse(plain, name, true) : Enum.ToObject(plain, value);
                if (plain == typeof(string) && value is bool b) return b ? "True" : "False";
                if (plain != typeof(string) && !plain.IsPrimitive && plain != typeof(decimal)) throw new InvalidCastException();
                // Convert would round 1.6 to 2.
                if (value is decimal or double && plain.IsPrimitive && plain != typeof(double) && plain != typeof(float) && Convert.ToDouble(value) % 1 != 0) throw new FormatException();
                return Convert.ChangeType(value, plain, CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) { throw new InvalidOperationException("\"" + value + "\" is not a value for " + type.Name + ".", e); }
        }

        public string Serialize(object value) { var b = new StringBuilder(); Write(value, b, 0); return b.ToString(); }

        static void Text(string s, StringBuilder b)
        {
            b.Append('"');
            foreach (var c in s)
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\b': b.Append("\\b"); break;
                    case '\f': b.Append("\\f"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        // The last three end a line in old browsers.
                        if (c < 0x20 || c == '\'' || c == '<' || c == '>' || c == '&' || c == 0x85 || c == 0x2028 || c == 0x2029) b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            b.Append('"');
        }

        static void Write(object v, StringBuilder b, int depth)
        {
            if (depth > 100) throw new InvalidOperationException("The JSON is too deep.");
            var c = CultureInfo.InvariantCulture;
            switch (v)
            {
                case null: b.Append("null"); return;
                case string s: Text(s, b); return;
                case char x: Text(x.ToString(), b); return;
                case bool x: b.Append(x ? "true" : "false"); return;
                case double x: b.Append(x.ToString("R", c)); return;
                case float x: b.Append(x.ToString("R", c)); return;
                case Enum x: b.Append(x.ToString("D")); return;
                case IDictionary d:
                    b.Append('{');
                    var first = true;
                    foreach (DictionaryEntry e in d) { if (!first) b.Append(','); first = false; Text((string)e.Key, b); b.Append(':'); Write(e.Value, b, depth + 1); }
                    b.Append('}');
                    return;
                case IEnumerable list:
                    b.Append('[');
                    var start = true;
                    foreach (var x in list) { if (!start) b.Append(','); start = false; Write(x, b, depth + 1); }
                    b.Append(']');
                    return;
            }
            var t = v.GetType();
            if (t.IsPrimitive || v is decimal) { b.Append(((IFormattable)v).ToString(null, c)); return; }
            var members = t.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => (f.Name, Value: f.GetValue(v)))
                .Concat(t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0).Select(p => (p.Name, Value: p.GetValue(v))));
            b.Append('{');
            var n = 0;
            foreach (var (name, value) in members) { if (n++ > 0) b.Append(','); Text(name, b); b.Append(':'); Write(value, b, depth + 1); }
            b.Append('}');
        }
    }
}
