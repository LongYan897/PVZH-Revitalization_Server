namespace PVZH_Server.DTOs;
public class FMMessage
{
    public required string Content { get; set; }
    public required string FromName { get; set; }
    public required string ToName { get; set; }
    public required DateTime CreatedAt { get; set; }
}
