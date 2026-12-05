# Student Marks Tracker

A C# console app that records student marks in a SQLite database, calculates weighted averages and class statistics, and exports reports to CSV.

![Tests](https://github.com/Agi07/student-marks-tracker/actions/workflows/tests.yml/badge.svg)

![Screenshot of a module report](docs/demo.png)

## Features

- Students, modules and assessments, each with a weight (the weights in a module can never add up to more than 100%)
- Marks from 0 to 100 with up to two decimals, and a weighted average per student and module
- **Pass** from 50, **Distinction** from 75 (easy to change in `Grading.cs`)
- **Student report:** every mark, the average so far, and how much of the module has been marked
- **Module report:** students ranked by average, plus class average, highest, lowest and pass rate
- **CSV export** that opens safely in Excel
- Saved in a SQLite database in a `StudentMarksTracker` folder inside your Documents folder
- A `--demo` mode with sample data that is thrown away every time
- 143 automated tests

## How to run it

Requires the .NET 10 SDK.

```
git clone https://github.com/Agi07/student-marks-tracker.git
cd student-marks-tracker
dotnet run --project src/MarksTracker -- --demo
```

Leave off `--demo` to use your own data. Type a number from the menu and press Enter.

| Option | What it does |
|---|---|
| 1 | Add a student |
| 2 | Add a module |
| 3 | Add an assessment (a test, assignment or exam) to a module |
| 4 | Record a mark (recording again replaces the old one) |
| 5 | Student report |
| 6 | Module report with class statistics |
| 7 | Export a module to CSV |
| 8 | List students and modules |
| 9 | Quit |

## Run the tests

```
dotnet test
```

The tests use temporary databases, never your real data.

## Security and quality decisions

| Risk | How this project handles it |
|---|---|
| SQL injection | Every query uses parameters, so typed text can never change the SQL. Tests try classic attacks. |
| Bad data reaching the database | Input is checked in C# with clear messages, and the database enforces the same rules (`UNIQUE`, `CHECK`, foreign keys), so a bug in the code still cannot store a mark of 150. |
| Rounding and drifting numbers | Marks use `decimal` and are stored as whole hundredths. Rounding goes half up on purpose, because C# normally rounds halves to the nearest even number. |
| A regex loophole | Patterns use `\A` and `\z`, because `$` in .NET also matches just before a trailing line break. |
| Forged output (log injection) | Typed text is cleaned before it appears in a message, so nobody can fake extra lines. |
| CSV formula injection | Text starting with `=`, `+`, `-` or `@` gets a leading apostrophe in the export, so a spreadsheet cannot run it as a formula. Commas, quotes and line breaks are quoted correctly. |
| Path traversal in the export | The program chooses the file name from a validated module code. The user never types a path. |
| Misleading results | An average for an unfinished module is labelled "so far", with the percentage of the module that has been marked. |

## Project structure

```
src/MarksTracker/
  Program.cs        starts the app
  ConsoleApp.cs     the menu (takes a reader and writer, so it can be tested)
  MarksService.cs   the rules: validation and recording
  Validation.cs     input checks
  Grading.cs        pass marks, weighted average, rounding
  Reports.cs        student and module reports, class statistics
  ExportService.cs  CSV export
  Repository.cs     all database queries
  Database.cs       connection and table definitions
  Models.cs, Hundredths.cs, TextFormat.cs, DemoData.cs
tests/MarksTracker.Tests/
  five test files, with 143 test cases
```

## Limitations

- It is a single-user console app. There is no login, so anyone with access to the computer can change the data.
- Students, modules and assessments cannot be edited or deleted after they are created. Only marks can be replaced.
- The pass mark (50) and distinction mark (75) are common South African university rules, not your institution's official ones. Change them in `Grading.cs`.
- The average for an unfinished module only reflects the marks entered so far.
- Names may contain only letters, spaces, hyphens, apostrophes and full stops, so some unusual names will be refused.
- Excel on a computer set to a decimal comma (such as South African English) may show 55.5 as text.
- The database file is not encrypted.

## What I learned

How to structure a C# app into models, rules, database and interface, why money and marks need `decimal` (and rounding chosen on purpose), how parameterised queries prevent SQL injection, why the database should enforce its own rules too, and how to design code so the whole menu can be tested without a human typing.

Built by Moagi Makhudu, BSc Information Technology student.