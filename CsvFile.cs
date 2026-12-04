using System.Globalization;
using System.Text;

namespace Ledger;

static class CsvFile
{
    public static string Write(IEnumerable<Tx> entries, Func<Tx, string> label)
    {
        var builder = new StringBuilder();
        builder.Append('\uFEFF');
        builder.Append("date,type,amount,category,note\r\n");
        foreach (var tx in entries.OrderBy(t => t.Date).ThenBy(t => t.CreatedAt))
        {
            builder.Append(Cell(tx.Date)).Append(',');
            builder.Append(Cell(tx.Kind)).Append(',');
            builder.Append(Cell(Money.Input(tx.AmountCents))).Append(',');
            builder.Append(Cell(label(tx))).Append(',');
            builder.Append(Cell(tx.Note)).Append("\r\n");
        }
        return builder.ToString();
    }

    public static (List<Tx> Rows, List<string> Errors) Read(string text)
    {
        var records = Parse(text.TrimStart('\uFEFF'));
        var errors = new List<string>();
        if (records.Count == 0) return ([], ["The file is empty."]);
        var header = records[0].Select(c => c.Trim().ToLowerInvariant()).ToList();
        int Col(string name) => header.IndexOf(name);
        if (new[] { "date", "type", "amount", "category", "note" }.Any(name => Col(name) < 0))
            return ([], ["The first row must be date, type, amount, category, note."]);
        var rows = new List<Tx>();
        var limit = Math.Min(records.Count, 5001);
        if (records.Count > 5001) errors.Add("Only the first 5000 entries were read.");
        for (var line = 1; line < limit; line++)
        {
            var record = records[line];
            string CellAt(string name)
            {
                var index = Col(name);
                return index >= 0 && index < record.Count ? record[index].Trim() : "";
            }
            var date = CellAt("date");
            var type = CellAt("type").ToLowerInvariant();
            var kind = type is "income" or "i" ? "income" : type is "expense" or "e" ? "expense" : null;
            if (!Money.IsDate(date) || kind is null || !Money.TryParse(CellAt("amount"), out var cents))
            {
                if (errors.Count < 8) errors.Add($"Line {line + 1} could not be read.");
                continue;
            }
            var category = CellAt("category");
            if (category.Length > 40) category = category[..40];
            var note = CellAt("note");
            rows.Add(new Tx
            {
                Kind = kind,
                AmountCents = cents,
                Category = category.Length == 0 ? "Other" : category,
                Note = note,
                Date = date,
            });
        }
        return (rows, errors);
    }

    static string Cell(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    static List<List<string>> Parse(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                    else quoted = false;
                }
                else cell.Append(ch);
                continue;
            }
            if (ch == '"') { quoted = true; continue; }
            if (ch == ',') { row.Add(cell.ToString()); cell.Clear(); continue; }
            if (ch is '\n' or '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString());
                cell.Clear();
                if (row.Any(value => value.Trim().Length > 0)) rows.Add(row);
                row = [];
                continue;
            }
            cell.Append(ch);
        }
        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            if (row.Any(value => value.Trim().Length > 0)) rows.Add(row);
        }
        return rows;
    }
}
