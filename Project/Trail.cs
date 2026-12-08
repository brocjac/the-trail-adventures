using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

public class Trail : IListed
{
    [JsonInclude]
    public int Id { get; set; }
    public DateTime? Added { get; private set; }
    public string AddedOn()
    {
        if (Added == null)
        {
            return "-";
        }

        return Added.Value.ToString("yyyy-MM-dd");
    }
    public int Stars { get; set; } = 3;

    [NotMapped]
    public int TimesVisited => Activities.Count;
    private string _name = "(unnamed)";
    public string Name
    {
        get {return _name;}
        set
        {
           if (!string.IsNullOrWhiteSpace(value))
            {
                _name = value.Trim();
            } 
        }
    }

    private string _location = "";
    public string Location
    {
        get {return _location;}
        set
        {
           if (!string.IsNullOrWhiteSpace(value))
            {
                _location = value.Trim();
            } 
        }
    }

    public Trail()
    {
    }

    public Trail(string name)
    {
        Name = name;
    }

    public Trail(string name, string location)
    {
        Name = name;
        Location = location;
        Added = DateTime.Now;
    }

    public Trail(string name, string location, int stars) : this(name, location)
    {
        Stars = stars;
    }
    
    // inside SignOut, below Back()
    public string Kind => "TRAIL";
    public List<Activity> Activities { get; set; } = new List<Activity>();
    public string Line() => $"{Name} - {Location} - Visited {TimesVisited}x - added {AddedOn()}, {Stars} stars";
}