using System.Text.Json;
using System.Text.Json.Serialization;
using GeoBoard.Models;
using Microsoft.JSInterop;

namespace GeoBoard.Services;

/// <summary>Holds the board in memory and persists it to the browser's localStorage.</summary>
public class BoardStore(IJSRuntime js)
{
    private const string StorageKey = "kanban-board-v1";
    private const string ConfigFormat = "kanban-board";
    private const int ConfigVersion = 1;

    private static readonly JsonSerializerOptions ConfigJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public Board Board { get; private set; } = Board.CreateDefault();

    public string ExportConfig() => JsonSerializer.Serialize(new BoardConfig
    {
        Format = ConfigFormat,
        Version = ConfigVersion,
        Board = Board
    }, ConfigJsonOptions);

    public async Task ImportConfigAsync(string json)
    {
        var config = JsonSerializer.Deserialize<BoardConfig>(json, ConfigJsonOptions)
            ?? throw new JsonException("The file is empty or does not contain a board configuration.");

        if (config.Format != ConfigFormat || config.Version != ConfigVersion)
            throw new JsonException($"Expected a {ConfigFormat} configuration with version {ConfigVersion}.");

        var board = config.Board
            ?? throw new JsonException("The configuration must contain a board.");
        ValidateBoard(board);

        await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(board));
        Board = board;
    }

    public async Task LoadAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrWhiteSpace(json))
                Board = JsonSerializer.Deserialize<Board>(json) ?? Board.CreateDefault();
        }
        catch (Exception ex) when (ex is JsonException or JSException)
        {
            Console.Error.WriteLine($"Could not load saved board, starting fresh: {ex.Message}");
            Board = Board.CreateDefault();
        }
    }

    public async Task SaveAsync() =>
        await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(Board));

    public async Task ResetAsync()
    {
        Board = Board.CreateDefault();
        await SaveAsync();
    }

    public Column? FindColumnOf(Guid cardId) =>
        Board.Columns.FirstOrDefault(c => c.Cards.Any(card => card.Id == cardId));

    private static void ValidateBoard(Board? board)
    {
        if (board?.Columns is null)
            throw new JsonException("The configuration must contain a board with a columns array.");

        var ids = new HashSet<Guid>();
        foreach (var column in board.Columns)
        {
            if (column is null || column.Id == Guid.Empty || !ids.Add(column.Id) ||
                string.IsNullOrWhiteSpace(column.Title) || column.Cards is null)
                throw new JsonException("Each column must have a unique ID, a title, and a cards array.");

            foreach (var card in column.Cards)
            {
                if (card is null || card.Id == Guid.Empty || !ids.Add(card.Id) ||
                    string.IsNullOrWhiteSpace(card.Title) || !Enum.IsDefined(card.Priority))
                    throw new JsonException("Each card must have a unique ID, a title, and a valid priority.");
            }
        }
    }

    /// <summary>Moves a card to a column, placed before <paramref name="beforeCardId"/> or at the end.</summary>
    public void MoveCard(Guid cardId, Guid toColumnId, Guid? beforeCardId = null)
    {
        if (cardId == beforeCardId) return;

        var from = FindColumnOf(cardId);
        var to = Board.Columns.FirstOrDefault(c => c.Id == toColumnId);
        if (from is null || to is null) return;

        var card = from.Cards.First(c => c.Id == cardId);
        from.Cards.Remove(card);

        var index = beforeCardId is null ? -1 : to.Cards.FindIndex(c => c.Id == beforeCardId);
        if (index < 0) to.Cards.Add(card);
        else to.Cards.Insert(index, card);
    }

    private sealed class BoardConfig
    {
        public string Format { get; set; } = "";
        public int Version { get; set; }
        public Board? Board { get; set; }
    }
}
