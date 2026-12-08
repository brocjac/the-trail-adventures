using Spectre.Console;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Win32;
using System.Xml.Serialization;
using System;
using System.Collections;

const string Dim = "#5c6370";

ProjectContext db = new ProjectContext();
var registry = new Registry();
Console.WriteLine("      /                                                           /");
Console.WriteLine("     /                                                           /");
Console.WriteLine("    /            Welcom to your next Trail Adventure            /");
Console.WriteLine("   /                                                           /");
Console.WriteLine("  /                    Your Adventure Awaits                  /");
Console.WriteLine(" /                                                           /");
Console.WriteLine("/                                                           /");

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
        Console.Write("[mt]Make Trail: [rt]Remove Trail: [ma]Make Activity: [ra]Remove Activity: [s]earch: [v]iew activities: [q]uit: ");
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

            case "s":
                SearchRequest();
                break;
            
            case "v":
                ViewRequest();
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

void SearchRequest()
{
    Console.Write("Search (a Trail, or Enter to skip): ");
    string? term = Console.ReadLine();

    if (!string.IsNullOrWhiteSpace(term))
    {
        var found = registry.Matching(term.Trim());

        Console.WriteLine(found.Count == 0
            ? $"  Nothing on file with \"{term.Trim()}\" in it."
            : $"  {found.Count} on file with \"{term.Trim()}\" in it.");

        var sheet = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.FromHex(Dim))
            .AddColumn($"[{Dim}]TRAIL[/]")
            .AddColumn($"[{Dim}]LOCATION[/]")
            .AddColumn($"[{Dim}]DATE CREATED[/]")
            .AddColumn($"[{Dim}]STARS[/]")
            .AddColumn($"[{Dim}]ACTIVITY[/]")
            .AddColumn($"[{Dim}]SURFACE[/]")
            .AddColumn($"[{Dim}]MILES[/]");

        foreach (Trail trail in found)
        {
            foreach (Activity activity in trail.Activities){
                sheet.AddRow(
                    $"[{Dim}]{Markup.Escape(trail.Name)}[/]",
                    $"[{Dim}]{Markup.Escape(trail.Location)}[/]",
                    $"[{Dim}]{trail.AddedOn()}[/]",
                    $"[{Dim}]{trail.Stars}[/]",
                    $"[{Dim}]{Markup.Escape(activity.Type)}[/]",
                    $"[{Dim}]{Markup.Escape(activity.Surface)}[/]",
                    $"[{Dim}]{activity.TotalLengthMiles:F2}[/]");
            }
        }

        if (found.Count > 0)
        {
            AnsiConsole.Write(sheet);
        }
    }
    
}

void ViewRequest()
{
    var trails = registry.All();
    var trailSort = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("How would you like to sort the trails?")
            .AddChoices(
                "Trail Name",
                "Location",
                "Highest Rated",
                "Lowest Rated",
                "Newest First",
                "Oldest First",
                "Default")
    );
    var activitySort = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("How would you like to sort the activities?")
            .AddChoices(
                "Activity Type",
                "Surface Type",
                "Shortest Distance",
                "Longest Distance",
                "Default")
    );
    var sheet = new Table()
        .Border(TableBorder.Rounded)
        .BorderColor(Color.FromHex(Dim))
        .AddColumn($"[{Dim}]TRAIL[/]")
        .AddColumn($"[{Dim}]LOCATION[/]")
        .AddColumn($"[{Dim}]DATE CREATED[/]")
        .AddColumn($"[{Dim}]STARS[/]")
        .AddColumn($"[{Dim}]ACTIVITY[/]")
        .AddColumn($"[{Dim}]SURFACE[/]")
        .AddColumn($"[{Dim}]MILES[/]");
    
    IEnumerable<Trail> sortedTrails = trailSort switch
    {
        "Trail Name" => trails.OrderBy(t => t.Name),
        "Location" => trails.OrderBy(t => t.Location),
        "Highest Rated" => trails.OrderByDescending(t => t.Stars),
        "Lowest Rated" => trails.OrderBy(t => t.Stars),
        "Newest First" => trails.OrderByDescending(t => t.Added),
        "Oldest First" => trails.OrderBy(t => t.Added),
        _ => trails
    };

    foreach (Trail trail in sortedTrails)
    {
        IEnumerable<Activity> sortedActivities = activitySort switch
        {
            "Activity Type" => trail.Activities.OrderBy(a => a.Type),
            "Surface Type" => trail.Activities.OrderBy(a => a.Surface),
            "Shortest Distance" => trail.Activities.OrderBy(a => a.TotalLengthMiles),
            "Longest Distance" => trail.Activities.OrderByDescending(a => a.TotalLengthMiles),
            _ => trail.Activities
        };
        foreach (Activity activity in sortedActivities){
            sheet.AddRow(
                $"[{Dim}]{Markup.Escape(trail.Name)}[/]",
                $"[{Dim}]{Markup.Escape(trail.Location)}[/]",
                $"[{Dim}]{trail.AddedOn()}[/]",
                $"[{Dim}]{trail.Stars}[/]",
                $"[{Dim}]{Markup.Escape(activity.Type)}[/]",
                $"[{Dim}]{Markup.Escape(activity.Surface)}[/]",
                $"[{Dim}]{activity.TotalLengthMiles:F2}[/]");
        }
    }
    if (trails.Count > 0)
    {
        AnsiConsole.Write(sheet);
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
Console.WriteLine($"On the books, as they arrived: {string.Join(", ", registry.Names())}");

Console.WriteLine();
Console.WriteLine("In order:");

foreach (var record in registry.Sorted())
{
    Console.WriteLine($"  {record.Name}");
}