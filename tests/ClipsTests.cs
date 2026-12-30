// Hallow Clips tests (1.18+): made-up data only. Clips are tiny hand-made MP4 box files in a fresh temp folder (no FFmpeg run, no
// screen, graphics card, sound device, game, registry write, clipboard or Recycle Bin). The window part builds the main window in
// its --snap mode (nothing shown, no tray, hotkeys, pipe or recording) on that temp folder and reads its list and status.json text.
//   .\build.ps1 -Tests ; tests\ClipsTests.exe
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace HallowClips.Tests
{
    public static class Run
    {
        static int pass, fail;
        static void Ok(bool c, string what) { if (c) pass++; else fail++; Console.WriteLine((c ? "ok   " : "FAIL ") + what); }
        static string dir;

        [STAThread]
        public static int Main()
        {
            dir = Path.Combine(Path.GetTempPath(), "HallowClipsTest118_" + Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_DATA", Path.Combine(dir, "data"));
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_THEME", Path.Combine(dir, "no-theme.json"));
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_QUIET", "1");
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_SCREEN", "1");
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_PIPE", "test118");
            try
            {
                Sorting();
                Days();
                Keys();
                Space();
                Damaged();
                Settings();
                Older();
                Versions();
                Window();
            }
            catch (Exception e) { Ok(false, "unexpected: " + e); }
            try { Directory.Delete(dir, true); } catch { }
            Console.WriteLine(pass + " passed, " + fail + " failed");
            return fail == 0 ? 0 : 1;
        }

        // ---- made-up MP4s: ftyp + moov (with an mvhd giving the length) + mdat
        static byte[] Box(string type, byte[] body)
        {
            var b = new byte[8 + body.Length]; int n = b.Length;
            b[0] = (byte)(n >> 24); b[1] = (byte)(n >> 16); b[2] = (byte)(n >> 8); b[3] = (byte)n;
            Encoding.ASCII.GetBytes(type).CopyTo(b, 4); body.CopyTo(b, 8); return b;
        }
        static byte[] Cat(params byte[][] parts) { return parts.SelectMany(p => p).ToArray(); }
        static byte[] Mvhd(double seconds)
        {
            var body = new byte[4 + 8 + 4 + 4]; int ts = 1000; long d = (long)(seconds * ts);
            body[12] = (byte)(ts >> 24); body[13] = (byte)(ts >> 16); body[14] = (byte)(ts >> 8); body[15] = (byte)ts;
            body[16] = (byte)(d >> 24); body[17] = (byte)(d >> 16); body[18] = (byte)(d >> 8); body[19] = (byte)d;
            return Box("mvhd", body);
        }
        static byte[] GoodMp4(double seconds, int dataBytes)
        {
            return Cat(Box("ftyp", Encoding.ASCII.GetBytes("isom\0\0\x02\0isomiso2avc1mp41")), Box("moov", Mvhd(seconds)), Box("mdat", new byte[dataBytes]));
        }
        static string Write(string rel, byte[] bytes, DateTime when)
        {
            var f = Path.Combine(dir, rel); Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllBytes(f, bytes); File.SetLastWriteTime(f, when); return f;
        }

        class C { public string Name; public DateTime T; public long Size; public double Len; }
        static void Sorting()
        {
            var t0 = new DateTime(2026, 12, 22, 18, 0, 0);
            var cs = new List<C> {
                new C { Name = "Boss fight", T = t0.AddHours(-30), Size = 50, Len = 12 },
                new C { Name = "ace clutch", T = t0, Size = 10, Len = 30 },
                new C { Name = "Écran final", T = t0.AddHours(-2), Size = 90, Len = 5 },
                new C { Name = "Zone", T = t0.AddHours(-1), Size = 90, Len = 30 } };
            Func<string, string> order = s => string.Join(",", ClipIndex.Sort(cs, s, c => c.T, c => c.Size, c => c.Len, c => c.Name).Select(c => c.Name.Substring(0, 2)));
            Ok(order("new") == "ac,Zo,Éc,Bo", "1.18 sort: newest first");
            Ok(order("old") == "Bo,Éc,Zo,ac", "1.18 sort: oldest first");
            Ok(order("big") == "Zo,Éc,Bo,ac", "1.18 sort: biggest first, same size newest first");
            Ok(order("long") == "ac,Zo,Bo,Éc", "1.18 sort: longest first, same length newest first");
            Ok(order("name") == "ac,Bo,Éc,Zo", "1.18 sort: by name, case and accents ignored");
            Ok(order(null) == order("new") && order("garbage") == order("new") && ClipIndex.NormalizeSort("??") == "new" && ClipIndex.NormalizeSort("big") == "big", "1.18 sort: unknown or missing = newest first");
            Ok(ClipIndex.Sorts.All(s => !string.IsNullOrEmpty(ClipIndex.SortName(s))) && ClipIndex.SortName("long") == "Longest first" && ClipIndex.SortName(null) == "Newest first", "1.18 sort: every order has a name");
            Ok(ClipIndex.ByDay("new") && ClipIndex.ByDay("old") && ClipIndex.ByDay(null) && !ClipIndex.ByDay("big") && !ClipIndex.ByDay("long") && !ClipIndex.ByDay("name"), "1.18 sort: day headers only in time order");
            // a big library stays quick
            var rnd = new Random(7); var many = Enumerable.Range(0, 50000).Select(i => new C { Name = "Clip " + rnd.Next(100000), T = t0.AddMinutes(-rnd.Next(500000)), Size = rnd.Next(), Len = rnd.Next(120) }).ToList();
            var sw = Stopwatch.StartNew(); foreach (var s in ClipIndex.Sorts) ClipIndex.Sort(many, s, c => c.T, c => c.Size, c => c.Len, c => c.Name); sw.Stop();
            Ok(sw.ElapsedMilliseconds < 3000, "1.18 sort: 50,000 clips in every order in " + sw.ElapsedMilliseconds + " ms");
            var sorted = ClipIndex.Sort(many, "big", c => c.T, c => c.Size, c => c.Len, c => c.Name);
            Ok(sorted.Count == many.Count && Enumerable.Range(1, sorted.Count - 1).All(i => sorted[i - 1].Size >= sorted[i].Size), "1.18 sort: nothing lost, really in order");
        }

        static void Days()
        {
            var inv = CultureInfo.InvariantCulture; var now = new DateTime(2026, 12, 22, 0, 30, 0);   // a Tuesday, just after midnight
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 22, 0, 5, 0), now, inv) == "Today", "1.18 days: today");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 21, 23, 59, 0), now, inv) == "Yesterday", "1.18 days: a minute before midnight is yesterday");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 18, 12, 0, 0), now, inv) == "Friday", "1.18 days: this week by weekday");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 16, 12, 0, 0), now, inv) == "Wednesday", "1.18 days: 6 days ago still a weekday");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 15, 12, 0, 0), now, inv) == "Tuesday 15 December", "1.18 days: a week ago with the date");
            Ok(ClipIndex.DayLabel(new DateTime(2025, 11, 30, 12, 0, 0), now, inv) == "30 November 2025", "1.18 days: last year with the year");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 24, 12, 0, 0), now, inv) == "Thursday 24 December", "1.18 days: a clock set wrong (future) gets its date, not a weekday");
            Ok(ClipIndex.DayLabel(new DateTime(2026, 12, 18), now, new CultureInfo("de-DE")) == "Freitag", "1.18 days: weekday names in your language");
        }

        static void Keys()
        {
            Func<string, string> k = key => ClipIndex.KeyAction(key, false, false, false, false);
            Ok(k("Down") == "next" && k("Up") == "prev" && k("Home") == "first" && k("End") == "last", "1.18 keys: arrows, Home and End move");
            Ok(k("Return") == "play" && k("Space") == "play" && k("F") == "favorite" && k("E") == "edit" && k("D") == "discord" && k("F2") == "rename" && k("Delete") == "delete", "1.18 keys: Enter / Space play, F E D F2 Del");
            Ok(k("Escape") == null && k("A") == null && k("S") == null && k("Back") == null, "1.18 keys: other keys do nothing");
            Ok(ClipIndex.KeyAction("Space", false, false, false, true) == "tick" && ClipIndex.KeyAction("Escape", false, false, false, true) == "endselect", "1.18 keys: in Select, Space ticks and Esc leaves Select");
            Ok(ClipIndex.KeyAction("F", true, false, false, false) == "search" && ClipIndex.KeyAction("A", true, false, false, true) == "selectall" && ClipIndex.KeyAction("A", true, false, false, false) == null, "1.18 keys: Ctrl+F search, Ctrl+A in Select");
            Ok(ClipIndex.KeyAction("S", true, false, true, false) == null && ClipIndex.KeyAction("F", false, false, true, false) == null && ClipIndex.KeyAction("Delete", true, false, false, false) == null && ClipIndex.KeyAction("D", true, false, false, false) == null, "1.18 keys: Ctrl+Alt hotkeys, Alt and Ctrl+letter never act on a clip");
            Ok(ClipIndex.KeysHelp.Contains("Del") && ClipIndex.KeysHelp.Contains("Ctrl+F") && ClipIndex.KeysHelp.Contains("F2"), "1.18 keys: the help line names them");
        }

        static void Space()
        {
            Ok(ClipIndex.SpaceLevel(-1) == "unknown" && ClipIndex.SpaceLevel(0) == "full" && ClipIndex.SpaceLevel(999999999) == "full", "1.18 space: unknown, and under 1 GB is full");
            Ok(ClipIndex.SpaceLevel(1000000000) == "low" && ClipIndex.SpaceLevel(4999999999) == "low" && ClipIndex.SpaceLevel(5000000000) == "ok" && ClipIndex.SpaceLevel(long.MaxValue) == "ok", "1.18 space: 1-5 GB low, 5 GB and up fine");
            Ok(ClipIndex.SpaceWarning(8000000000, "D:") == null && ClipIndex.SpaceWarning(-1, "D:") == null, "1.18 space: no warning with room or when unknown");
            var low = ClipIndex.SpaceWarning(3200000000, "D:"); var full = ClipIndex.SpaceWarning(400000000, "");
            Ok(low != null && low.Contains("3.2 GB") && low.Contains("D:") && low.Contains("Settings > Storage"), "1.18 space: low says how much, where, and what helps: " + low);
            Ok(full != null && full.Contains("400 MB") && full.Contains("the clips drive") && full.Contains("may not save"), "1.18 space: full says clips may not save: " + full);
        }

        static void Damaged()
        {
            var old = DateTime.Now.AddHours(-1);
            var good = Write(@"m\good.mp4", GoodMp4(8, 4000), old);
            var faststartLate = Write(@"m\moov-last.mp4", Cat(Box("ftyp", new byte[8]), Box("mdat", new byte[3000]), Box("moov", Mvhd(4))), old);
            var noMoov = Write(@"m\no-index.mp4", Cat(Box("ftyp", new byte[8]), Box("mdat", new byte[3000])), old);
            var full = GoodMp4(8, 4000); var cut = Write(@"m\cut.mp4", full.Take(full.Length - 1000).ToArray(), old);
            var empty = Write(@"m\empty.mp4", new byte[0], old);
            var junk = Write(@"m\junk.mp4", Encoding.ASCII.GetBytes("this is not a video file at all, just text"), old);
            var notMp4 = Write(@"m\other.mp4", Cat(Box("free", new byte[8]), Box("moov", Mvhd(2))), old);
            var tail = Write(@"m\tail.mp4", Cat(GoodMp4(3, 100), new byte[5]), old);
            Ok(ClipIndex.Mp4State(good) == "ok" && ClipIndex.Mp4State(faststartLate) == "ok", "1.18 damaged: a whole MP4 is fine, index first or last");
            Ok(ClipIndex.Mp4State(noMoov) == "damaged", "1.18 damaged: no index (the save stopped before it was written)");
            Ok(ClipIndex.Mp4State(cut) == "damaged", "1.18 damaged: cut short inside the picture data");
            Ok(ClipIndex.Mp4State(empty) == "damaged" && ClipIndex.Mp4State(junk) == "damaged" && ClipIndex.Mp4State(notMp4) == "damaged" && ClipIndex.Mp4State(tail) == "damaged", "1.18 damaged: empty, junk, no ftyp first, stray bytes at the end");
            Ok(ClipIndex.Mp4State(Path.Combine(dir, "nope.mp4")) == null, "1.18 damaged: a missing file is unknown, not damaged");
            // 64-bit box sizes (big sessions) and a last box that runs to the end (size 0)
            var big = new byte[16]; big[3] = 1; Encoding.ASCII.GetBytes("mdat").CopyTo(big, 4); long n64 = 16 + 64; for (int i = 0; i < 8; i++) big[8 + i] = (byte)(n64 >> (56 - 8 * i));
            var wide = Write(@"m\wide.mp4", Cat(Box("ftyp", new byte[8]), Box("moov", Mvhd(1)), big, new byte[64]), old);
            var toEnd = Cat(Box("ftyp", new byte[8]), Box("moov", Mvhd(1)), new byte[] { 0, 0, 0, 0 }, Encoding.ASCII.GetBytes("mdat"), new byte[50]);
            var zero = Write(@"m\zero.mp4", toEnd, old);
            Ok(ClipIndex.Mp4State(wide) == "ok" && ClipIndex.Mp4State(zero) == "ok", "1.18 damaged: 64-bit sizes and a box to the end of the file are fine");
            var now = DateTime.Now;
            Ok(ClipIndex.IsDamaged("damaged", now.AddMinutes(-5), now) && !ClipIndex.IsDamaged("damaged", now.AddSeconds(-30), now) && !ClipIndex.IsDamaged("ok", now.AddDays(-1), now) && !ClipIndex.IsDamaged(null, now.AddDays(-1), now), "1.18 damaged: never a clip from the last 2 minutes (still being saved), never an unreadable one");
            // a file open for writing (the recorder) can still be checked
            using (var w = new FileStream(Path.Combine(dir, @"m\open.mp4"), FileMode.Create, FileAccess.Write, FileShare.Read)) { var g = GoodMp4(1, 10); w.Write(g, 0, g.Length); w.Flush(); Ok(ClipIndex.Mp4State(Path.Combine(dir, @"m\open.mp4")) == "ok", "1.18 damaged: a file another program has open is still read"); }
            Ok(Mp4.Duration(good) > 7.9 && Mp4.Duration(good) < 8.1, "1.18 test files: the made-up MP4 has its 8 s length");
        }

        static void Settings()
        {
            var d = Path.Combine(dir, "data"); Directory.CreateDirectory(d);
            File.WriteAllText(Path.Combine(d, "clips.json"), "{\"Seconds\":60,\"KeepDays\":30,\"Favorites\":[\"x.mp4\"]}");   // a 1.17 file: no LibrarySort
            var s = ClipSettings.Load();
            Ok(s.LibrarySort == "new" && s.Seconds == 60 && s.KeepDays == 30 && s.IsFavorite("x.mp4") && s.Highlights == "off", "1.18 settings: a file from 1.17 loads, sort is newest first");
            s.LibrarySort = "long"; s.Save();
            Ok(ClipSettings.Load().LibrarySort == "long" && File.ReadAllText(Path.Combine(d, "clips.json")).Contains("\"LibrarySort\":\"long\""), "1.18 settings: the sort order is remembered");
            File.WriteAllText(Path.Combine(d, "clips.json"), "{\"LibrarySort\":\"sideways\"}");
            Ok(ClipIndex.NormalizeSort(ClipSettings.Load().LibrarySort) == "new", "1.18 settings: a strange sort order falls back to newest first");
            File.Delete(Path.Combine(d, "clips.json"));
        }

        // ---- what was there before 1.18 still works (these had no tests in the repo)
        static void Older()
        {
            var now = new DateTime(2026, 12, 22, 12, 0, 0);
            Ok(ClipIndex.Matches("boss pixel", "Boss fight", "Pixel Kart", null) && !ClipIndex.Matches("boss racing", "Boss fight", "Pixel Kart") && ClipIndex.Matches("", "x") && ClipIndex.Matches("ecran", "Écran"), "1.12 search: every word, accents ignored");
            Ok(ClipIndex.InRange(now.AddHours(-3), "today", now) && !ClipIndex.InRange(now.AddDays(-1), "today", now) && ClipIndex.InRange(now.AddDays(-6), "week", now) && !ClipIndex.InRange(now.AddDays(-8), "week", now) && ClipIndex.InRange(now.AddYears(-3), "all", now), "1.12 date filter");
            var root = Path.Combine(dir, "lib");
            Ok(ClipIndex.GameOf(Path.Combine(root, @"Pixel Kart\a.mp4"), root) == "Pixel Kart" && ClipIndex.GameOf(Path.Combine(root, "b.mp4"), root) == ClipIndex.Other, "1.12 game of a clip: its folder");
            Ok(ClipIndex.DiscordMB(25) == 25 && ClipIndex.DiscordMB(7) == 10, "1.12 Discord sizes");
            var files = new[] { Tuple.Create("old", 10L, now.AddDays(-100)), Tuple.Create("fav", 10L, now.AddDays(-200)), Tuple.Create("new", 10L, now.AddDays(-1)) };
            var go = ClipIndex.Cleanup(files, 0, 90, p => p == "fav", now);
            Ok(go.Count == 1 && go[0] == "old", "1.16 keep clips: only old non-favourites go");
            var a = Write(@"rec\a.mp4", GoodMp4(1, 10), now); var b = Write(@"rec\b.mp4", GoodMp4(1, 10), now);
            var binned = new List<string>();
            var r = ClipIndex.Recycle(new[] { a, b, Path.Combine(dir, @"rec\gone.mp4") }, f => binned.Add(f), null);   // a stand-in for the Recycle Bin
            Ok(r.Count == 2 && binned.Count == 2 && r.Failed.Count == 1, "1.12 several to the Recycle Bin (stand-in): the missing one is reported");
            string err; var ren = ClipOps.Rename(a, "Big play", out err);
            Ok(ren != null && Path.GetFileName(ren) == "Big play.mp4" && File.Exists(ren) && !File.Exists(a), "1.2 rename");
            Ok(ClipOps.Rename(ren, "bad:name", out err) == null && err.Contains("can't contain"), "1.2 rename: bad characters are refused");
        }

        static void Versions()
        {
            var fv = FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location).FileVersion;
            Ok(WhatsNew.Notes[0].Item1 == Program.Version && fv == Program.Version + ".0.0", "1.18 version: " + Program.Version + ", file version " + fv + ", What's new has it first");
        }

        // ---- the main window in --snap mode on made-up clips: sort order, day headers, damaged rows, status.json library
        static object Field(object o, string name) { return o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o); }
        static object Call(object o, string name) { return o.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null).Invoke(o, null); }
        static void Window()
        {
            var clips = Path.Combine(dir, "lib"); var data = Path.Combine(dir, "data"); Directory.CreateDirectory(data);
            try { Directory.Delete(clips, true); } catch { }
            var now = DateTime.Now; var today = now.Date.AddHours(Math.Min(now.Hour, 1));
            Write(@"lib\Test Arena\Test Arena 2026-12-22 10-00-00.mp4", GoodMp4(6, 2000), today);
            Write(@"lib\Test Arena\Boss fight.mp4", GoodMp4(30, 9000), today.AddDays(-1));
            Write(@"lib\Pixel Kart\Pixel Kart 2026-12-20 10-00-00.mp4", GoodMp4(12, 500), today.AddDays(-2));
            var broken = Write(@"lib\Pixel Kart\Pixel Kart 2026-12-19 10-00-00.mp4", Cat(Box("ftyp", new byte[8]), Box("mdat", new byte[7000])), today.AddDays(-3));
            Write(@"lib\Pixel Kart\Pixel Kart 2026-12-22 23-59-00.mp4", Cat(Box("ftyp", new byte[8]), Box("mdat", new byte[100])), now);   // being saved right now
            var fake = Path.Combine(dir, "not-ffmpeg.exe"); File.WriteAllBytes(fake, new byte[0]);   // never run: snap mode makes no thumbnails
            var js = new JavaScriptSerializer();
            File.WriteAllText(Path.Combine(data, "clips.json"), js.Serialize(new Dictionary<string, object> { { "Folder", clips }, { "FfmpegPath", fake }, { "Look", "dark" }, { "LibrarySort", "new" } }));
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_FREEBYTES", "3200000000");
            Snap.On = true; ClipSettings.Frozen = true;
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            // the theme names this exe's assembly (HallowClips); in the test exe the same classes live in ClipsTests
            string xaml; using (var rs = typeof(Program).Assembly.GetManifestResourceStream("HallowClips.Theme.xaml")) using (var rd = new StreamReader(rs)) xaml = rd.ReadToEnd();
            xaml = Accent.Themed(xaml).Replace("assembly=HallowClips", "assembly=" + typeof(Program).Assembly.GetName().Name);
            using (var m = new MemoryStream(Encoding.UTF8.GetBytes(xaml))) { app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add((ResourceDictionary)System.Windows.Markup.XamlReader.Load(m)); }
            var w = new MainWindow(true);
            var S = (ClipSettings)Field(w, "S");
            Func<List<string>> names = () => ((System.Collections.IList)Field(w, "rowsShown")).Cast<Tuple<System.Windows.Controls.Border, FileInfo>>().Select(t => Path.GetFileNameWithoutExtension(t.Item2.Name)).ToList();
            Func<List<string>> headers = () => ((StackPanel)Field(w, "clipsList")).Children.OfType<TextBlock>().Select(t => t.Text).ToList();
            var n0 = names();
            Ok(n0.Count == 5 && n0[0] == "Pixel Kart 2026-12-22 23-59-00" && n0[1] == "Test Arena 2026-12-22 10-00-00" && n0[2] == "Boss fight", "1.18 window: newest first (" + string.Join(", ", n0) + ")");
            var h0 = headers();
            Ok(h0.Count >= 4 && h0[0] == "TODAY" && h0[1] == "YESTERDAY", "1.18 window: day headers (" + string.Join(", ", h0) + ")");
            S.LibrarySort = "long"; Call(w, "FillClips");
            var n1 = names();
            Ok(n1[0] == "Boss fight" && n1[1] == "Pixel Kart 2026-12-20 10-00-00" && headers().Count == 0, "1.18 window: longest first, no day headers (" + string.Join(", ", n1) + ")");
            S.LibrarySort = "name"; Call(w, "FillClips");
            Ok(names()[0] == "Boss fight", "1.18 window: by name uses the shown name (Boss fight before Pixel Kart)");
            S.LibrarySort = "new"; Call(w, "FillClips");
            // the damaged row says so; the one being saved doesn't
            var rows = ((System.Collections.IList)Field(w, "rowsShown")).Cast<Tuple<System.Windows.Controls.Border, FileInfo>>().ToList();
            Func<System.Windows.Controls.Border, string> text = b => string.Join("|", Texts(b));
            var brokenRow = rows.First(r => r.Item2.FullName == broken); var savingRow = rows[0];
            Ok(text(brokenRow.Item1).Contains("Damaged") && !text(savingRow.Item1).Contains("Damaged") && !text(rows[1].Item1).Contains("Damaged"), "1.18 window: only the damaged clip is marked");
            Ok(rows.All(r => r.Item1.Focusable), "1.18 window: every row can take the keyboard focus");
            var space = (TextBlock)Field(w, "spaceText");
            Ok(space.Visibility == Visibility.Visible && space.Text.Contains("3.2 GB"), "1.18 window: the low space line shows (" + space.Text + ")");
            // status.json: additive library block + damaged per clip
            var st = js.Deserialize<Dictionary<string, object>>((string)Call(w, "StatusJson"));
            var lib = st["library"] as Dictionary<string, object>;
            Ok(lib != null && Convert.ToInt32(lib["clips"]) == 5 && Convert.ToInt32(lib["damaged"]) == 1 && Convert.ToInt64(lib["freeBytes"]) == 3200000000 && (string)lib["space"] == "low" && (string)lib["sort"] == "new" && Convert.ToInt64(lib["bytes"]) > 18000, "1.18 status: library (clips, bytes, favorites, damaged, freeBytes, space, sort)");
            var sc = ((System.Collections.ArrayList)st["clips"]).Cast<Dictionary<string, object>>().ToList();
            Ok(sc.Count == 5 && sc.Count(c => (bool)c["damaged"]) == 1 && (bool)sc.First(c => (string)c["file"] == broken)["damaged"], "1.18 status: clips[].damaged");
            Ok(st.ContainsKey("lastSave") && st.ContainsKey("highlights") && st.ContainsKey("pausedFor") && st.ContainsKey("trayHosted") && sc.All(c => c.ContainsKey("favorite") && c.ContainsKey("durationSec")), "1.18 status: older fields still there");
            Environment.SetEnvironmentVariable("HALLOWCLIPS_TEST_FREEBYTES", "90000000000");
            Call(w, "UpdateState");
            Ok(space.Visibility == Visibility.Collapsed, "1.18 window: no low space line with room");
            st = js.Deserialize<Dictionary<string, object>>((string)Call(w, "StatusJson"));
            Ok((string)((Dictionary<string, object>)st["library"])["space"] == "ok", "1.18 status: space ok with room");
            // 1.20, the Graphite look: neutral greys, both pages one click away with an icon and a name, everything beside the title at the
            // smallest window - with an update waiting too
            var greys = new[] { "Bg", "Panel", "PanelHi", "Line", "Text", "Muted" }.Select(k => ((System.Windows.Media.SolidColorBrush)app.FindResource(k)).Color).ToList();
            Ok(greys.All(x => x.G >= x.R && Math.Max(x.G, x.B) - x.R <= 20), "1.20 look: the greys are neutral, no purple tint");
            var clipsBtn = (System.Windows.Controls.Primitives.ToggleButton)Field(w, "clipsTab"); var setBtn = (System.Windows.Controls.Primitives.ToggleButton)Field(w, "settingsTab"); var head = (TextBlock)Field(w, "pageTitle");
            Ok(Icons.Get(Icons.ForLabel(clipsBtn.Content as string)) != null && Icons.Get(Icons.ForLabel(setBtn.Content as string)) != null, "1.20 look: both pages have an icon");
            var click = new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent);
            setBtn.RaiseEvent(click); Ok(head.Text == "Settings" && ((FrameworkElement)Field(w, "settingsPanel")).Visibility == Visibility.Visible && setBtn.IsChecked == true && clipsBtn.IsChecked == false, "1.20 look: the gear opens Settings");
            ((Button)Field(w, "updateBtn")).Content = "Update to v1.20.1"; ((Button)Field(w, "updateBtn")).Visibility = Visibility.Visible; w.GetType().GetMethod("FitTop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w, new object[] { w.MinWidth });
            Snap.Save(w, Path.Combine(dir, "smallest.png"), w.MinWidth, w.MinHeight);
            var bar = (FrameworkElement)setBtn.Parent; var hd = (FrameworkElement)bar.Parent; var titleEnd = head.TranslatePoint(new Point(head.ActualWidth, 0), hd).X; var firstX = ((Button)Field(w, "updateBtn")).TranslatePoint(new Point(0, 0), hd).X; var lastX = setBtn.TranslatePoint(new Point(setBtn.ActualWidth, 0), hd).X;
            Ok(head.ActualWidth > 20 && firstX > titleEnd && lastX <= hd.ActualWidth + 0.5, "1.20 look: the title, Update and every button fit at the smallest window (" + Math.Round(titleEnd) + " < " + Math.Round(firstX) + ", " + Math.Round(lastX) + " of " + Math.Round(hd.ActualWidth) + ")");
            clipsBtn.RaiseEvent(click); Ok(head.Text == "Clips" && ((FrameworkElement)Field(w, "clipsPage")).Visibility == Visibility.Visible && clipsBtn.IsChecked == true, "1.20 look: the film icon goes back to the clips");
            // (not closed: Close() would run Quit, which shuts the test Application down)
        }
        static IEnumerable<string> Texts(DependencyObject d)
        {
            var tb = d as TextBlock; if (tb != null && tb.Text != null) yield return tb.Text;
            foreach (var c in LogicalTreeHelper.GetChildren(d)) { var cd = c as DependencyObject; if (cd != null) foreach (var t in Texts(cd)) yield return t; }
        }
    }
}
