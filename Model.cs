namespace Ledger;

sealed class Tx
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "expense";
    public int AmountCents { get; set; }
    public string Category { get; set; } = "";
    public string Note { get; set; } = "";
    public string Date { get; set; } = "";
    public long CreatedAt { get; set; }
}

sealed class Goal
{
    public string Name { get; set; } = "Savings goal";
    public int TargetCents { get; set; } = 280000;
}

sealed class Cat
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
}

sealed class Slice
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public int Cents { get; set; }
    public Color Color { get; set; }
}

static class Defaults
{
    public static readonly Cat[] Expenses =
    [
        new() { Id = "housing", Label = "Housing" },
        new() { Id = "groceries", Label = "Groceries" },
        new() { Id = "transport", Label = "Transport" },
        new() { Id = "dining", Label = "Dining" },
        new() { Id = "utilities", Label = "Utilities" },
        new() { Id = "health", Label = "Health" },
        new() { Id = "other", Label = "Other" },
    ];

    public static readonly Cat[] Income =
    [
        new() { Id = "salary", Label = "Salary" },
        new() { Id = "freelance", Label = "Freelance" },
        new() { Id = "other", Label = "Other" },
    ];

    public static readonly Color[] Palette =
    [
        Color.FromArgb(23, 99, 69),
        Color.FromArgb(61, 107, 88),
        Color.FromArgb(138, 98, 50),
        Color.FromArgb(143, 56, 40),
        Color.FromArgb(62, 85, 80),
        Color.FromArgb(107, 79, 58),
        Color.FromArgb(125, 116, 104),
    ];

    public static List<Cat> CopyExpenses() => Expenses.Select(c => new Cat { Id = c.Id, Label = c.Label }).ToList();

    public static bool SameExpenses(IReadOnlyList<Cat> cats)
    {
        if (cats.Count != Expenses.Length) return false;
        for (var i = 0; i < Expenses.Length; i++)
        {
            if (cats[i].Id != Expenses[i].Id || cats[i].Label != Expenses[i].Label) return false;
        }
        return true;
    }

    public static List<Tx> Seed(DateTime now)
    {
        var y = now.Year;
        var m = now.Month;
        var t0 = new DateTimeOffset(y, m, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        string Date(int day) => new DateTime(y, m, day).ToString("yyyy-MM-dd");
        Tx Row(string id, string kind, int cents, string cat, string note, int day, int order) => new()
        {
            Id = id,
            Kind = kind,
            AmountCents = cents,
            Category = cat,
            Note = note,
            Date = Date(day),
            CreatedAt = t0 + order,
        };
        return
        [
            Row("seed-pay", "income", 384000, "salary", "Paycheque", 1, 1),
            Row("seed-side", "income", 42000, "freelance", "Weekend project", 3, 2),
            Row("seed-rent", "expense", 145000, "housing", "Rent", 1, 3),
            Row("seed-pass", "expense", 12800, "transport", "Monthly pass", 1, 4),
            Row("seed-market", "expense", 12763, "groceries", "Market", 2, 5),
            Row("seed-hydro", "expense", 7840, "utilities", "Hydro", 2, 6),
            Row("seed-net", "expense", 8500, "utilities", "Internet", 3, 7),
            Row("seed-store", "expense", 6418, "groceries", "Corner store", 4, 8),
            Row("seed-dinner", "expense", 4280, "dining", "Dinner out", 4, 9),
            Row("seed-pharm", "expense", 2315, "health", "Pharmacy", 4, 10),
            Row("seed-lunch", "expense", 1840, "dining", "Lunch", 5, 11),
        ];
    }
}
