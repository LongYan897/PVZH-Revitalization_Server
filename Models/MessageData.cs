namespace PVZH_Server.Models;
public class MessageData
{
    public required string Message { get; set; }
    public required string FromName { get; set; }
    public required string ToName { get; set; }
    public required DateTime CreatedAt { get; set; }
}
