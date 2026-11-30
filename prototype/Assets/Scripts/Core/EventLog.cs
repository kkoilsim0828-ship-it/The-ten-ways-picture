using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OxSearch.Core
{
    /// <summary>시제품기획서 3절의 사건 기록 한 줄.</summary>
    public readonly struct LogEntry
    {
        public LogEntry(double time, string chapter, string name, string detail)
        {
            Time = time;
            Chapter = chapter;
            Name = name;
            Detail = detail ?? string.Empty;
        }

        /// <summary>장 시작 후 경과 시간(초). 앱이 내려가 있던 시간은 포함하지 않는다.</summary>
        public double Time { get; }
        public string Chapter { get; }
        public string Name { get; }
        public string Detail { get; }
    }

    /// <summary>시험 중 사건을 모아 두었다가 CSV로 내보낸다.</summary>
    public sealed class EventLog
    {
        private readonly List<LogEntry> entries = new List<LogEntry>();

        public IReadOnlyList<LogEntry> Entries => entries;

        public void Add(double time, string chapter, string name, string detail = "")
        {
            entries.Add(new LogEntry(time, chapter, name, detail));
        }

        public void Clear()
        {
            entries.Clear();
        }

        public string ToCsv()
        {
            var sb = new StringBuilder();
            sb.Append("time,chapter,event,detail\n");
            foreach (var e in entries)
            {
                sb.Append(e.Time.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                  .Append(Escape(e.Chapter)).Append(',')
                  .Append(Escape(e.Name)).Append(',')
                  .Append(Escape(e.Detail)).Append('\n');
            }
            return sb.ToString();
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            bool needsQuote = value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0;
            if (!needsQuote) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
