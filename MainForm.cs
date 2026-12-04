namespace Ledger;

sealed class MainForm : Form
{
    readonly Book book;
    DateTime month = new(DateTime.Now.Year, DateTime.Now.Month, 1);
    string filter = "all";
    Tx? undo;

    readonly Label caption = new() { AutoSize = true, ForeColor = Theme.Muted, Text = "Left this month" };
    readonly Label monthLabel = new() { AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Theme.Ink, Margin = new Padding(8, 6, 8, 0) };
    readonly Label balance = new() { AutoSize = true, Font = new Font("Segoe UI", 32, FontStyle.Bold), Margin = new Padding(0, 0, 0, 0) };
    readonly Label incomeLabel = new() { AutoSize = true, Margin = new Padding(0, 4, 28, 0) };
    readonly Label spentLabel = new() { AutoSize = true, Margin = new Padding(0, 4, 28, 0) };
    readonly Label goalLabel = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
    readonly Label goalName = new() { AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), Margin = new Padding(0, 4, 0, 2) };
    readonly Label goalAmount = new() { AutoSize = true, Font = new Font("Segoe UI", 14), Margin = new Padding(0, 0, 0, 10) };
    readonly GoalBar goalBar = new() { Height = 18, Width = 280, Margin = new Padding(0, 6, 0, 14) };
    readonly SpendChart chart = new() { Dock = DockStyle.Fill };
    readonly Panel chartHeader = new() { Dock = DockStyle.Top, Height = 44 };
    readonly FlowLayoutPanel tools = new() { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(0, 4, 0, 8) };
    readonly FlowLayoutPanel actions = new() { Dock = DockStyle.Bottom, Height = 48, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
    readonly ListView list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        GridLines = false,
        HideSelection = false,
        BorderStyle = BorderStyle.None,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
    };
    readonly Button clearSample = new() { Text = "Clear sample", AutoSize = true, Visible = false };
    readonly Button undoButton = new() { Text = "Undo delete", AutoSize = true, Visible = false };

    public MainForm(Book book)
    {
        this.book = book;
        Text = "Ledger";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 820);
        MinimumSize = new Size(920, 680);
        BackColor = Theme.Paper;
        Font = new Font("Segoe UI", 10);
        ForeColor = Theme.Ink;

        list.Columns.Add("Date", 100);
        list.Columns.Add("Type", 110);
        list.Columns.Add("Category", 150);
        list.Columns.Add("Note", 280);
        list.Columns.Add("Amount", 130);
        list.DoubleClick += (_, _) => EditSelected();

        var prev = MakeButton("<", () => { month = month.AddMonths(-1); ShowMonth(); });
        var next = MakeButton(">", () => { month = month.AddMonths(1); ShowMonth(); });
        var monthRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 4),
        };
        monthRow.Controls.Add(prev);
        monthRow.Controls.Add(monthLabel);
        monthRow.Controls.Add(next);

        var numbers = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 8),
        };
        numbers.Controls.Add(caption);
        numbers.Controls.Add(balance);
        var stats = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 0) };
        stats.Controls.Add(incomeLabel);
        stats.Controls.Add(spentLabel);
        stats.Controls.Add(goalLabel);
        numbers.Controls.Add(stats);

        var categories = MakeButton("Categories", EditCategories);
        categories.Dock = DockStyle.Right;
        var spendTitle = new Label
        {
            Text = "Spending",
            Dock = DockStyle.Left,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            AutoSize = false,
            Width = 180,
        };
        chartHeader.Controls.Add(spendTitle);
        chartHeader.Controls.Add(categories);
        var chartCard = Card();
        chartCard.Controls.Add(chart);
        chartCard.Controls.Add(chartHeader);

        var editGoal = MakeButton("Edit goal", EditGoal);
        editGoal.Margin = new Padding(0, 14, 0, 0);
        var goalCard = Card();
        var goalBody = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(8, 4, 8, 8),
            WrapContents = false,
        };
        goalBody.Controls.Add(new Label { Text = "Savings goal", AutoSize = true, ForeColor = Theme.Muted });
        goalBody.Controls.Add(goalName);
        goalBody.Controls.Add(goalAmount);
        goalBody.Controls.Add(goalBar);
        goalBody.Controls.Add(editGoal);
        goalCard.Controls.Add(goalBody);

        var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        middle.Controls.Add(chartCard, 0, 0);
        middle.Controls.Add(goalCard, 1, 0);

        foreach (var control in new Control[]
        {
            FilterButton("all", "All"),
            FilterButton("income", "Income"),
            FilterButton("expense", "Expenses"),
            MakeButton("Export", ExportCsv),
            MakeButton("Import", ImportCsv),
            clearSample,
            undoButton,
        })
            tools.Controls.Add(control);
        foreach (var control in new Control[]
        {
            MakeButton("Add income", () => Add("income")),
            MakeButton("Add expense", () => Add("expense")),
            MakeButton("Edit", EditSelected),
            MakeButton("Delete", DeleteSelected),
            MakeButton("Clear this month", ClearMonth),
        })
            actions.Controls.Add(control);
        clearSample.Click += (_, _) => ClearMonth();
        undoButton.Click += (_, _) => Undo();

        var entries = Card();
        entries.Padding = new Padding(8, 4, 8, 8);
        entries.Controls.Add(list);
        entries.Controls.Add(actions);
        entries.Controls.Add(tools);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(20, 16, 20, 12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        root.Controls.Add(monthRow, 0, 0);
        root.Controls.Add(numbers, 0, 1);
        root.Controls.Add(middle, 0, 2);
        root.Controls.Add(entries, 0, 3);
        Controls.Add(root);
        Resize += (_, _) => SizeColumns();
        ShowMonth();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var button = tools.Controls.Count > 0 ? tools.Controls[0].Height : 32;
        chartHeader.Height = button + 8;
        tools.Height = button + 16;
        actions.Height = button + 16;
        goalBar.Width = Math.Max(160, goalBar.Parent?.ClientSize.Width - 24 ?? 240);
        SizeColumns();
    }

    void ShowMonth()
    {
        var key = Money.MonthKey(month);
        monthLabel.Text = Money.MonthLabel(month);
        var rows = book.InMonth(key).ToList();
        var income = rows.Where(t => t.Kind == "income").Sum(t => t.AmountCents);
        var spent = rows.Where(t => t.Kind == "expense").Sum(t => t.AmountCents);
        var remaining = income - spent;
        balance.Text = Money.Format(remaining);
        balance.ForeColor = remaining < 0 ? Theme.Clay : Theme.Ink;
        incomeLabel.Text = "Income  " + Money.Format(income);
        spentLabel.Text = "Spent  " + Money.Format(spent);
        var toward = Math.Max(0, remaining);
        goalLabel.Text = remaining < 0 ? "Over  " + Money.Format(remaining) : "To goal  " + Money.Format(Math.Max(0, book.Goal.TargetCents - toward));
        goalName.Text = book.Goal.Name;
        goalAmount.Text = Money.Format(book.Goal.TargetCents);
        goalBar.Maximum = Math.Max(1, book.Goal.TargetCents);
        goalBar.Value = Math.Clamp(toward, 0, goalBar.Maximum);
        goalBar.Invalidate();

        chart.Slices.Clear();
        var sums = new Dictionary<string, int>();
        foreach (var tx in rows.Where(t => t.Kind == "expense"))
            sums[tx.Category] = sums.GetValueOrDefault(tx.Category) + tx.AmountCents;
        var index = 0;
        foreach (var pair in sums.OrderByDescending(p => p.Value))
        {
            chart.Slices.Add(new Slice
            {
                Id = pair.Key,
                Label = book.Label("expense", pair.Key),
                Cents = pair.Value,
                Color = Defaults.Palette[index % Defaults.Palette.Length],
            });
            index++;
        }
        chart.Invalidate();

        var visible = rows.Where(t => filter == "all" || t.Kind == filter)
            .OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt).ToList();
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var tx in visible)
        {
            var when = DateTime.ParseExact(tx.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
                .ToString("MMM d", System.Globalization.CultureInfo.GetCultureInfo("en-CA"));
            var item = new ListViewItem(when) { Tag = tx.Id, UseItemStyleForSubItems = false };
            item.SubItems.Add(tx.Kind == "income" ? "Income" : "Expense");
            item.SubItems.Add(book.Label(tx.Kind, tx.Category));
            item.SubItems.Add(tx.Note);
            var amount = item.SubItems.Add(Money.Signed(tx.AmountCents, tx.Kind));
            amount.ForeColor = tx.Kind == "income" ? Theme.Pine : Theme.Ink;
            list.Items.Add(item);
        }
        list.EndUpdate();
        SizeColumns();
        clearSample.Visible = rows.Count > 0 && rows.All(t => t.Id.StartsWith("seed-", StringComparison.Ordinal));
    }

    void Add(string kind)
    {
        using var dialog = new EntryDialog(book, null, kind);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is null) return;
        var tx = dialog.Result;
        book.Entries.Insert(0, tx);
        month = new DateTime(int.Parse(tx.Date[..4]), int.Parse(tx.Date[5..7]), 1);
        Persist();
        ShowMonth();
    }

    void EditSelected()
    {
        var tx = Selected();
        if (tx is null) return;
        using var dialog = new EntryDialog(book, tx);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is null) return;
        var next = dialog.Result;
        tx.Kind = next.Kind;
        tx.AmountCents = next.AmountCents;
        tx.Category = next.Category;
        tx.Note = next.Note;
        tx.Date = next.Date;
        month = new DateTime(int.Parse(tx.Date[..4]), int.Parse(tx.Date[5..7]), 1);
        Persist();
        ShowMonth();
    }

    void DeleteSelected()
    {
        var tx = Selected();
        if (tx is null) return;
        book.Entries.Remove(tx);
        undo = tx;
        undoButton.Visible = true;
        Persist();
        ShowMonth();
    }

    void Undo()
    {
        if (undo is null) return;
        if (book.Entries.All(t => t.Id != undo.Id)) book.Entries.Insert(0, undo);
        undo = null;
        undoButton.Visible = false;
        Persist();
        ShowMonth();
    }

    void ClearMonth()
    {
        var key = Money.MonthKey(month);
        var count = book.InMonth(key).Count();
        if (count == 0) return;
        var answer = MessageBox.Show(this, $"Remove {count} entries from {Money.MonthLabel(month)}? This cannot be undone.", "Ledger", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
        if (answer != DialogResult.OK) return;
        book.Entries.RemoveAll(t => t.Date.StartsWith(key, StringComparison.Ordinal));
        undo = null;
        undoButton.Visible = false;
        Persist();
        ShowMonth();
    }

    void EditCategories()
    {
        using var dialog = new CategoryDialog(book);
        dialog.ShowDialog(this);
        Persist();
        ShowMonth();
    }

    void EditGoal()
    {
        using var dialog = new GoalDialog(book.Goal);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        book.Goal.Name = dialog.GoalName;
        book.Goal.TargetCents = dialog.TargetCents;
        Persist();
        ShowMonth();
    }

    void ExportCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = "ledger-" + Money.Today() + ".csv",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var text = CsvFile.Write(book.Entries, tx => book.Label(tx.Kind, tx.Category));
        File.WriteAllText(dialog.FileName, text, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    void ImportCsv()
    {
        using var dialog = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var parsed = CsvFile.Read(File.ReadAllText(dialog.FileName));
        if (parsed.Rows.Count == 0)
        {
            MessageBox.Show(this, parsed.Errors.FirstOrDefault() ?? "No entries found in that file.", "Ledger");
            return;
        }
        var extra = parsed.Errors.Count > 0 ? "\n\n" + parsed.Errors[0] : "";
        var answer = MessageBox.Show(this, $"Add {parsed.Rows.Count} entries? Rows that match entries already here are not added again.{extra}", "Ledger", MessageBoxButtons.OKCancel);
        if (answer != DialogResult.OK) return;
        var result = book.Import(parsed.Rows);
        var latest = parsed.Rows.Max(t => t.Date)!;
        month = new DateTime(int.Parse(latest[..4]), int.Parse(latest[5..7]), 1);
        Persist();
        ShowMonth();
        var skipped = result.Skipped > 0 ? $" {result.Skipped} not added." : "";
        MessageBox.Show(this, $"Imported {result.Added}.{skipped}", "Ledger");
    }

    Tx? Selected()
    {
        if (list.SelectedItems.Count == 0) return null;
        var id = list.SelectedItems[0].Tag as string;
        return book.Entries.FirstOrDefault(t => t.Id == id);
    }

    void Persist()
    {
        try
        {
            book.Save();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not save ledger.json next to ledger.exe.\n\n" + book.Path + "\n\n" + ex.Message, "Ledger", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    Button FilterButton(string value, string text)
    {
        var button = MakeButton(text, () => { filter = value; ShowMonth(); });
        return button;
    }

    static Button MakeButton(string text, Action click)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 32,
            Padding = new Padding(8, 2, 8, 2),
            Margin = new Padding(0, 0, 8, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Surface,
            ForeColor = Theme.Ink,
        };
        button.FlatAppearance.BorderColor = Theme.Line;
        button.Click += (_, _) => click();
        return button;
    }

    static Panel Card() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Surface,
        Padding = new Padding(12),
        Margin = new Padding(0, 0, 12, 12),
    };

    void SizeColumns()
    {
        if (list.Columns.Count < 5 || list.ClientSize.Width < 80) return;
        var scale = Math.Max(1f, DeviceDpi / 96f);
        int WidthOf(int value) => (int)Math.Round(value * scale);
        list.Columns[0].Width = WidthOf(88);
        list.Columns[1].Width = WidthOf(100);
        list.Columns[2].Width = WidthOf(130);
        list.Columns[4].Width = WidthOf(120);
        var used = list.Columns[0].Width + list.Columns[1].Width + list.Columns[2].Width + list.Columns[4].Width;
        list.Columns[3].Width = Math.Max(WidthOf(140), list.ClientSize.Width - used - 8);
    }
}
