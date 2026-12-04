# How the C# Ledger works

This describes the source. How to run `ledger.exe` is in [README.md](README.md).

The program is a Windows desktop app written with WinForms. It uses only the .NET libraries. There is no NuGet package. The published `ledger.exe` is a single file that contains the app and the .NET runtime, so the PC that opens it does not install anything else.

## Where the file is

[Program.cs](Program.cs) takes `Environment.ProcessPath`, which is the `ledger.exe` you double-clicked, and joins `ledger.json` onto that folder.

A single-file publish unpacks some runtime files into a temporary folder while it runs. `AppContext.BaseDirectory` would point at that temporary folder. `Environment.ProcessPath` does not, so the data stays beside the exe you keep.

`Book.Save()` writes `ledger.json.tmp` in that same folder and then moves it onto `ledger.json`. The move replaces the old file in one step.

If `ledger.json` is missing, the first launch writes the sample month. If the file is present but not a valid ledger, the program shows the error and does not replace the file.

A named mutex, `Local\pyuriy.ledger.cs`, stops a second copy. Two copies would write the same file.

## The page

[MainForm.cs](MainForm.cs) is the window.

- The month is a `DateTime` on the first day of the month. **<** and **>** add or subtract a month. Only entries whose date starts with `YYYY-MM` are counted. Nothing carries over from last month.
- The large number is income minus expenses for that month, in cents, printed as Canadian dollars.
- [SpendChart.cs](SpendChart.cs) paints a ring from those expense totals. Colours repeat through seven fixed colours. There is no chart library.
- The goal bar is this month's remaining, if it is positive, against the target. It is not a balance across months.
- The list groups rows by date. **All**, **Income**, and **Expenses** only change what the list shows.

[Dialogs.cs](Dialogs.cs) is the add and edit form, the category list, and the goal form. The add form shows what the remaining balance would become before you save.

Every change that should be kept calls `Book.Save()`.

## Money

[Money.cs](Money.cs) is the only place that turns text into cents. `$12.50`, `12.50`, `12`, and `1,250.00` are accepted. At most two decimal places and seven digits before the decimal. Zero and a minus sign are rejected. The form asks for income or an expense, so the sign is the type, not the number.

`$12.50` is stored as `1250`. Totals add those integers.

Dates are `YYYY-MM-DD`. `2026-02-31` is rejected because it is not a real day. The check uses the invariant calendar, not UTC conversion.

## What is stored in memory

[Model.cs](Model.cs) is an entry, a goal, and a category.

[Book.cs](Book.cs) holds the lists and the rules.

- A new entry gets a GUID and the current time in milliseconds.
- An edit keeps the id and the original time.
- A note is cut at 80 characters. A goal name and a category name are cut at 40.
- Spending categories start as Housing, Groceries, Transport, Dining, Utilities, Health, and Other. Adding one stops at 24 and rejects a duplicate name, ignoring case. The id is a slug of the name. The new row is inserted before Other.
- Other cannot be removed. A category that any expense still uses, in any month, cannot be removed.
- Income categories stay Salary, Freelance, and Other. They are not written into the file.
- Import skips a row when kind, amount, category id, note, and date already match. The note match ignores case. An unknown spending name is added. An unknown income name is not.

## The JSON file

[FileFormat.cs](FileFormat.cs) reads and writes the same compact file as the other Ledger apps.

```json
{"v":1,"goal":["Emergency fund",280000],"items":[["seed-pay","i",384000,"salary","2026-12-01","Paycheque"]]}
```

`goal` is the name, then the target in cents. Each item is id, `i` or `e`, cents, category id, then `YYYY-MM-DD`. A note is a sixth field and is left out when it is empty. If the spending list is not the original seven, the file also has `cats`, a list of `[id, name]`.

An older file that still has `transactions` and `goal` as an object is read too. The next save writes the compact form. One bad entry rejects the whole file. The limit is 50,000 entries.

## CSV

[CsvFile.cs](CsvFile.cs) does not touch `ledger.json`. Export writes every month, oldest first, with a UTF-8 mark at the start so Excel reads accents. The category column is the name, such as `Groceries`. Import requires the header `date,type,amount,category,note` and reads at most 5,000 data rows. A bad line is reported. The rest can still be imported. After a successful import, `Book.Save()` writes the JSON file.

## A new entry, end to end

You add a $12.50 grocery entry dated today.

1. The form calls `Money.TryParse("12.50")`, which returns `1250`, and checks the category and the date.
2. `MainForm` inserts the entry into `Book.Entries`.
3. `Book.Save()` writes `ledger.json.tmp` next to `ledger.exe` and moves it onto `ledger.json`.
4. The window adds up the month again. The large number drops by $12.50, and the Groceries slice grows by $12.50.

Editing, deleting, the goal, categories, and CSV import follow that same save once the lists have changed. The program replaces the whole file. It does not edit one line inside it.
