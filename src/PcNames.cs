// Lab Reset - computer names. C# 5 / .NET Framework 4.5+ compatible.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace LabReset
{
    // ------------------------------------------------------------------ computer names
    public static class PcNames
    {
        public const string ThisPc = "(This PC)";

        /// <summary>The lab's IPs start with this, followed by the 2-digit PC number (PC 62 = 10.3.3.162).</summary>
        public const string LabPrefix = "10.3.3.1";

        /// <summary>The PC numbers in the lab. Used to fill the list on first start and by "Add lab PCs".</summary>
        public static readonly int[] LabPcNumbers = { 11, 12, 21, 22, 31, 32, 41, 42, 51, 52, 61, 62, 71, 72, 81, 82, 91, 92 };

        public static string LabIp(int number) { return LabPrefix + number.ToString("00"); }

        // ------------------------------------------------------------------ custom names
        /// <summary>Names the teacher gave PCs (e.g. "Front row left"), keyed by IP / computer name. Shown instead of "PC 62".</summary>
        static readonly Dictionary<string, string> custom = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public const int MaxNameLength = 40;

        /// <summary>The custom name of a PC, or null if it has none.</summary>
        public static string GetName(string pc)
        {
            string n;
            lock (custom) return pc != null && custom.TryGetValue(pc, out n) ? n : null;
        }

        /// <summary>Gives a PC a custom name. An empty name (or its default name) goes back to the default, e.g. "PC 62".</summary>
        public static void SetName(string pc, string name)
        {
            if (string.IsNullOrEmpty(pc)) return;
            name = CleanName(name);
            lock (custom)
            {
                if (name.Length == 0 || name == DefaultNumber(pc)) custom.Remove(pc);
                else custom[pc] = name;
            }
        }

        /// <summary>All custom names, for saving.</summary>
        public static List<KeyValuePair<string, string>> AllNames()
        {
            lock (custom) return custom.ToList();
        }

        /// <summary>Trims a name, replaces characters that would break the settings file and cuts it to MaxNameLength.</summary>
        public static string CleanName(string name)
        {
            if (name == null) return "";
            name = Regex.Replace(name, @"[\s|]+", " ").Trim();
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength).TrimEnd() : name;
        }

        public static List<string> LabPcs() { return LabPcNumbers.Select(LabIp).ToList(); }

        static readonly Regex Valid = new Regex(@"^[A-Za-z0-9][A-Za-z0-9\-_.]{0,62}$");
        static readonly Regex Range = new Regex(@"^(.*?)\{(\d{1,6})-(\d{1,6})\}(.*)$");

        static HashSet<string> localIps;

        static HashSet<string> LocalIps()
        {
            if (localIps != null) return localIps;
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "127.0.0.1" };
            try
            {
                foreach (System.Net.IPAddress a in System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()))
                    set.Add(a.ToString());
            }
            catch { }
            localIps = set;
            return set;
        }

        public static bool IsLocal(string pc)
        {
            if (string.IsNullOrWhiteSpace(pc)) return true;
            pc = pc.Trim();
            return pc == ThisPc || pc == "."
                || pc.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || pc.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
                || LocalIps().Contains(pc);
        }

        static bool IsIPv4(string s)
        {
            System.Net.IPAddress ip;
            return Regex.IsMatch(s, @"^\d{1,3}(\.\d{1,3}){3}$") && System.Net.IPAddress.TryParse(s, out ip);
        }

        /// <summary>
        /// The PC's custom name if it was renamed, otherwise the PC number: last 2 digits of a lab IP address (10.3.3.162 -> "PC 62"), or the digits at the end of a name.
        /// Other IP addresses (e.g. another floor's 10.3.3.211 or 10.3.4.62) are shown in full, so they can't be mixed up with lab PCs.
        /// </summary>
        public static string Number(string pc)
        {
            return GetName(pc) ?? DefaultNumber(pc);
        }

        /// <summary>The name a PC has when it isn't renamed: "PC 62", "This PC" or the full address.</summary>
        public static string DefaultNumber(string pc)
        {
            if (pc == ThisPc) return "This PC";
            if (IsIPv4(pc))
            {
                int last = int.Parse(pc.Substring(pc.LastIndexOf('.') + 1));
                string prefix = LabPrefix.Substring(0, LabPrefix.LastIndexOf('.') + 1);
                return pc.StartsWith(prefix) && last >= 100 && last <= 199 ? "PC " + (last % 100).ToString("00") : pc;
            }
            Match m = Regex.Match(pc, @"(\d+)$");
            return m.Success ? "PC " + m.Groups[1].Value : pc;
        }

        /// <summary>Name used in the log and results, e.g. "PC 62 (10.3.3.162)".</summary>
        public static string Display(string pc)
        {
            if (pc == ThisPc || (IsLocal(pc) && !IsIPv4(pc))) return (GetName(pc) ?? "This PC") + " (" + Environment.MachineName + ")";
            string n = Number(pc);
            return n == pc ? pc : n + " (" + pc + ")";
        }

        /// <summary>Expands "LAB-PC{01-30}, ROOM2-5" into individual names.</summary>
        public static List<string> Expand(string input, List<string> errors)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(input)) return result;
            input = Regex.Replace(input, @"\{\s*(\d+)\s*-\s*(\d+)\s*\}", "{$1-$2}");
            foreach (string raw in input.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string tok = raw.Trim().TrimStart('\\');
                var names = new List<string>();
                Match m = Range.Match(tok);
                if (m.Success)
                {
                    int a = int.Parse(m.Groups[2].Value), b = int.Parse(m.Groups[3].Value);
                    if (a > b) { int t = a; a = b; b = t; }
                    if (b - a > 999) { errors.Add(tok + ": range is too large (max 1000 computers)"); continue; }
                    int pad = m.Groups[2].Value.Length;
                    for (int i = a; i <= b; i++)
                        names.Add(m.Groups[1].Value + i.ToString().PadLeft(pad, '0') + m.Groups[4].Value);
                }
                else names.Add(tok);

                // A bare 1-2 digit PC number (62, or a range {11-92}) means that lab PC: 62 -> 10.3.3.162
                for (int k = 0; k < names.Count; k++)
                    if (Regex.IsMatch(names[k], @"^\d{1,2}$")) names[k] = LabIp(int.Parse(names[k]));

                foreach (string raw2 in names)
                {
                    string n = raw2;
                    if (Regex.IsMatch(n, @"^\d+(\.\d+){3}$"))
                    {
                        // IP address: drop leading zeros (10.3.3.062 -> 10.3.3.62) and check each part is 0-255
                        int[] parts = n.Split('.').Select(x => x.Length > 3 ? 999 : int.Parse(x)).ToArray();
                        if (parts.Any(x => x > 255)) { errors.Add(n + ": not a valid IP address"); continue; }
                        n = string.Join(".", parts);
                    }
                    if (!Valid.IsMatch(n)) { errors.Add(n + ": not a valid computer name"); continue; }
                    if (!result.Contains(n, StringComparer.OrdinalIgnoreCase)) result.Add(n);
                }
            }
            return result;
        }
    }
}
