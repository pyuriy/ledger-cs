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
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(460, 520);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);

        amount.Dock = DockStyle.Fill;
        note.Dock = DockStyle.Fill;
        category.Dock = DockStyle.Fill;
        date.Width = 180;
        date.Format = DateTimePickerFormat.Custom;
        date.CustomFormat = "yyyy-MM-dd";
        if (editing is not null && Money.IsDate(editing.Date))
            date.Value = DateTime.ParseExact(editing.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        amount.Text = editing is null ? "" : Money.Input(editing.AmountCents);
        note.Text = editing?.Note ?? "";

        income.AutoSize = true;
        expense.AutoSize = true;
        income.MinimumSize = new Size(96, 34);
        expense.MinimumSize = new Size(96, 34);
        income.Click += (_, _) => SetKind("income");
        expense.Click += (_, _) => SetKind("expense");
        amount.TextChanged += (_, _) => UpdatePreview();
        date.ValueChanged += (_, _) => UpdatePreview();

        var save = new Button
        {
            Text = editing is null ? "Add" : "Save",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(108, 36),
            Padding = new Padding(16, 6, 16, 6),
        };
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(108, 36),
            Padding = new Padding(16, 6, 16, 6),
        };
        save.Click += (_, _) => Submit();
        AcceptButton = save;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 16, 0, 0),
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 400));
        void AddRow(Control control)
        {
            var row = root.RowCount++;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(control, 0, row);
        }
        AddRow(Row(income, expense));
        AddRow(LabelOf("Amount"));
        AddRow(amount);
        AddRow(LabelOf("Category"));
        AddRow(category);
        AddRow(LabelOf("Note"));
        AddRow(note);
        AddRow(LabelOf("Date"));
        AddRow(date);
        preview.Margin = new Padding(0, 12, 0, 0);
        AddRow(preview);
        AddRow(buttons);
        Controls.Add(root);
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
    readonly ListBox list = new() { IntegralHeight = false, Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
    readonly TextBox name = new() { Dock = DockStyle.Fill, PlaceholderText = "New category" };

    public CategoryDialog(Book book)
    {
        this.book = book;
        Text = "Categories";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 500);
        MinimumSize = new Size(460, 500);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);

        var hint = new Label
        {
            Text = "Spending categories. Other stays. A category that still has entries cannot be removed.",
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            ForeColor = Theme.Muted,
            Margin = new Padding(0, 0, 0, 12),
        };
        var add = DialogButton("Add");
        var remove = DialogButton("Remove");
        var close = DialogButton("Close");
        close.DialogResult = DialogResult.Cancel;
        AcceptButton = add;
        CancelButton = close;
        add.Click += (_, _) => AddCategory();
        remove.Click += (_, _) => RemoveSelected();

        var addRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
        addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        addRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        name.Margin = new Padding(0, 4, 8, 0);
        add.Margin = new Padding(0, 0, 0, 0);
        addRow.Controls.Add(name, 0, 0);
        addRow.Controls.Add(add, 1, 0);

        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 16, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        remove.Anchor = AnchorStyles.Left;
        close.Anchor = AnchorStyles.Right;
        buttons.Controls.Add(remove, 0, 0);
        buttons.Controls.Add(close, 1, 0);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(20) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(hint, 0, 0);
        root.Controls.Add(list, 0, 1);
        root.Controls.Add(addRow, 0, 2);
        root.Controls.Add(buttons, 0, 3);
        Controls.Add(root);
        Fill();
    }

    void AddCategory()
    {
        var label = name.Text;
        var message = book.AddCategory(label);
        if (message is not null)
        {
            MessageBox.Show(this, message, "Ledger");
            name.Focus();
            return;
        }
        name.Clear();
        Fill(label.Trim());
        name.Focus();
    }

    void RemoveSelected()
    {
        if (list.SelectedItem is not Cat cat)
        {
            MessageBox.Show(this, "Select a category first.", "Ledger");
            return;
        }
        var message = book.RemoveCategory(cat.Id);
        if (message is not null) MessageBox.Show(this, message, "Ledger");
        else Fill();
    }

    void Fill(string? select = null)
    {
        list.Items.Clear();
        foreach (var cat in book.Categories) list.Items.Add(cat);
        list.DisplayMember = nameof(Cat.Label);
        if (select is null) return;
        for (var i = 0; i < list.Items.Count; i++)
        {
            if (list.Items[i] is Cat cat && cat.Label.Equals(select, StringComparison.OrdinalIgnoreCase))
            {
                list.SelectedIndex = i;
                break;
            }
        }
    }

    static Button DialogButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(108, 36),
        Padding = new Padding(14, 6, 14, 6),
        Margin = new Padding(0),
    };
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
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(420, 280);
        BackColor = Theme.Surface;
        Font = new Font("Segoe UI", 10);

        var name = new TextBox { Text = goal.Name, Dock = DockStyle.Fill };
        var amount = new TextBox { Text = Money.Input(goal.TargetCents), Dock = DockStyle.Left, Width = 160 };
        var save = new Button
        {
            Text = "Save",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(108, 36),
            Padding = new Padding(16, 6, 16, 6),
        };
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(108, 36),
            Padding = new Padding(16, 6, 16, 6),
        };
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

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 16, 0, 0),
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        void AddRow(Control control)
        {
            var row = root.RowCount++;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(control, 0, row);
        }
        AddRow(new Label { Text = "Name", AutoSize = true, Margin = new Padding(0, 0, 0, 4) });
        AddRow(name);
        AddRow(new Label { Text = "Target", AutoSize = true, Margin = new Padding(0, 12, 0, 4) });
        AddRow(amount);
        AddRow(buttons);
        Controls.Add(root);
    }
}
