namespace WowRaidBot.Models;

public class Raid
{
    public string Name { get; set; } = "";
    public string Date { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public ulong ChannelId { get; set; } = 0;
}