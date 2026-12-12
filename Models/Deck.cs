namespace PVZH_Server.Models;

public class Deck {
    public required string Name { get; set; }
    public required string Content { get; set; }
    public required long ID { get; set; }
    public required int Hero { get; set; }
}
public class SaveDeck
{
    public required string Name { get; set; }
    public required string Content { get; set; }
    public required int Hero { get; set; }
}
