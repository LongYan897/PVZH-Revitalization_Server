namespace PVZH_Server.DTOs;
public class FMMessages : PlayerMessage
{
    public required List<FMMessage> Messages { get; set; }
}
