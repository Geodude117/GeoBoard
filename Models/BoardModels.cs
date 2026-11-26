namespace GeoBoard.Models;

public enum Priority { Low, Medium, High }

public class Card
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Priority Priority { get; set; } = Priority.Medium;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Column
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Color { get; set; } = "#64748b";
    public List<Card> Cards { get; set; } = [];
}

public class Board
{
    public List<Column> Columns { get; set; } = [];

    public static Board CreateDefault() => new()
    {
        Columns =
        [
            new() { Title = "Backlog", Color = "#64748b", Cards =
                [ new() { Title = "Collect requirements", Description = "Talk to stakeholders and list must-have features.", Priority = Priority.Low } ] },
            new() { Title = "To Do", Color = "#3b82f6", Cards =
                [ new() { Title = "Design database schema", Priority = Priority.High },
                  new() { Title = "Set up CI pipeline" } ] },
            new() { Title = "In Progress", Color = "#f59e0b", Cards =
                [ new() { Title = "Build login page", Description = "Email + password, with validation." } ] },
            new() { Title = "Review", Color = "#8b5cf6" },
            new() { Title = "Done", Color = "#22c55e", Cards =
                [ new() { Title = "Create project repo", Priority = Priority.Low } ] },
            new() { Title = "Archive", Color = "#94a3b8" },
        ]
    };
}

/// <summary>The values a user submits from the card editor.</summary>
public record CardEdit(string Title, string Description, Priority Priority, Guid ColumnId);
