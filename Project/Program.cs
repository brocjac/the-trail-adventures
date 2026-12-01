using Spectre.Console;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Win32;

const string Dim = "#5c6370";

ProjectContext db = new ProjectContext();
var registry = new Registry();

registry.Load(db);

registry.Add(new Trail("Glacial Drumlin Trail", "Waukesha, WI"));
registry.Add(new Trail("Minooka", "Waukesha, WI"));

var sheet = new Table()
    .Border(TableBorder.Rounded)
    .BorderColor(Color.FromHex(Dim))
    .AddColumn($"[{Dim}]TRAIL[/]")
    .AddColumn($"[{Dim}]LOCATION[/]")
    .AddColumn($"[{Dim}]DATE CREATED[/]")
    .AddColumn($"[{Dim}]STARS[/]");

foreach (Trail trail in registry.All())
{
    sheet.AddRow(
        $"[{Dim}]{Markup.Escape(trail.Name)}[/]",
        $"[{Dim}]{Markup.Escape(trail.Location)}[/]",
        $"[{Dim}]{trail.AddedOn()}[/]",
        $"[{Dim}]{trail.Stars}[/]");
}

AnsiConsole.Write(sheet);

try
{
    while (true)
    {
        Console.Write("[mt]Make Trail: [rt]Remove Trail: [ma]Make Activity: [ra]Remove Activity: [q]uit: ");
        string? key = Console.ReadLine();

        // q is the DJ going home; null is the line going dead. Either ends it.
        if (key == null || key.Trim().ToLower() == "q")
        {
            break;
        }

        switch (key.Trim().ToLower())
        {
            case "mt":
                MakeTrailRequest();
                break;
            
            case "rt":
                RemoveTrailRequest();
                break;
            
            case "ma":
                MakeActivityRequest();
                break;

            case "ra":
                RemoveActivityRequest();
                break;

            default:
                AnsiConsole.MarkupLine("[red]Invalid menu selection. Please try again.[/]");
                break;
        }

        AnsiConsole.WriteLine();
    }

    registry.Save(db);
}
catch (DbUpdateException)
{
    Console.WriteLine();
    Console.WriteLine("A row this desk was holding has gone from its table, so the desk can't save.");
    Console.WriteLine("Everything up to the last save is safe. Run the desk again to pick up from there.");
    return;
}

void MakeTrailRequest()
{
    string name = AnsiConsole.Ask<string>("Enter trail name:");
    string location = AnsiConsole.Ask<string>("Enter location:");
    int stars = AnsiConsole.Prompt(
        new TextPrompt<int>("Enter rating (1-5):")
            .ValidationErrorMessage("[red]Invalid rating[/]")
            .Validate(value => value >= 1 && value <= 5)
    );

    registry.Add(new Trail(name, location, stars));
    registry.Save(db);
    AnsiConsole.MarkupLine("[green]Trail successfully added![/]");
}

void MakeActivityRequest()
{
    var trails = registry.All().ToList();

    if (trails.Count == 0)
    {
        AnsiConsole.MarkupLine("[red]No trails available.[/]");
        return;
    }

    Trail selectedTrail = AnsiConsole.Prompt(
        new SelectionPrompt<Trail>()
            .Title("Select a trail:")
            .UseConverter(t => $"{trails.IndexOf(t) + 1} - {t.Name}")
            .AddChoices(trails)
    );

    string activity = AnsiConsole.Ask<string>("Enter activity type:");

    string surface = AnsiConsole.Ask<string>("Enter surface type:");

    double distance = AnsiConsole.Prompt(
        new TextPrompt<double>("Enter distance in miles:").Validate(value => double.IsFinite(value) && value > 0)
    );

    string notes = AnsiConsole.Ask<string>("Enter activity notes:");

    Activity newActivity = registry.NewDetail(
        activity, surface, distance, notes
    );

    newActivity.TrailId = selectedTrail.Id;
    newActivity.Trail = selectedTrail;

    selectedTrail.Activities.Add(newActivity);

    registry.Save(db);

    AnsiConsole.MarkupLine("[green]Activity successfully added![/]");
}

void RemoveTrailRequest()
{
    var trails = registry.All().ToList();

    if (trails.Count == 0)
    {
        AnsiConsole.MarkupLine("[red]No trails available.[/]");
        return;
    }

     Trail selectedTrail = AnsiConsole.Prompt(
        new SelectionPrompt<Trail>()
            .Title("Select a trail to remove:")
            .UseConverter(t => $"{trails.IndexOf(t) + 1} - {t.Name}")
            .AddChoices(trails)
    );

    if (AnsiConsole.Confirm(
        $"Are you sure you want to remove {Markup.Escape(selectedTrail.Name)}?",
        false))
    {
        registry.Remove(selectedTrail.Name);
        registry.Save(db);

        AnsiConsole.MarkupLine("[green]Trail successfully removed![/]");
    }
    else
    {
        AnsiConsole.MarkupLine("[yellow]Removal cancelled.[/]");
    }
}

void RemoveActivityRequest()
{
    var activities = registry.All().SelectMany(t => t.Activities).ToList();

    if (activities.Count == 0)
    {
        AnsiConsole.MarkupLine("[red]No activities available.[/]");
        return;
    }

    Activity selectedActivity = AnsiConsole.Prompt(
        new SelectionPrompt<Activity>()
            .Title("Select an activity to remove:")
            .UseConverter(a => $"{activities.IndexOf(a) + 1} - {a.Trail.Name} - {a.Type} - {a.TotalLengthMiles} miles")
            .AddChoices(activities)
    );

    if (AnsiConsole.Confirm(
        $"Are you sure you want to remove this activity?",
        false))
    {
        db.Activities.Remove(selectedActivity);
        db.SaveChanges();

        AnsiConsole.MarkupLine("[green]Activity successfully removed![/]");
    }
    else
    {
        AnsiConsole.MarkupLine("[yellow]Removal cancelled.[/]");
    }
}

foreach (Trail trail in registry.All())
{
    Console.WriteLine($"{trail.Name} - {trail.Location}");
}

Console.WriteLine();

// One I know something about. Find hands back the record the registry is
// holding, so the change lands on the real one.
Trail? known = registry.Find("Minooka");

if (known != null)
{
    known.Visit();
}

Console.WriteLine();

// One loop. It knows about exactly one thing, and that thing is not a class.
foreach (IListed thing in registry.Everything())
{
    Console.WriteLine($"{thing.Kind,-12}{thing.Line()}");
}
Console.WriteLine();

// Week 7's rule, visible: Add called twice with the same name, and the
// second one refused. The count is the only thing that tells you.
Console.WriteLine($"Tried to register \"Ice Age Trail\" twice - {registry.Count} on file.");

RegistryDesk.Import(registry);
try
{
    registry.Save(db);
}
catch (DbUpdateException)
{
    Console.WriteLine("A record this run was holding has gone from its table, so nothing was saved.");
    Console.WriteLine("Run the program again to pick up from what's there.");
    return;
}
Console.WriteLine($"{registry.Count} on file, saved to database.");

registry.Load(db);

Console.WriteLine();
Console.Write("Search (a word, or Enter to skip): ");
string? term = Console.ReadLine();

if (!string.IsNullOrWhiteSpace(term))
{
    var found = registry.Matching(term.Trim());

    Console.WriteLine(found.Count == 0
        ? $"  Nothing on file with \"{term.Trim()}\" in it."
        : $"  {found.Count} on file with \"{term.Trim()}\" in it.");
}

Console.WriteLine();
Console.WriteLine($"On the books, as they arrived: {string.Join(", ", registry.Names())}");

Console.WriteLine();
Console.WriteLine("In order:");

foreach (var record in registry.Sorted())
{
    Console.WriteLine($"  {record.Name}");
}

Console.WriteLine($"With details: {string.Join(", ", registry.WithDetails(db))}");