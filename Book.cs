using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ledger;

sealed class Book
{
    public List<Tx> Entries { get; } = [];
    public Goal Goal { get; } = new();
    public List<Cat> Categories { get; } = [];
    public string Path { get; }

    Book(string path) => Path = path;

    public static Book Open(string path)
    {
        var book = new Book(path);
        if (!File.Exists(path))
        {
            book.Entries.AddRange(Defaults.Seed(DateTime.Now));
            book.Goal.Name = "Emergency fund";
            book.Goal.TargetCents = 280000;
            book.Categories.AddRange(Defaults.CopyExpenses());
            book.Save();
            return book;
        }
        var json = File.ReadAllText(path);
        if (!FileFormat.TryRead(json, out var entries, out var goal, out var cats, out var error))
            throw new InvalidDataException(error);
        book.Entries.AddRange(entries);
        book.Goal.Name = goal.Name;
        book.Goal.TargetCents = goal.TargetCents;
        book.Categories.AddRange(cats);
        return book;
    }

    public void Save()
    {
        var json = FileFormat.Write(Entries, Goal, Categories);
        var dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = Path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, Path, overwrite: true);
    }

    public IEnumerable<Tx> InMonth(string month) =>
        Entries.Where(t => t.Date.StartsWith(month, StringComparison.Ordinal));

    public string Label(string kind, string id)
    {
        var list = kind == "income" ? Defaults.Income : Categories.Cast<Cat>();
        return list.FirstOrDefault(c => c.Id == id)?.Label ?? id;
    }

    public IReadOnlyList<Cat> CategoriesFor(string kind) =>
        kind == "income" ? Defaults.Income : Categories;

    public string? AddCategory(string raw)
    {
        var name = raw.Trim();
        if (name.Length == 0) return "Enter a category name.";
        if (name.Length > 40) name = name[..40];
        if (Categories.Any(c => c.Label.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return "That category already exists.";
        if (Categories.Count >= 24) return "You can have up to 24 spending categories.";
        var id = Slug(name, Categories.Select(c => c.Id).ToHashSet(StringComparer.Ordinal));
        var row = new Cat { Id = id, Label = name };
        var other = Categories.FindIndex(c => c.Id == "other");
        if (other >= 0) Categories.Insert(other, row);
        else Categories.Add(row);
        return null;
    }

    public string? RemoveCategory(string id)
    {
        if (id == "other") return "Other stays so entries always have a category.";
        if (Entries.Any(t => t.Kind == "expense" && t.Category == id))
            return "This category still has entries.";
        Categories.RemoveAll(c => c.Id == id);
        return null;
    }

    public (int Added, int Skipped) Import(IReadOnlyList<Tx> rows)
    {
        var seen = new HashSet<string>(Entries.Select(Key));
        var added = 0;
        var skipped = 0;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var index = 0;
        foreach (var row in rows)
        {
            var note = row.Note.Trim();
            if (note.Length > 80) note = note[..80];
            var category = Match(row.Kind, row.Category);
            if (category is null && row.Kind == "expense")
            {
                var name = row.Category.Trim();
                if (name.Length > 40) name = name[..40];
                if (name.Length == 0) { skipped++; continue; }
                category = Match("expense", name);
                if (category is null)
                {
                    if (Categories.Count >= 24) category = "other";
                    else
                    {
                        var message = AddCategory(name);
                        category = message is null ? Match("expense", name) : "other";
                    }
                }
            }
            if (category is null) { skipped++; continue; }
            var tx = new Tx
            {
                Kind = row.Kind,
                AmountCents = row.AmountCents,
                Category = category,
                Note = note,
                Date = row.Date,
            };
            if (!seen.Add(Key(tx))) { skipped++; continue; }
            tx.Id = Guid.NewGuid().ToString();
            tx.CreatedAt = now + index++;
            Entries.Insert(0, tx);
            added++;
        }
        return (added, skipped);
    }

    string? Match(string kind, string raw)
    {
        var value = raw.Trim();
        var list = CategoriesFor(kind);
        var found = list.FirstOrDefault(c =>
            c.Id.Equals(value, StringComparison.OrdinalIgnoreCase) ||
            c.Label.Equals(value, StringComparison.OrdinalIgnoreCase));
        return found?.Id;
    }

    static string Key(Tx tx) =>
        string.Join('\u0000', tx.Kind, tx.AmountCents.ToString(CultureInfo.InvariantCulture), tx.Category, tx.Note.Trim().ToLowerInvariant(), tx.Date);

    static string Slug(string label, HashSet<string> taken)
    {
        var folded = label.Trim().ToLowerInvariant();
        var builder = new StringBuilder();
        foreach (var ch in folded)
        {
            if (char.IsLetterOrDigit(ch)) builder.Append(ch);
            else if (char.IsWhiteSpace(ch) || ch == '-') builder.Append('-');
        }
        var text = Regex.Replace(builder.ToString(), "-{2,}", "-").Trim('-');
        if (text.Length > 24) text = text[..24].Trim('-');
        if (text.Length == 0) text = "category";
        var id = text;
        var n = 2;
        while (!taken.Add(id))
        {
            var suffix = "-" + n.ToString(CultureInfo.InvariantCulture);
            id = (text.Length + suffix.Length > 40 ? text[..Math.Max(1, 40 - suffix.Length)] : text) + suffix;
            n++;
        }
        return id;
    }
}
