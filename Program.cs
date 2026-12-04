namespace Ledger;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\pyuriy.ledger.cs", out var created);
        if (!created)
        {
            MessageBox.Show("Ledger is already open.", "Ledger");
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Classic);

        var exe = Environment.ProcessPath ?? Application.ExecutablePath;
        var folder = Path.GetDirectoryName(exe);
        if (string.IsNullOrEmpty(folder)) folder = Environment.CurrentDirectory;
        var file = Path.Combine(folder, "ledger.json");
        try
        {
            Application.Run(new MainForm(Book.Open(file)));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + "\n\n" + file, "Ledger", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
