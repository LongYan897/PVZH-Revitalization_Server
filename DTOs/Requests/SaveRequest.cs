using PVZH_Server.Models;

namespace PVZH_Server.DTOs;
public class SaveRequest
{
    public required SaveStack? SaveStack { get; set; }
    public required SaveDeck? Deck { get; set; }
}
