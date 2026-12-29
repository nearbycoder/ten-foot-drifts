using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Kit
{
    public enum SaveState { New, Good, Recovered, TooNew }

    /// <summary>
    /// One save on disk. Every write goes to a side file first and keeps the last good one as a backup; every read is checked, newest good copy wins.
    /// A damaged file is kept beside the save as .bad, never deleted. In Unity use Saves.Open, which picks the folder and handles browsers.
    /// </summary>
    public class SaveStore<T> where T : class, new()
    {
        const string Magic = "KIT1"; readonly string path; readonly int version; readonly Func<T, string> encode; readonly Func<string, T> decode; readonly SortedDictionary<int, Action<Dictionary<string, object>>> steps = new(); long seq;
        /// <summary>Unix milliseconds, UTC, of the save that was loaded or last written. Give it to Away.Since.</summary>
        public long SavedAt { get; private set; }
        public SaveState State { get; private set; } public string Problem { get; private set; } = ""; public string Path => path;
        /// <summary>A second place that takes the text at once, such as the browser's localStorage.</summary>
        public Action<string> MirrorPut; public Func<string> MirrorGet;
        /// <summary>Called after each write, for example to flush IndexedDB.</summary>
        public Action Flushed;
        /// <summary>Last look at a loaded save: clamp counts, replace NaN, fill lists that an old version did not have.</summary>
        public Action<T> Repair;
        public SaveStore(string path, int version, Func<T, string> encode, Func<string, T> decode) { this.path = path; this.version = version; this.encode = encode; this.decode = decode; }
        /// <summary>How to turn a save of version `from` into version `from + 1`, working on the raw JSON.</summary>
        public SaveStore<T> Migrate(int from, Action<Dictionary<string, object>> step) { steps[from] = step; return this; }

        public T Load()
        {
            Problem = ""; State = SaveState.New; seq = 0; SavedAt = 0; var found = new List<(long seq, long at, int ver, string json, string from)>(); bool bad = false, newer = false;
            void Look(string from, Func<string> get) { string t; try { t = get(); } catch (Exception e) { Note(from, e.Message); bad = true; return; } if (string.IsNullOrEmpty(t)) return; if (!Open(t, out var ver, out var q, out var at, out var js, out var why)) { Note(from, why); bad = true; if (from == "save") Keep(".bad"); return; } seq = Math.Max(seq, q); if (ver > version) { newer = true; Note(from, "made by a newer version"); if (from == "save") Keep(".newer"); return; } found.Add((q, at, ver, js, from)); }
            string File_(string p) => File.Exists(p) ? File.ReadAllText(p, Encoding.UTF8) : null;
            Look("save", () => File_(path)); Look("side", () => File_(path + ".tmp")); Look("backup", () => File_(path + ".bak")); if (MirrorGet != null) Look("mirror", MirrorGet);
            found.Sort((a, b) => b.seq.CompareTo(a.seq)); foreach (var f in found) try { var v = Up(f.ver, f.json); SavedAt = f.at; State = bad || newer || f.from == "backup" ? SaveState.Recovered : SaveState.Good; return v; } catch (Exception e) { Note(f.from, e.Message); bad = true; if (f.from == "save") Keep(".bad"); }
            if (newer) State = SaveState.TooNew; else if (bad) State = SaveState.Recovered; return Fix(new T());
        }
        void Note(string from, string why) => Problem += (Problem == "" ? "" : "; ") + from + ": " + why; void Keep(string ext) { try { File.Copy(path, path + ext, true); } catch { } }
        T Fix(T v) { Repair?.Invoke(v); return v; }
        T Up(int from, string json) { if (from < version) { var d = Json.Obj(json); for (int v = from; v < version; v++) if (steps.TryGetValue(v, out var s)) s(d); json = Json.Write(d); } else Json.Read(json); return Fix(decode(json) ?? throw new FormatException("empty")); }

        /// <summary>Writes the save. True when it is safely down. It never throws: a full disk must not stop the game.</summary>
        public bool Save(T value, long nowMs = 0)
        {
            string text; try { SavedAt = nowMs == 0 ? Away.Now : nowMs; text = Pack(encode(value), version, ++seq, SavedAt); } catch (Exception e) { Problem = "encode: " + e.Message; return false; }
            bool ok = false; try { Put(text); ok = true; } catch (Exception e) { Problem = "write: " + e.Message; }
            if (MirrorPut != null) try { MirrorPut(text); ok = true; } catch (Exception e) { Problem = "mirror: " + e.Message; }
            if (ok) try { Flushed?.Invoke(); } catch { } return ok;
        }
        void Put(string text)
        {
            var dir = System.IO.Path.GetDirectoryName(path); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir); string tmp = path + ".tmp", bak = path + ".bak"; var b = new UTF8Encoding(false).GetBytes(text); using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(b, 0, b.Length); f.Flush(true); }
            if (!File.Exists(path)) { File.Move(tmp, path); return; }
            // A save that went bad under our feet must not replace the good backup.
            if (!Open(File.ReadAllText(path, Encoding.UTF8), out _, out _, out _, out _, out _)) { Keep(".bad"); File.Delete(path); File.Move(tmp, path); return; }
            try { File.Replace(tmp, path, bak); } catch (Exception) when (File.Exists(tmp)) { File.Copy(path, bak, true); File.Delete(path); File.Move(tmp, path); }
        }
        public bool Exists => File.Exists(path) || File.Exists(path + ".bak") || MirrorGet != null && !string.IsNullOrEmpty(MirrorGet());
        /// <summary>Start over. The old save stays beside it as .old.</summary>
        public void Erase() { Keep(".old"); foreach (var e in new[] { "", ".tmp", ".bak" }) try { File.Delete(path + e); } catch { } try { MirrorPut?.Invoke(""); } catch { } SavedAt = 0; seq = 0; try { Flushed?.Invoke(); } catch { } }

        /// <summary>The save as one line of text to copy somewhere safe.</summary>
        public string Export(T value) { var s = Convert.ToBase64String(Encoding.UTF8.GetBytes(Pack(encode(value), version, seq, Away.Now))); return "[save]" + s + "[/save]"; }
        /// <summary>Reads exported text, however it was wrapped or padded on its way through a chat. Does not write it: call Save with the result.</summary>
        public bool Import(string text, out T value, out string why)
        {
            value = null; why = ""; try
            {
                text = text ?? ""; int a = text.IndexOf("[save]", StringComparison.Ordinal), z = text.IndexOf("[/save]", StringComparison.Ordinal); if (a >= 0) text = text.Substring(a + 6, (z > a ? z : text.Length) - a - 6); else if (z >= 0) text = text.Substring(0, z); var b = new StringBuilder(); foreach (char c in text) if (!char.IsWhiteSpace(c) && c != '\u200b' && c != '>') b.Append(c); if (b.Length == 0) { why = "There is no save in that text."; return false; }
                if (!Open(Encoding.UTF8.GetString(Convert.FromBase64String(b.ToString())), out var ver, out _, out _, out var js, out var w)) { why = "That save is damaged: " + w + "."; return false; } if (ver > version) { why = "That save is from a newer version of the game."; return false; } value = Up(ver, js); return true;
            }
            catch (Exception) { why = "That does not look like a complete save."; return false; }
        }

        static string Pack(string json, int ver, long seq, long at) => string.Join("|", Magic, ver.ToString(CultureInfo.InvariantCulture), seq.ToString(CultureInfo.InvariantCulture), at.ToString(CultureInfo.InvariantCulture), Crc($"{ver}|{seq}|{at}|{json}").ToString("x8")) + "\n" + json;
        static bool Open(string t, out int ver, out long seq, out long at, out string json, out string why)
        {
            ver = 0; seq = at = 0; json = null; why = "not a save"; int n = t.IndexOf('\n'); if (n < 0) return false; var h = t.Substring(0, n).Split('|'); if (h.Length != 5 || h[0].TrimStart('\ufeff') != Magic) return false; if (!int.TryParse(h[1], out ver) || !long.TryParse(h[2], out seq) || !long.TryParse(h[3], out at)) return false; json = t.Substring(n + 1); why = "checksum does not match"; return Crc($"{ver}|{seq}|{at}|{json}").ToString("x8") == h[4];
        }
        static uint[] table; static uint Crc(string s) { if (table == null) { var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; t[i] = c; } table = t; } uint r = 0xFFFFFFFF; foreach (byte b in Encoding.UTF8.GetBytes(s)) r = table[(r ^ b) & 255] ^ r >> 8; return ~r; }
    }
}
