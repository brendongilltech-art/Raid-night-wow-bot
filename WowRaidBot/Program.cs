// WowRaidBot - A Discord bot for managing World of Warcraft raids.
//import discord libraries and our own raid models.
using Discord;
using Discord.WebSocket;
using WowRaidBot.Models;
using System.Linq;

// Tell Discord what events we want the bot to receive.
var config = new DiscordSocketConfig
{
    GatewayIntents =
        GatewayIntents.Guilds |
        GatewayIntents.GuildMessages |
        GatewayIntents.MessageContent
};

// Create the Discord Client.
var client = new DiscordSocketClient(config);

// Store all raids in memory. 
// Raids are lost when the bot stops.
var raids = new List<Raid>();

// Store player signups in memory 
// Signups are cleared when the bot restarts.
var signups = new List<RaidSignup>();

// Tell Discord which methods to run when events happen.
client.Log += Log;
client.MessageReceived += MessageReceived;

// Read the bot token from the enironment variable.
var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");

// Log in and connect to dicsord
await client.LoginAsync(TokenType.Bot, token);
await client.StartAsync();

Console.WriteLine("Bot is running...");

//Keep the program alive forever.
await Task.Delay(-1);

Task Log(LogMessage msg)
{
    Console.WriteLine(msg.ToString());
    return Task.CompletedTask;
}

// This method runs every time discord sends us a message.
// Every cmmand a user sends passes through this method.
// Discord Calls this method automatically when a message is recieved.
async Task MessageReceived(SocketMessage message)
{
    // Write message information to the terminal for debugging. 
    Console.WriteLine("=== MESSAGE RECEIVED ===");
    Console.WriteLine($"Author: {message.Author.Username}");
    Console.WriteLine($"Content: '{message.Content}'");

   //Ignore messages sent by bots, including itself.
   if (message.Author.IsBot)
        return;

    // Convert the command to lowercase to users can type
    // !Raid, !RAID, or !raid amd get the same result.
    var command = message.Content.ToLower();

    // Simple test command to verify the bot is working.
    if (command == "!ping")
    {
        await message.Channel.SendMessageAsync("Pong!");
        return;
    }

    // Create a new Raid and save it to mmemory.
    if (command.StartsWith("!raid create"))
    {
        var parts = message.Content.Split(' ');

        if (parts.Length < 4)
        {
            await message.Channel.SendMessageAsync(
                "Usage: !raid create <date> <name>"
            );
            return;
        }

        var raid = new Raid
        {
            Date = parts[2],
            Name = parts[3],
            CreatedBy = message.Author.Username
        };

        raids.Add(raid);

        await message.Channel.SendMessageAsync(
            $"✅ Raid Created\n\nName: {raid.Name}\nDate: {raid.Date}\nCreated By: {raid.CreatedBy}"
        );

        return;
    }
    
    // Delete a raid and all signups for that raid. 
       if (command.StartsWith("!raid delete"))
    {
        var parts = message.Content.Split(' ');

        if (parts.Length < 3)
        {
            await message.Channel.SendMessageAsync(
                "Usage: !raid delete <raid>"
            );
            return;
        }

        var raidName = parts[2];

        // Remove the raid from memory.
        raids.RemoveAll(r => r.Name.Equals(raidName, StringComparison.OrdinalIgnoreCase));

        // Remove all signups for this raid from memory.
        signups.RemoveAll(s => s.RaidName.Equals(raidName, StringComparison.OrdinalIgnoreCase));

        await message.Channel.SendMessageAsync(
            $"❌ Raid '{raidName}' and all signups removed."
        );

        return; 
    }

    // Show all raids Currently Stored in Memory
    if (command == "!raid list")
    {
        if (!raids.Any())
        {
            await message.Channel.SendMessageAsync(
                "No raids created."
            );
            return;
        }

        var raidList = string.Join(
            "\n",
            raids.Select(r => $"- {r.Date}: {r.Name}")
        );

        await message.Channel.SendMessageAsync(
            $"Current Raids:\n{raidList}"
        );

        return;
    }

    // Let a player signup for a raid with a role (Tank, Healer, DPS)
    if (command.StartsWith("!raid signup"))
    {
        var parts = message.Content.Split(' ');

        if (parts.Length < 4)
        {
            await message.Channel.SendMessageAsync(
                "Usage: !raid signup <raid> <Tank|Healer|DPS>"
            );
            return;
        }

        var existingSignup = signups.FirstOrDefault(
            s =>
                s.RaidName.Equals(parts[2], StringComparison.OrdinalIgnoreCase)
                && s.PlayerName == message.Author.Username
        );

        // stop duplicate signups for the same raid by the same player.
        if (existingSignup != null)
        {
            await message.Channel.SendMessageAsync(
                "You are already signed up for this raid."
            );
            return;
        }

        // Save the signup into our signup list in memory. 
        var signup = new RaidSignup
        {
            RaidName = parts[2],
            PlayerName = message.Author.Username,
            Role = parts[3]
        };

        signups.Add(signup);

        await message.Channel.SendMessageAsync(
            $"✅ {message.Author.Username} signed up for {signup.RaidName} as {signup.Role}"
        );

        return;
    }
        // Allow a player to leave a raid they previously signed up for.
    if (command.StartsWith("!raid remove"))
    {
        var parts = message.Content.Split(' ');

        if (parts.Length < 3)
        {
            await message.Channel.SendMessageAsync(
                "Usage: !raid remove <raid>"
            );
            return;
        }

        var raidName = parts[2];

        // Search the signup list for this player and raid. If found, remove it from the list.
        var signupToRemove = signups.FirstOrDefault(
            s =>
                s.RaidName.Equals(raidName, StringComparison.OrdinalIgnoreCase)
                && s.PlayerName == message.Author.Username
        );

        if (signupToRemove == null)
        {
            await message.Channel.SendMessageAsync(
                "You are not signed up for this raid."
            );
            return;
        }

        // Remove the signup from memory.
        signups.Remove(signupToRemove);

        await message.Channel.SendMessageAsync(
            $"❌ {message.Author.Username} removed from {raidName}"
        );

        return;
    }

        if (command.StartsWith("!raid roster"))
    {
        var parts = message.Content.Split(' ');

        if (parts.Length < 3)
        {
            await message.Channel.SendMessageAsync(
                "Usage: !raid roster <raid>"
            );
            return;
        }

        var raidName = parts[2];

        // Start with every signup in memory..
        var roster = signups
            // Keep only signups for the requested raid.
            .Where(s =>
                s.RaidName.Equals(
                    raidName,
                    StringComparison.OrdinalIgnoreCase))
            // Convert the results into a new list.
            .ToList();

        if (!roster.Any())
        {
            await message.Channel.SendMessageAsync(
                $"No signups for {raidName}"
            );
            return;
        }

        // Split the roster into three groups based on role.
        var tanks = roster.Where(r => r.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase));
        var healers = roster.Where(r => r.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase));
        var dps = roster.Where(r => r.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase));

        var response =
            $"Roster for {raidName}\n\n" +
            $"Tanks\n{string.Join("\n", tanks.Select(t => "- " + t.PlayerName))}\n\n" +
            $"Healers\n{string.Join("\n", healers.Select(h => "- " + h.PlayerName))}\n\n" +
            $"DPS\n{string.Join("\n", dps.Select(d => "- " + d.PlayerName))}";

        // Display the roster back to Discord
        await message.Channel.SendMessageAsync(response);

        return;
    }
}