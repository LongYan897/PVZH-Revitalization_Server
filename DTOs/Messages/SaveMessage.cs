using PVZH_Server.Models;

namespace PVZH_Server.DTOs;
public class SaveMessage : PlayerMessage
{
    public required Deck? Deck { get; set; }
}
