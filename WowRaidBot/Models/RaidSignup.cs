namespace WowRaidBot.Models;

public class RaidSignup
{
    public string RaidName { get; set; } = "";
    public string PlayerName { get; set; } = "";
    public string Role { get; set; } = "";
    public ulong DiscordUserId { get; set; }
}