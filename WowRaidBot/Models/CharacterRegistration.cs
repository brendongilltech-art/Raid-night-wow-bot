namespace WowRaidBot.Models;

public class CharacterRegistration
{
    // Unique Discord account ID
    public ulong DiscordUserId { get; set; }

    // Existing character registration
    public string CharacterName { get; set; } = "";

    // Store multiple WoW characters for one Discord account
    public List<string> Characters { get; set; } = new();
}