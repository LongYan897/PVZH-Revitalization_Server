using PVZH_Server.Models;

namespace PVZH_Server.DTOs;
public class UpdateDeckRequest
{
    public required Deck Deck { get; set; }
}
