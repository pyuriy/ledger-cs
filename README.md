# Ledger for Windows, in C#

A monthly budget for Windows 10 and Windows 11. The large number is what is left this month: income minus expenses. It updates as soon as you add, edit, or delete an entry.

This is the same ledger as [pyuriy/ledger](https://github.com/pyuriy/ledger), written in C#. There is no account. The program is one file, `ledger.exe`. It includes the .NET runtime, so the PC that runs it does not need .NET, Node.js, or any other package installed.

## Run it

Download [ledger.exe](https://github.com/pyuriy/ledger-cs/releases/latest) and copy it into a folder you can write to, such as `Documents\Ledger`. Do not put it in `Program Files`. Double-click it.

Windows may say the publisher is unknown, because the file is not signed. If you built it yourself, or you downloaded it from this repository: **More info**, then **Run anyway**.

## Where the entries are saved

The file is `ledger.json` in the same folder as `ledger.exe`.

If `ledger.exe` is in `Documents\Ledger`, the entries are `Documents\Ledger\ledger.json`. Quit Ledger before you copy or edit that file. Deleting `ledger.json` clears the ledger. Deleting `ledger.exe` removes the program. There is nothing to uninstall in Settings.

The file is the same plain JSON used by the other Ledger apps. Amounts are in cents. To bring an existing ledger across, quit this program and copy that `ledger.json` into the folder that contains `ledger.exe`.

## Use the app

The first launch fills the current month with sample entries so you can see the balance move. Those samples are not your money. **Clear sample** removes them.

- The large figure is this month's income minus this month's expenses, in Canadian dollars. Dark ink means money is left. Clay red means the month is overspent.
- **<** and **>** change which month is counted. Other months stay saved.
- **Add income** and **Add expense** ask for an amount such as `12.50`, a category, an optional note, and a date.
- Select a row and choose **Edit** or **Delete**. Double-click also edits. **Undo delete** puts the last deleted row back. **Clear this month** removes every entry in the month you are viewing and cannot be undone.
- **All**, **Income**, and **Expenses** filter the list.
- **Categories** adds a spending category or removes one that has no entries. **Other** stays. Income categories stay Salary, Freelance, and Other.
- **Edit goal** changes the savings goal. It starts as **Emergency fund** at $2,800.00. The bar compares this month's remaining balance with that target. It is not a running total across months.
- The ring is this month's spending by category.
- **Export** saves a CSV of every entry, in every month. **Import** adds rows from a CSV file. A row that matches an entry already here is not added again.

The CSV header must be:

```csv
date,type,amount,category,note
2026-12-02,expense,12.50,Groceries,Market
```

`type` is `income` or `expense`. `amount` is dollars. `category` is the name. A spending category that is not already in the list is added.

Only one Ledger window runs at a time.

## Build it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) only on the machine that compiles the program. The computer that runs `ledger.exe` does not need it.

```powershell
git clone https://github.com/pyuriy/ledger-cs.git
cd ledger-cs
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The program is:

```text
bin\Release\net10.0-windows\win-x64\publish\ledger.exe
```

Copy that one file. Leave the rest of the `publish` folder behind.

How the source fits together is in [EXPLAINED.md](EXPLAINED.md).
