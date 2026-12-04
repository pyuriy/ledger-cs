namespace Ledger;

sealed class EntryDialog : Form
{
    public Tx? Result { get; private set; }

    readonly Book book;
    readonly Tx? editing;
    readonly TextBox amount = new();
    readonly ComboBox category = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox note = new();
    readonly DateTimePicker date = new();
    readonly Label preview = new() { AutoSize = true, ForeColor = Theme.Muted };
    readonly Button income = new() { Text = "Income", AutoSize = true };
    readonly Button expense = new() { Text = "Expense", AutoSize = true };
    string kind;

    public EntryDialog(Book book, Tx? editing, string defaultKind = "expense")
    {
        this.book = book;
        this.editing = editing;
        kind = editing?.Kind ?? defaultKind;
        Text = editing is null
            ? (kind == "income" ? "Add income" : "Add expense")
            : "Edit entry";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 420);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);
        Padding = new Padding(16);

        amount.Width = 360;
        note.Width = 360;
        category.Width = 360;
        date.Width = 180;
        date.Format = DateTimePickerFormat.Custom;
        date.CustomFormat = "yyyy-MM-dd";
        if (editing is not null && Money.IsDate(editing.Date))
            date.Value = DateTime.ParseExact(editing.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        amount.Text = editing is null ? "" : Money.Input(editing.AmountCents);
        note.Text = editing?.Note ?? "";

        income.Click += (_, _) => SetKind("income");
        expense.Click += (_, _) => SetKind("expense");
        amount.TextChanged += (_, _) => UpdatePreview();
        date.ValueChanged += (_, _) => UpdatePreview();

        var save = new Button { Text = editing is null ? "Add" : "Save", DialogResult = DialogResult.None, Width = 120, Height = 36 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 120, Height = 36 };
        save.Click += (_, _) => Submit();
        AcceptButton = save;
        CancelButton = cancel;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoSize = false };
        layout.RowCount = 8;
        layout.Controls.Add(Row(income, expense));
        layout.Controls.Add(LabelOf("Amount"));
        layout.Controls.Add(amount);
        layout.Controls.Add(LabelOf("Category"));
        layout.Controls.Add(category);
        layout.Controls.Add(LabelOf("Note"));
        layout.Controls.Add(note);
        layout.Controls.Add(LabelOf("Date"));
        var bottom = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        bottom.Controls.Add(date);
        layout.Controls.Add(bottom);
        layout.Controls.Add(preview);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, Height = 48 };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(layout);
        Controls.Add(buttons);
        SetKind(kind);
        UpdatePreview();
    }

    void SetKind(string next)
    {
        kind = next;
        income.BackColor = kind == "income" ? Theme.Pine : Theme.Paper;
        income.ForeColor = kind == "income" ? Color.White : Theme.Ink;
        expense.BackColor = kind == "expense" ? Theme.Clay : Theme.Paper;
        expense.ForeColor = kind == "expense" ? Color.White : Theme.Ink;
        var selected = category.SelectedItem is Cat current ? current.Id : editing?.Category;
        category.Items.Clear();
        foreach (var cat in book.CategoriesFor(kind)) category.Items.Add(cat);
        category.DisplayMember = nameof(Cat.Label);
        var match = book.CategoriesFor(kind).FirstOrDefault(c => c.Id == selected);
        category.SelectedItem = match ?? (category.Items.Count > 0 ? category.Items[0] : null);
    }

    void UpdatePreview()
    {
        if (!Money.TryParse(amount.Text, out var cents))
        {
            preview.Text = "";
            return;
        }
        var day = date.Value.ToString("yyyy-MM-dd");
        var month = day[..7];
        var incomeCents = 0;
        var expenseCents = 0;
        foreach (var tx in book.Entries)
        {
            if (editing is not null && tx.Id == editing.Id) continue;
            if (!tx.Date.StartsWith(month, StringComparison.Ordinal)) continue;
            if (tx.Kind == "income") incomeCents += tx.AmountCents;
            else expenseCents += tx.AmountCents;
        }
        if (kind == "income") incomeCents += cents;
        else expenseCents += cents;
        preview.Text = "Remaining would be " + Money.Format(incomeCents - expenseCents);
    }

    void Submit()
    {
        if (!Money.TryParse(amount.Text, out var cents))
        {
            MessageBox.Show(this, "Enter an amount greater than zero, up to $9,999,999.", "Ledger");
            return;
        }
        if (category.SelectedItem is not Cat cat)
        {
            MessageBox.Show(this, "Pick a category.", "Ledger");
            return;
        }
        var day = date.Value.ToString("yyyy-MM-dd");
        if (!Money.IsDate(day))
        {
            MessageBox.Show(this, "Choose a valid date.", "Ledger");
            return;
        }
        Result = new Tx
        {
            Id = editing?.Id ?? Guid.NewGuid().ToString(),
            Kind = kind,
            AmountCents = cents,
            Category = cat.Id,
            Note = note.Text.Trim().Length > 80 ? note.Text.Trim()[..80] : note.Text.Trim(),
            Date = day,
            CreatedAt = editing?.CreatedAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };
        DialogResult = DialogResult.OK;
        Close();
    }

    static Label LabelOf(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(0, 10, 0, 2), Font = new Font("Segoe UI", 9, FontStyle.Bold) };

    static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        foreach (var control in controls) row.Controls.Add(control);
        return row;
    }
}

sealed class CategoryDialog : Form
{
    readonly Book book;
    readonly ListBox list = new() { IntegralHeight = false, Width = 360, Height = 220 };

    public CategoryDialog(Book book)
    {
        this.book = book;
        Text = "Categories";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 420);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);

        var hint = new Label
        {
            Text = "Spending categories. Other stays. A category with entries cannot be removed.",
            AutoSize = false,
            Width = 380,
            Height = 40,
            ForeColor = Theme.Muted,
        };
        var name = new TextBox { Width = 240, PlaceholderText = "Pets" };
        var add = new Button { Text = "Add", Width = 90, Height = 28 };
        var remove = new Button { Text = "Remove", Width = 90, Height = 28 };
        add.Click += (_, _) =>
        {
            var message = book.AddCategory(name.Text);
            if (message is not null) MessageBox.Show(this, message, "Ledger");
            else { name.Clear(); Fill(); }
        };
        remove.Click += (_, _) =>
        {
            if (list.SelectedItem is not Cat cat) return;
            var message = book.RemoveCategory(cat.Id);
            if (message is not null) MessageBox.Show(this, message, "Ledger");
            else Fill();
        };
        var close = new Button { Text = "Close", DialogResult = DialogResult.OK, Width = 90, Height = 32 };
        CancelButton = close;
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(16), WrapContents = false };
        layout.Controls.Add(hint);
        layout.Controls.Add(list);
        layout.Controls.Add(Row(name, add));
        layout.Controls.Add(Row(remove, close));
        Controls.Add(layout);
        Fill();
    }

    void Fill()
    {
        list.Items.Clear();
        foreach (var cat in book.Categories) list.Items.Add(cat);
        list.DisplayMember = nameof(Cat.Label);
    }

    static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        foreach (var control in controls) row.Controls.Add(control);
        return row;
    }
}

sealed class GoalDialog : Form
{
    public string GoalName { get; private set; } = "";
    public int TargetCents { get; private set; }

    public GoalDialog(Goal goal)
    {
        Text = "Savings goal";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(380, 180);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);
        var name = new TextBox { Text = goal.Name, Width = 320 };
        var amount = new TextBox { Text = Money.Input(goal.TargetCents), Width = 160 };
        var save = new Button { Text = "Save", Width = 90, Height = 32 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90, Height = 32 };
        AcceptButton = save;
        CancelButton = cancel;
        save.Click += (_, _) =>
        {
            var label = name.Text.Trim();
            if (label.Length == 0) label = "Savings goal";
            if (label.Length > 40) label = label[..40];
            if (!Money.TryParse(amount.Text, out var cents))
            {
                MessageBox.Show(this, "Enter a target greater than zero.", "Ledger");
                return;
            }
            GoalName = label;
            TargetCents = cents;
            DialogResult = DialogResult.OK;
            Close();
        };
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(16) };
        layout.Controls.Add(new Label { Text = "Name", AutoSize = true });
        layout.Controls.Add(name);
        layout.Controls.Add(new Label { Text = "Target", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        layout.Controls.Add(amount);
        layout.Controls.Add(Row(save, cancel));
        Controls.Add(layout);
    }

    static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 12, 0, 0) };
        foreach (var control in controls) row.Controls.Add(control);
        return row;
    }
}
