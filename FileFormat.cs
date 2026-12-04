using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ledger;

static class FileFormat
{
    public const int MaxItems = 50_000;

    public static bool TryRead(string json, out List<Tx> entries, out Goal goal, out List<Cat> categories, out string error)
    {
        entries = [];
        goal = new Goal();
        categories = Defaults.CopyExpenses();
        error = "";
        try
        {
            var root = JsonNode.Parse(json) as JsonObject;
            if (root is null) { error = "The file is not a JSON object."; return false; }
            if (!TryGoal(root["goal"], out goal, out error)) return false;
            var version = root["v"]?.GetValue<int?>() ?? 0;
            categories = version == 1 ? ReadCats(root["cats"]) : Defaults.CopyExpenses();
            if (categories.Count == 0) { error = "The category list is not valid."; return false; }
            var rows = version == 1 ? root["items"] as JsonArray : root["transactions"] as JsonArray;
            if (rows is null) { error = "The file has no entries."; return false; }
            if (rows.Count > MaxItems) { error = "The file has more than 50,000 entries."; return false; }
            var list = new List<Tx>(rows.Count);
            for (var i = 0; i < rows.Count; i++)
            {
                if (!TryTx(rows[i], rows.Count - i, out var tx))
                {
                    error = $"Entry {i + 1} is not valid.";
                    return false;
                }
                list.Add(tx);
            }
            entries = list;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            error = "The file is not a Ledger file.";
            return false;
        }
    }

    public static string Write(IEnumerable<Tx> entries, Goal goal, IReadOnlyList<Cat> categories)
    {
        var items = new JsonArray();
        foreach (var tx in entries.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt))
        {
            var row = new JsonArray
            {
                tx.Id,
                tx.Kind == "income" ? "i" : "e",
                tx.AmountCents,
                tx.Category,
                tx.Date,
            };
            if (!string.IsNullOrEmpty(tx.Note)) row.Add(tx.Note);
            items.Add(row);
        }
        var root = new JsonObject
        {
            ["v"] = 1,
            ["goal"] = new JsonArray { goal.Name, goal.TargetCents },
            ["items"] = items,
        };
        if (!Defaults.SameExpenses(categories))
        {
            var cats = new JsonArray();
            foreach (var cat in categories) cats.Add(new JsonArray { cat.Id, cat.Label });
            root["cats"] = cats;
        }
        return root.ToJsonString();
    }

    static bool TryGoal(JsonNode? node, out Goal goal, out string error)
    {
        goal = new Goal();
        error = "";
        string? name;
        JsonNode? target;
        if (node is JsonArray array && array.Count >= 2)
        {
            name = array[0]?.ToString();
            target = array[1];
        }
        else if (node is JsonObject obj)
        {
            name = obj["name"]?.ToString();
            target = obj["targetCents"];
        }
        else
        {
            error = "The savings goal is missing.";
            return false;
        }
        var cents = AsInt(target);
        if (cents <= 0 || cents > 999_999_999) { error = "The savings goal is not valid."; return false; }
        var label = (name ?? "").Trim();
        if (label.Length > 40) label = label[..40];
        goal.Name = label.Length == 0 ? "Savings goal" : label;
        goal.TargetCents = cents;
        return true;
    }

    static List<Cat> ReadCats(JsonNode? node)
    {
        if (node is null) return Defaults.CopyExpenses();
        if (node is not JsonArray array || array.Count is 0 or > 24) return [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<Cat>();
        foreach (var row in array)
        {
            string? id;
            string? label;
            if (row is JsonArray pair && pair.Count >= 2)
            {
                id = pair[0]?.ToString();
                label = pair[1]?.ToString();
            }
            else if (row is JsonObject obj)
            {
                id = obj["id"]?.ToString();
                label = obj["label"]?.ToString();
            }
            else return [];
            if (string.IsNullOrEmpty(id) || id.Length > 40 || label is null) return [];
            var name = label.Trim();
            if (name.Length == 0 || name.Length > 40 || !seen.Add(id)) return [];
            list.Add(new Cat { Id = id, Label = name });
        }
        if (!seen.Contains("other")) list.Add(new Cat { Id = "other", Label = "Other" });
        return list;
    }

    static bool TryTx(JsonNode? node, int fallbackStamp, out Tx tx)
    {
        tx = new Tx();
        string? id, kind, category, date, note;
        JsonNode? amount;
        JsonNode? stamp;
        if (node is JsonArray row && row.Count >= 5)
        {
            id = row[0]?.ToString();
            kind = row[1]?.ToString();
            amount = row[2];
            category = row[3]?.ToString();
            date = row[4]?.ToString();
            note = row.Count > 5 ? row[5]?.ToString() ?? "" : "";
            stamp = null;
        }
        else if (node is JsonObject obj)
        {
            id = obj["id"]?.ToString();
            kind = obj["kind"]?.ToString();
            amount = obj["amountCents"];
            category = obj["category"]?.ToString();
            note = obj["note"]?.ToString() ?? "";
            date = obj["date"]?.ToString();
            stamp = obj["createdAt"];
        }
        else return false;

        if (kind == "i") kind = "income";
        if (kind == "e") kind = "expense";
        var cents = AsInt(amount);
        var created = stamp is null ? fallbackStamp : AsLong(stamp);
        if (string.IsNullOrEmpty(id) || id.Length > 80) return false;
        if (kind is not ("income" or "expense")) return false;
        if (cents <= 0 || cents > 999_999_999) return false;
        if (category is null || category.Length > 40) return false;
        if (note.Length > 80) return false;
        if (date is null || !Money.IsDate(date)) return false;
        tx.Id = id;
        tx.Kind = kind;
        tx.AmountCents = cents;
        tx.Category = category;
        tx.Note = note;
        tx.Date = date;
        tx.CreatedAt = created;
        return true;
    }

    static int AsInt(JsonNode? node)
    {
        if (node is not JsonValue value) return 0;
        if (value.TryGetValue<int>(out var i)) return i;
        if (value.TryGetValue<long>(out var l) && l is >= int.MinValue and <= int.MaxValue) return (int)l;
        if (value.TryGetValue<double>(out var d)) return (int)Math.Round(d);
        return 0;
    }

    static long AsLong(JsonNode? node)
    {
        if (node is not JsonValue value) return 0;
        if (value.TryGetValue<long>(out var l)) return l;
        if (value.TryGetValue<int>(out var i)) return i;
        if (value.TryGetValue<double>(out var d)) return (long)d;
        return 0;
    }
}
