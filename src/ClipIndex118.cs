// Hallow Clips - v1.18: the library gets a sort order (newest, oldest, biggest, longest, name), day headers, keyboard keys,
// a low disk space warning and damaged clips (a save cut short by a crash or power cut) marked in the list.
// No WPF here, so the unit tests can use it on its own.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HallowClips
{
    public static partial class ClipIndex
    {
        // ---- sort order (Settings file: LibrarySort). Ties are broken newest first, so the list never jumps around.
        public static readonly string[] Sorts = { "new", "old", "big", "long", "name" };
        public static string SortName(string s)
        {
            switch (NormalizeSort(s))
            {
                case "old": return "Oldest first";
                case "big": return "Biggest first";
                case "long": return "Longest first";
                case "name": return "By name";
                default: return "Newest first";
            }
        }
        public static string NormalizeSort(string s) { return Sorts.Contains(s ?? "") ? s : "new"; }
        public static List<T> Sort<T>(IEnumerable<T> clips, string sort, Func<T, DateTime> time, Func<T, long> size, Func<T, double> length, Func<T, string> name)
        {
            var list = clips.ToList();
            switch (NormalizeSort(sort))
            {
                case "old": return list.OrderBy(time).ToList();
                case "big": return list.OrderByDescending(size).ThenByDescending(time).ToList();
                case "long": return list.OrderByDescending(length).ThenByDescending(time).ToList();
                case "name": return list.OrderBy(c => Fold(name(c) ?? ""), StringComparer.Ordinal).ThenByDescending(time).ToList();
                default: return list.OrderByDescending(time).ToList();
            }
        }
        // day headers only make sense when the list is in time order
        public static bool ByDay(string sort) { var s = NormalizeSort(sort); return s == "new" || s == "old"; }
        // "Today", "Yesterday", a weekday for this week, then "Saturday 12 December" (this year) or "30 November 2025"
        public static string DayLabel(DateTime t, DateTime now, CultureInfo culture)
        {
            var c = culture ?? CultureInfo.CurrentCulture; var d = t.Date; var today = now.Date;
            if (d == today) return "Today";
            if (d == today.AddDays(-1)) return "Yesterday";
            if (d < today && d >= today.AddDays(-6)) return d.ToString("dddd", c);
            if (d.Year == today.Year) return d.ToString("dddd d MMMM", c);
            return d.ToString("d MMMM yyyy", c);
        }

        // ---- keyboard keys in the clip list. key = WPF's Key name ("Delete", "F2", "Return", ...). Returns what to do, or null.
        // Plain letters only without Ctrl / Alt, so Ctrl+Alt+S and friends never land here.
        public static string KeyAction(string key, bool ctrl, bool shift, bool alt, bool selecting)
        {
            if (alt) return null;
            if (ctrl)
            {
                if (key == "F") return "search";
                if (key == "A" && selecting) return "selectall";
                return null;
            }
            switch (key)
            {
                case "Down": return "next";
                case "Up": return "prev";
                case "Home": return "first";
                case "End": return "last";
                case "Return": case "Enter": return "play";
                case "Space": return selecting ? "tick" : "play";
                case "F": return "favorite";
                case "E": return "edit";
                case "D": return "discord";
                case "F2": return "rename";
                case "Delete": return "delete";
                case "Escape": return selecting ? "endselect" : null;
                default: return null;
            }
        }
        public const string KeysHelp = "In the clip list: \u2191 \u2193 move  \u00B7  Enter play  \u00B7  F favourite  \u00B7  E edit  \u00B7  D copy for Discord  \u00B7  F2 rename  \u00B7  Del Recycle Bin  \u00B7  Ctrl+F search";

        // ---- low disk space: under 5 GB free a warning, under 1 GB "full" (a 2 min clip at Best can be several hundred MB)
        public const long LowSpaceBytes = 5L * 1000 * 1000 * 1000, FullSpaceBytes = 1L * 1000 * 1000 * 1000;
        public static string SpaceLevel(long freeBytes)
        {
            if (freeBytes < 0) return "unknown";
            if (freeBytes < FullSpaceBytes) return "full";
            if (freeBytes < LowSpaceBytes) return "low";
            return "ok";
        }
        // the line under the status (null when there's room)
        public static string SpaceWarning(long freeBytes, string drive)
        {
            var lvl = SpaceLevel(freeBytes); var on = string.IsNullOrEmpty(drive) ? "the clips drive" : drive;
            if (lvl == "full") return "Only " + Size(freeBytes) + " free on " + on + " - new clips may not save. Free some space, or set Keep clips or a Space limit (Settings > Storage).";
            if (lvl == "low") return "Disk space is low: " + Size(freeBytes) + " free on " + on + ". Settings > Storage can tidy old clips for you.";
            return null;
        }

        // ---- damaged clips: an MP4 whose save was cut short (crash, power cut, a full disk) has no index (moov) or ends
        // inside a box. "ok", "damaged", or null when it can't be read (locked, gone) - then it's left alone.
        public static string Mp4State(string file)
        {
            try
            {
                using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long end = f.Length, pos = 0; bool moov = false, any = false; var b = new byte[16];
                    if (end < 8) return "damaged";
                    while (pos + 8 <= end)
                    {
                        f.Position = pos; if (f.Read(b, 0, 8) < 8) return "damaged";
                        long size = ((long)b[0] << 24) | ((long)b[1] << 16) | ((long)b[2] << 8) | b[3]; long head = 8;
                        var type = Encoding.ASCII.GetString(b, 4, 4);
                        if (size == 1) { if (f.Read(b, 8, 8) < 8) return "damaged"; size = 0; for (int i = 8; i < 16; i++) size = (size << 8) | b[i]; head = 16; }
                        else if (size == 0) size = end - pos;   // to the end of the file
                        if (size < head || pos + size > end) return "damaged";   // ends inside a box: cut short
                        if (!any && type != "ftyp" && type != "styp") return "damaged";   // not an MP4 from the start
                        any = true; if (type == "moov") moov = true;
                        pos += size;
                    }
                    return moov && pos == end ? "ok" : "damaged";
                }
            }
            catch { return null; }
        }
        // a clip saved in the last 2 minutes may still be being written - never call it damaged
        public static bool IsDamaged(string state, DateTime written, DateTime now) { return state == "damaged" && written < now.AddMinutes(-2); }
    }
}
