using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Kit
{
    /// <summary>A small JSON reader and writer: objects are Dictionary&lt;string, object&gt;, lists are List&lt;object&gt;, numbers are double (long when whole). For save migrations and data files.</summary>
    public static class Json
    {
        public static object Read(string s) { int i = 0; var v = Value(s, ref i, 0); Skip(s, ref i); if (i != s.Length) throw new FormatException("JSON: extra text at " + i); return v; }
        public static Dictionary<string, object> Obj(string s) => Read(s) as Dictionary<string, object> ?? throw new FormatException("JSON: not an object");
        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i, int deep)
        {
            if (deep > 100) throw new FormatException("JSON: too deep"); Skip(s, ref i); if (i >= s.Length) throw new FormatException("JSON: ends early"); char c = s[i];
            if (c == '{') { i++; var d = new Dictionary<string, object>(); Skip(s, ref i); if (Is(s, ref i, '}')) return d; while (true) { Skip(s, ref i); string k = Str(s, ref i); Skip(s, ref i); Need(s, ref i, ':'); d[k] = Value(s, ref i, deep + 1); Skip(s, ref i); if (Is(s, ref i, ',')) continue; Need(s, ref i, '}'); return d; } }
            if (c == '[') { i++; var l = new List<object>(); Skip(s, ref i); if (Is(s, ref i, ']')) return l; while (true) { l.Add(Value(s, ref i, deep + 1)); Skip(s, ref i); if (Is(s, ref i, ',')) continue; Need(s, ref i, ']'); return l; } }
            if (c == '"') return Str(s, ref i); if (Word(s, ref i, "true")) return true; if (Word(s, ref i, "false")) return false; if (Word(s, ref i, "null")) return null;
            int a = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++; string n = s.Substring(a, i - a); if (n.IndexOfAny(new[] { '.', 'e', 'E' }) < 0 && long.TryParse(n, NumberStyles.Integer, CultureInfo.InvariantCulture, out long w)) return w;
            if (double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) return v; throw new FormatException("JSON: odd character at " + a);
        }
        static bool Is(string s, ref int i, char c) { if (i < s.Length && s[i] == c) { i++; return true; } return false; }
        static void Need(string s, ref int i, char c) { if (!Is(s, ref i, c)) throw new FormatException($"JSON: wanted {c} at {i}"); }
        static bool Word(string s, ref int i, string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false; i += w.Length; return true; }
        static string Str(string s, ref int i)
        {
            Need(s, ref i, '"'); var b = new StringBuilder(); while (true)
            {
                if (i >= s.Length) throw new FormatException("JSON: open string"); char c = s[i++]; if (c == '"') return b.ToString(); if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) throw new FormatException("JSON: open string"); c = s[i++]; if (c == 'u') { if (i + 4 > s.Length) throw new FormatException("JSON: open string"); b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; } else b.Append(c switch { 'n' => '\n', 't' => '\t', 'r' => '\r', 'b' => '\b', 'f' => '\f', _ => c });
            }
        }
        public static string Write(object v) { var b = new StringBuilder(); Put(b, v); return b.ToString(); }
        static void Put(StringBuilder b, object v)
        {
            switch (v)
            {
                case null: b.Append("null"); break; case bool x: b.Append(x ? "true" : "false"); break; case string s: Quote(b, s); break;
                case double d: b.Append(Big.Safe(d).ToString("R", CultureInfo.InvariantCulture)); break; case float f: b.Append(float.IsNaN(f) || float.IsInfinity(f) ? "0" : f.ToString("R", CultureInfo.InvariantCulture)); break;
                case System.Collections.IDictionary d: { b.Append('{'); bool k = false; foreach (System.Collections.DictionaryEntry e in d) { if (k) b.Append(','); k = true; Quote(b, e.Key.ToString()); b.Append(':'); Put(b, e.Value); } b.Append('}'); break; }
                case System.Collections.IEnumerable l: { b.Append('['); bool k = false; foreach (var e in l) { if (k) b.Append(','); k = true; Put(b, e); } b.Append(']'); break; }
                case IFormattable n: b.Append(n.ToString(null, CultureInfo.InvariantCulture)); break; default: Quote(b, v.ToString()); break;
            }
        }
        static void Quote(StringBuilder b, string s) { b.Append('"'); foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); b.Append('"'); }
        public static double Num(this Dictionary<string, object> d, string k, double other = 0) => d.TryGetValue(k, out var v) ? v is long l ? l : v is double x ? x : other : other;
        public static string Str(this Dictionary<string, object> d, string k, string other = "") => d.TryGetValue(k, out var v) && v is string s ? s : other;
    }
}
