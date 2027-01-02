using Discord;
using Discord.WebSocket;
using System.Collections.Generic;
using WowRaidBot.Models;
using System.Linq;
using System.Text.Json;

var config = new DiscordSocketConfig
{
    GatewayIntents =
        GatewayIntents.Guilds |
        GatewayIntents.GuildMessages |
        GatewayIntents.MessageContent
};

    var client = new DiscordSocketClient(config);

    var raids = LoadRaids();
    var signups = LoadSignups();
    var registrations = LoadRegistrations();
    var rosterMessageIds = LoadRosterMessages();
    var rosterChannelIds = LoadRosterChannels();
    Console.WriteLine($"Loaded {rosterChannelIds.Count} roster channel IDs.");

    const string RaidFile = "raids.json";
    const string SignupFile = "signups.json";
    const string RegistrationFile = "registrations.json";
    const string RosterMessageFile = "roster-messages.json";
    const string RosterChannelFile = "roster-channels.json";
    


    client.Log += Log;
    client.MessageReceived += MessageReceived;
    client.ButtonExecuted += ButtonClicked;
    client.SelectMenuExecuted += CharacterSelected;

    var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");

    await client.LoginAsync(TokenType.Bot, token);
    await client.StartAsync();

    Console.WriteLine("Bot is running...");

    await Task.Delay(-1);

        Task Log(LogMessage msg)
        {
        Console.WriteLine(msg.ToString());
        return Task.CompletedTask;
        }


    async Task MessageReceived(SocketMessage message)
    {
    Console.WriteLine("=== MESSAGE RECEIVED ===");
    Console.WriteLine($"Author: {message.Author.Username}");
    Console.WriteLine($"Content: '{message.Content}'");

    if (message.Author.IsBot)
        return;

    var command = message.Content.ToLower();

    if (command == "!ping")
    {
        await message.Channel.SendMessageAsync("Pong!");
        return;
    }

    // Test Discord button
    if (command == "!testbutton")
    {
    var buttons = new ComponentBuilder()
        .WithButton(
            "Click Me!",
            "test-button",
            ButtonStyle.Primary)
        .Build();

    await message.Channel.SendMessageAsync(
        "Let's test our first Discord button!",
        components: buttons
    );

    return;
    }

    // Display buttons for a specific raid
    if (command.StartsWith("!raid buttons"))
    {
    var parts = message.Content.Split(
        ' ', StringSplitOptions.RemoveEmptyEntries);

    if (parts.Length != 3)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid buttons <raid>"
        );
        return;
    }

    var raidName = parts[2];

    // Check the raid exists
    var raid = raids.FirstOrDefault(
        r => r.Name.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase));

    if (raid == null)
    {
        await message.Channel.SendMessageAsync(
            "Raid not found."
        );
        return;
    }
    if (raid.ChannelId != 0 && raid.ChannelId != message.Channel.Id)
    {   
    await message.Channel.SendMessageAsync(
        "Please use the raid's assigned Discord channel for signup buttons."
    );
    return;
    }

    var buttons = new ComponentBuilder()
        .WithButton("Tank", $"raid-tank:{raid.Name}", ButtonStyle.Primary)
        .WithButton("Healer", $"raid-healer:{raid.Name}", ButtonStyle.Success)
        .WithButton("DPS", $"raid-dps:{raid.Name}", ButtonStyle.Primary)
        .WithButton("Leave Raid", $"raid-leave:{raid.Name}", ButtonStyle.Danger)
        .Build();

    await message.Channel.SendMessageAsync(
        $"⚔️ {raid.Name} Raid - Choose your role!",
        components: buttons
    );

    return;
    }


    // Create Raid
        if (command.StartsWith("!raid create"))

    {
        await CreateRaid(message);
        return;
    }
    
    // Set Raid Channel
        if (command.StartsWith("!raid setchannel"))
    {
        await SetRaidChannel(message);
        return;
    }

    // Delete Raid
    if (command.StartsWith("!raid delete"))

    {
        await DeleteRaid (message);
        return;
    }
    
    // List Raids
    if (command == "!raid list")
    {
        await RaidList(message);
        return;
    }

    // Signup
    if (command.StartsWith("!raid signup"))
    {
        await SignUpRaid(message);
        return;
    }
    // Remove Signup
    if (command.StartsWith("!raid remove"))
    {
        await RemoveSignup(message);
        return;
    }
    // Roster
    if (command.StartsWith("!raid roster"))
    {
        await Roster(message);
        return;
    }

    //Raid Info
    if (command.StartsWith("!raid info"))
    {
        await RaidInfo(message);
        return;
    }  

    //Raid Composition
    if (command.StartsWith("!raid comp"))
    {
        await RaidComp (message);
        return;
    }

    // Register Character
    if (command.StartsWith("!register"))
    {
    await RegisterCharacter(message);
    return;
    }

    // My Character
    if (command == "!mychar")
    {
    await MyCharacter(message);
    return;
    }

    // Who Am I
    if (command == "!whoami")
    {
    await WhoAmI(message);
    return;
    }    

    // Unregister
    if (command == "!unregister")
    {
    await Unregister(message);
    return;
    }
    
    //Characters
    if (command == "!characters")
    {
        await Characters(message);
        return;
        
    }
    // Change raid character or role
    if (command.StartsWith("!raid change"))
    {
    await ChangeRaid(message);
    return;
    }


    }
    
    async Task SetRaidChannel(SocketMessage message)
    {
    if (message.Author is not SocketGuildUser guildUser ||
        !guildUser.GuildPermissions.ManageChannels)
    {
        await message.Channel.SendMessageAsync(
            "You need Manage Channels permission to change raid channels."
        );
        return;
    }

    var parts = message.Content.Split(
        ' ', StringSplitOptions.RemoveEmptyEntries);

    if (parts.Length != 3)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid setchannel <raid>"
        );
        return;
    }
    var raidName = parts[2];

    var raid = raids.FirstOrDefault(
    r => r.Name.Equals(
        raidName,
        StringComparison.OrdinalIgnoreCase));

    if (raid == null)
    {
        await message.Channel.SendMessageAsync(
            "Raid not found."
        );
        return;
    }
    var oldChannelId = raid.ChannelId;

    if (oldChannelId != 0 && oldChannelId != message.Channel.Id)
    {
    Console.WriteLine(
        $"Raid {raid.Name} moved from channel {oldChannelId} to {message.Channel.Id}");
    }
    raid.ChannelId = message.Channel.Id;
    SaveRaids();

        await message.Channel.SendMessageAsync(
            $"✅ {raid.Name} is now assigned to this Discord channel."
    );
    }

    async Task CreateRaid(SocketMessage message)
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
        CreatedBy = message.Author.Username,
        ChannelId = message.Channel.Id
        };

        var existingRaid = raids.FirstOrDefault(
            r => r.Name.Equals(
                raid.Name,
                StringComparison.OrdinalIgnoreCase));

        if (existingRaid != null)
        {
            await message.Channel.SendMessageAsync(
                "A raid with that name already exists."
            );
            return;
        }

        raids.Add(raid);
        SaveRaids();
        
        await message.Channel.SendMessageAsync(
            $"✅ Raid Created\n\nName: {raid.Name}\nDate: {raid.Date}\nCreated By: {raid.CreatedBy}"

        );

        return;
    }

    async Task DeleteRaid(SocketMessage message)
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
    
    raids.RemoveAll(
        r => r.Name.Equals(
        raidName,
        StringComparison.OrdinalIgnoreCase));

    SaveRaids();

    signups.RemoveAll(
        s => s.RaidName.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase));

    SaveSignups();

    await message.Channel.SendMessageAsync(
        $"❌ Raid '{raidName}' and all signups removed."
    );
    }

    async Task RaidList(SocketMessage message)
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
    }
    
    async Task SignUpRaid(SocketMessage message)
    {
    var parts = message.Content.Split(
        ' ', StringSplitOptions.RemoveEmptyEntries);

    // Check that the correct number of arguments was entered
    if (parts.Length != 5)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid signup <raid> <character> <Tank|Healer|DPS>"
        );
        return;
    }

    // Extract the raid, character and role
    var raidName = parts[2];
    var characterName = parts[3];
    var role = parts[4];

    var raid = raids.FirstOrDefault(
    r => r.Name.Equals(
        raidName,
        StringComparison.OrdinalIgnoreCase));

        if (raid == null)
    {
    await message.Channel.SendMessageAsync(
        "Raid not found."
    );
    return;
    }
    
    if (raid.ChannelId != 0 && raid.ChannelId != message.Channel.Id)
    {
    await message.Channel.SendMessageAsync(
        "Please sign up in the raid's assigned Discord channel."
    );
    return;
    }

    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No Character Registered."
    );
        return;
    }

    var existingSignup = signups.FirstOrDefault(
        s =>
            s.RaidName.Equals(parts[2], StringComparison.OrdinalIgnoreCase)
            && s.DiscordUserId == message.Author.Id
    );

    if (existingSignup != null)
    {
        await message.Channel.SendMessageAsync(
            "You are already signed up for this raid."
        );
        return;
    }

    var signup = new RaidSignup
    {
    RaidName = raidName,
    PlayerName = characterName,
    Role = role,
    DiscordUserId = message.Author.Id
    };

    signups.Add(signup);

    SaveSignups();

    await message.Channel.SendMessageAsync(
        $"✅ {message.Author.Username} signed up for {signup.RaidName} as {signup.Role}"
    );
    }

    // Change the character or role for an existing raid signup
    async Task ChangeRaid(SocketMessage message)
    {
    var parts = message.Content.Split(
        ' ', StringSplitOptions.RemoveEmptyEntries);

    // Check the command has all required information
    if (parts.Length != 5)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid change <raid> <character> <Tank|Healer|DPS>"
        );
        return;
    }

    var raidName = parts[2];
    var characterName = parts[3];
    var role = parts[4];

    // Check the role is valid
    if (!new[] { "Tank", "Healer", "DPS" }
        .Contains(role, StringComparer.OrdinalIgnoreCase))
    {
        await message.Channel.SendMessageAsync(
            "Please choose Tank, Healer or DPS."
        );
        return;
    }

    // Find the user's registered characters
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No characters registered."
        );
        return;
    }

    // Include characters from older registrations
    var characters = registration.Characters.ToList();

    if (!string.IsNullOrWhiteSpace(registration.CharacterName) &&
        !characters.Contains(
            registration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        characters.Add(registration.CharacterName);
    }

    // Make sure the selected character belongs to this user
    var selectedCharacter = characters.FirstOrDefault(
        c => c.Equals(
            characterName,
            StringComparison.OrdinalIgnoreCase));

    if (selectedCharacter == null)
    {
        await message.Channel.SendMessageAsync(
            "That character is not registered to your Discord account."
        );
        return;
    }

    // Find this user's existing signup using their Discord ID
    var signup = signups.FirstOrDefault(
        s =>
            s.RaidName.Equals(
                raidName,
                StringComparison.OrdinalIgnoreCase)
            && s.DiscordUserId == message.Author.Id);

    if (signup == null)
    {
        await message.Channel.SendMessageAsync(
            "You are not signed up for this raid."
        );
        return;
    }

    // Remember the old details
    var oldCharacter = signup.PlayerName;
    var oldRole = signup.Role;

    // Update the existing signup
    signup.PlayerName = selectedCharacter;
    signup.Role = role;

    // Save the changes to JSON
    SaveSignups();

    await message.Channel.SendMessageAsync(
        $"✅ Raid signup updated!\n" +
        $"Old: {oldCharacter} - {oldRole}\n" +
        $"New: {signup.PlayerName} - {signup.Role}"
    );
    }    
    
    async Task RemoveSignup(SocketMessage message)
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

        var raid = raids.FirstOrDefault(
            r => r.Name.Equals(raidName, StringComparison.OrdinalIgnoreCase));

        if (raid == null)
        {
            await message.Channel.SendMessageAsync("Raid not found.");
            return;
        }

        if (raid.ChannelId != 0 && raid.ChannelId != message.Channel.Id)
        {
            await message.Channel.SendMessageAsync(
            "Please remove your signup in the raid's assigned Discord channel."
            );
            return;
        }
        var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

        if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No character registered."
        );
        return;
    }

        var signupToRemove = signups.FirstOrDefault(
            s =>
                s.RaidName.Equals(raidName, StringComparison.OrdinalIgnoreCase)
                && s.DiscordUserId== message.Author.Id
        );

        if (signupToRemove == null)
        {
            await message.Channel.SendMessageAsync(
                "You are not signed up for this raid."
            );
            return;
        }

    signups.Remove(signupToRemove);
    SaveSignups();

    if (rosterMessageIds.TryGetValue(raidName, out var messageId))
    {
    if (rosterChannelIds.TryGetValue(raidName, out var channelId))
    {
        Console.WriteLine($"Saved roster channel for {raidName}: {channelId}");
    }
    
    var rosterChannel = rosterChannelIds.TryGetValue(raidName, out var savedChannelId)
    ? client.GetChannel(savedChannelId) as IMessageChannel
    : null;

    var existingMessage = rosterChannel != null
    ? await rosterChannel.GetMessageAsync(messageId)
    : null;

        var updatedRoster = signups
    .Where(s => s.RaidName.Equals(
        raidName,
        StringComparison.OrdinalIgnoreCase))
    .ToList();
    var updatedResponse =
    $"Roster for {raidName}\n\n" +
    $"Tanks\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}\n\n" +
    $"Healers\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}\n\n" +
    $"DPS\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}";

        Console.WriteLine(
            existingMessage != null
                ? $"Roster message retrieved for removal from {raidName}"
                : $"Roster message not found for {raidName}");
        if (rosterChannel != null && existingMessage != null)
    {
        await rosterChannel.ModifyMessageAsync(
            messageId,
            msg => msg.Content = updatedResponse
        );

        Console.WriteLine($"Live roster updated after removal from {raidName}");
    }
    }
        await message.Channel.SendMessageAsync(
            $"❌ {message.Author.Username} removed from {raidName}"
        );

        return;
    }
    
    async Task Roster(SocketMessage message)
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

        var raid = raids.FirstOrDefault(
    r => r.Name.Equals(
        raidName,
        StringComparison.OrdinalIgnoreCase));

    if (raid == null)
    {
    await message.Channel.SendMessageAsync("Raid not found.");
    return;
    }
    Console.WriteLine($"Raid assigned channel: {raid.ChannelId}");
    Console.WriteLine($"Roster command channel: {message.Channel.Id}");
    if (raid.ChannelId != 0 && raid.ChannelId != message.Channel.Id)
    {
    await message.Channel.SendMessageAsync(
        "Please create the roster in the raid's assigned Discord channel."
    );
    return;
    }

        var roster = signups
            .Where(s =>
                s.RaidName.Equals(
                    raidName,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        var tanks = roster.Where(
            r => r.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase));

        var healers = roster.Where(
            r => r.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase));

        var dps = roster.Where(
            r => r.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase));

        var response =
            $"Roster for {raidName}\n\n" +
            $"Tanks\n{string.Join("\n", tanks.Select(t => "- " + t.PlayerName))}\n\n" +
            $"Healers\n{string.Join("\n", healers.Select(h => "- " + h.PlayerName))}\n\n" +
            $"DPS\n{string.Join("\n", dps.Select(d => "- " + d.PlayerName))}";

    if (rosterMessageIds.TryGetValue(raidName, out var oldMessageId) &&
    rosterChannelIds.TryGetValue(raidName, out var oldChannelId))
    {
    Console.WriteLine(
        $"Previous roster for {raidName}: Message {oldMessageId}, Channel {oldChannelId}");
        var previousChannel = client.GetChannel(oldChannelId) as IMessageChannel;
        if (oldChannelId != message.Channel.Id)
    {
    Console.WriteLine(
        $"Roster channel change detected for {raidName}: " +
        $"{oldChannelId} -> {message.Channel.Id}");
    }

        if (previousChannel != null)
    {
    var previousMessage = await previousChannel.GetMessageAsync(oldMessageId);

    Console.WriteLine(
        previousMessage != null
            ? $"Previous roster message exists for {raidName}"
            : $"Previous roster message not found for {raidName}");
            if (oldChannelId != message.Channel.Id &&
    previousMessage is IUserMessage oldRoster)
    {
    await oldRoster.ModifyAsync(m =>
        m.Content = $"📦 ARCHIVED - {raidName} roster moved to another channel");

    Console.WriteLine($"Archived previous roster for {raidName}");
    }
    }

    Console.WriteLine(
    previousChannel != null
        ? $"Previous roster channel found for {raidName}"
        : $"Previous roster channel unavailable for {raidName}");
    }
 
    if (rosterMessageIds.TryGetValue(raidName, out var trackedMessageId) &&
    rosterChannelIds.TryGetValue(raidName, out var trackedChannelId) &&
    trackedChannelId == message.Channel.Id &&
    await message.Channel.GetMessageAsync(trackedMessageId) != null)
    {
    await message.Channel.SendMessageAsync(
        $"A roster for {raidName} is already tracked in this channel."
    );
    return;
    }

        var rosterMessage = await message.Channel.SendMessageAsync(response);
        Console.WriteLine($"Roster Message ID: {rosterMessage.Id}");
        rosterMessageIds[raidName] = rosterMessage.Id;
        rosterChannelIds[raidName] = message.Channel.Id;
        Console.WriteLine($"Roster Channel ID for {raidName}: {message.Channel.Id}");
        SaveRosterMessages();
        SaveRosterChannels();
        return;
    }

    async Task RaidInfo(SocketMessage message)
    {
    var parts = message.Content.Split(' ');

    if (parts.Length < 3)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid info <raid>"
        );
        return;
    }

    var raidName = parts[2];

    var raid = raids.FirstOrDefault(
        r => r.Name.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase));

    if (raid == null)
    {
        await message.Channel.SendMessageAsync(
            "Raid not found."
        );
        return;
    }

    if (raid.ChannelId != 0 && raid.ChannelId != message.Channel.Id)
    {
    await message.Channel.SendMessageAsync(
        "Please sign up in the raid's assigned Discord channel."
    );
    return;
    }

    var roster = signups
        .Where(s => s.RaidName.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase))
        .ToList();

    var tanks = roster.Count(
        r => r.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase));

    var healers = roster.Count(
        r => r.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase));

    var dps = roster.Count(
        r => r.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase));

    await message.Channel.SendMessageAsync(
        $"Raid: {raid.Name}\n" +
        $"Date: {raid.Date}\n" +
        $"Created By: {raid.CreatedBy}\n\n" +
        $"Tanks: {tanks}\n" +
        $"Healers: {healers}\n" +
        $"DPS: {dps}\n" +
        $"Total Players: {roster.Count}"
    );
    }

    async Task RaidComp(SocketMessage message)
    {
    var parts = message.Content.Split(' ');

    if (parts.Length < 3)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !raid comp <raid>"
        );
        return;
    }

    var raidName = parts[2];

    var roster = signups
        .Where(s =>
            s.RaidName.Equals(
                raidName,
                StringComparison.OrdinalIgnoreCase))
        .ToList();

    var tanks = roster.Count(
        r => r.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase));

    var healers = roster.Count(
        r => r.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase));

    var dps = roster.Count(
        r => r.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase));

    await message.Channel.SendMessageAsync(
        $"Raid Composition: {raidName}\n\n" +
        $"Tanks: {tanks} / 2 {(tanks >= 2 ? "✅" : "⚠️")}\n" +
        $"Healers: {healers} / 5 {(healers >= 5 ? "✅" : "⚠️")}\n" +
        $"DPS: {dps} / 18 {(dps >= 18 ? "✅" : "⚠️")}\n\n" +
        $"Total: {roster.Count} / 25"
    );
    }
        
    List<CharacterRegistration> LoadRegistrations()
    {
    if (!File.Exists(RegistrationFile))
        return new List<CharacterRegistration>();

    var json = File.ReadAllText(RegistrationFile);

    return JsonSerializer.Deserialize<List<CharacterRegistration>>(json)
        ?? new List<CharacterRegistration>();
    }

    void SaveRegistrations()
    {
    var json = JsonSerializer.Serialize(
        registrations,
        new JsonSerializerOptions
        {
            WriteIndented = true
        });
 
    File.WriteAllText(RegistrationFile, json);
    }   


    async Task RegisterCharacter(SocketMessage message)
    {
    var parts = message.Content.Split(' ');

    if (parts.Length < 2)
    {
        await message.Channel.SendMessageAsync(
            "Usage: !register <character>"
        );
        return;
    }

   // Find the Discord user's existing registration
    var existing = registrations.FirstOrDefault(
    r => r.DiscordUserId == message.Author.Id);

    var characterName = parts[1];

    if (existing != null)
    {
    // Preserve the original registered character
    if (!string.IsNullOrWhiteSpace(existing.CharacterName) &&
        !existing.Characters.Contains(
            existing.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        existing.Characters.Add(existing.CharacterName);
    }

    // Prevent registering the same character twice
    if (existing.Characters.Contains(
        characterName,
        StringComparer.OrdinalIgnoreCase))
    {
        await message.Channel.SendMessageAsync(
            "This character is already registered."
        );
        return;
    }

    // Add the new character
    existing.Characters.Add(characterName);
    }
    else
    {
    // Create a registration for a new Discord user
    registrations.Add(new CharacterRegistration
    {
        DiscordUserId = message.Author.Id,
        CharacterName = characterName,
        Characters = new List<string> { characterName }
    });
    }

    SaveRegistrations();

    await message.Channel.SendMessageAsync(
        $"✅ Registered character: {parts[1]}"
    );
    }
    
    async Task MyCharacter(SocketMessage message)
    {
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No character registered."
        );
        return;
    }

    await message.Channel.SendMessageAsync(
        $"Registered Character: {registration.CharacterName}"
    );
    }

     async Task WhoAmI(SocketMessage message)
    {
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No character registered."
        );
        return;
    }

    await message.Channel.SendMessageAsync(
        $"Discord User: {message.Author.Username}\n" +
        $"Character: {registration.CharacterName}\n" +
        $"Discord ID: {message.Author.Id}"
    );
    }
    
    async Task Unregister(SocketMessage message)
    {
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No character registered."
        );
        return;
    }

    registrations.Remove(registration);

    SaveRegistrations();

    await message.Channel.SendMessageAsync(
        $"✅ Character {registration.CharacterName} unregistered."
    );
    }

    List<Raid> LoadRaids()
        {
        if (!File.Exists(RaidFile))
            return new List<Raid>();

        var json = File.ReadAllText(RaidFile);

        return JsonSerializer.Deserialize<List<Raid>>(json)
            ?? new List<Raid>();
        }

    List<RaidSignup> LoadSignups()
        {
        if (!File.Exists(SignupFile))
            return new List<RaidSignup>();

        var json = File.ReadAllText(SignupFile);

        return JsonSerializer.Deserialize<List<RaidSignup>>(json)
            ?? new List<RaidSignup>();
        }

    void SaveRaids()
        {
        var json = JsonSerializer.Serialize(
            raids,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(RaidFile, json);
        }

    void SaveSignups()
        {
        var json = JsonSerializer.Serialize(
            signups,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(SignupFile, json);
        }
    
    void SaveRosterMessages()
    {
    var json = JsonSerializer.Serialize(
        rosterMessageIds,
        new JsonSerializerOptions { WriteIndented = true });

    File.WriteAllText(RosterMessageFile, json);
    }
    
    void SaveRosterChannels()
    {
    var json = JsonSerializer.Serialize(
        rosterChannelIds,
        new JsonSerializerOptions { WriteIndented = true });

    File.WriteAllText(RosterChannelFile, json);
    }
    
    Dictionary<string, ulong> LoadRosterMessages()
    {
    if (!File.Exists(RosterMessageFile))
    {
        return new Dictionary<string, ulong>(
            StringComparer.OrdinalIgnoreCase);
    }

    var json = File.ReadAllText(RosterMessageFile);

    var savedMessages =
        JsonSerializer.Deserialize<Dictionary<string, ulong>>(json);

    return new Dictionary<string, ulong>(
        savedMessages ?? new Dictionary<string, ulong>(),
        StringComparer.OrdinalIgnoreCase);
    }
    
    Dictionary<string, ulong> LoadRosterChannels()
    {
    if (!File.Exists(RosterChannelFile))
    {
        return new Dictionary<string, ulong>(
            StringComparer.OrdinalIgnoreCase);
    }

    var json = File.ReadAllText(RosterChannelFile);

    var savedChannels =
        JsonSerializer.Deserialize<Dictionary<string, ulong>>(json);

    return new Dictionary<string, ulong>(
        savedChannels ?? new Dictionary<string, ulong>(),
        StringComparer.OrdinalIgnoreCase);
    }

    // Display all characters registered to a Discord user
    async Task Characters(SocketMessage message)
    {
    // Find the user's registration
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == message.Author.Id);

    if (registration == null)
    {
        await message.Channel.SendMessageAsync(
            "No characters registered."
        );
        return;
    }

    // Get all registered characters
    var characters = registration.Characters.ToList();

    // Include the original character from older registrations
    if (!string.IsNullOrWhiteSpace(registration.CharacterName) &&
        !characters.Contains(
            registration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        characters.Insert(0, registration.CharacterName);
    }

    if (characters.Count == 0)
    {
        await message.Channel.SendMessageAsync(
            "No characters registered."
        );
        return;
    }

    // Format the names for Discord
    var characterList = string.Join(
        "\n",
        characters.Select(c => $"- {c}")
    );

    await message.Channel.SendMessageAsync(
        $"Your Characters:\n{characterList}"
    );
    }
    
    // Handle Discord button clicks
    async Task ButtonClicked(SocketMessageComponent component)
    {
    var buttonId = component.Data.CustomId;

    // Keep our original test button working
    if (buttonId == "test-button")
    {
        await component.RespondAsync(
            "✅ Your button click worked!",
            ephemeral: true);
        return;
    }

    // Split the button ID into action and raid name
    var parts = buttonId.Split(':', 2);

    if (parts.Length != 2)
    {
        await component.RespondAsync(
            "Unknown button.",
            ephemeral: true);
        return;
    }

    var action = parts[0];
    var raidName = parts[1];
    var raid = raids.FirstOrDefault(
      r => r.Name.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase));

    if (raid == null)   
    {
        await component.RespondAsync(
            "Raid not found.",
            ephemeral: true);
        return;
    }

    if (raid.ChannelId != 0 &&
        raid.ChannelId != component.Channel.Id)
    {
        await component.RespondAsync(
            "Please use raid buttons in the raid's assigned Discord channel.",
            ephemeral: true);
        return;
    }

    string response = "unknown raid button";

    switch (action)
    {
       case "raid-tank":

    // Find the Discord user's registered characters
    var tankRegistration = registrations.FirstOrDefault(
        r => r.DiscordUserId == component.User.Id);

    if (tankRegistration == null)
    {
        await component.RespondAsync(
            "You have no registered characters. Use !register first.",
            ephemeral: true);
        return;
    }

    // Get all registered characters
    var tankCharacters = tankRegistration.Characters.ToList();

    // Include characters from older registrations
    if (!string.IsNullOrWhiteSpace(tankRegistration.CharacterName) &&
        !tankCharacters.Contains(
            tankRegistration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        tankCharacters.Insert(0, tankRegistration.CharacterName);
    }

    if (tankCharacters.Count == 0)
    {
        await component.RespondAsync(
            "You have no registered characters.",
            ephemeral: true);
        return;
    }

    // Build Tank character dropdown
    var tankMenu = new SelectMenuBuilder()
        .WithPlaceholder("Choose your tank character")
        .WithCustomId($"character-select:{raidName}:Tank")
        .WithMinValues(1)
        .WithMaxValues(1);

    foreach (var character in tankCharacters)
    {
        tankMenu.AddOption(character, character);
    }

    var tankComponents = new ComponentBuilder()
        .WithSelectMenu(tankMenu)
        .Build();

    await component.RespondAsync(
        $"🛡️ Choose your Tank character for {raidName}:",
        components: tankComponents,
        ephemeral: true);

    return;

    case "raid-healer":

    // Find the Discord user's registered characters
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == component.User.Id);

    if (registration == null)
    {
        await component.RespondAsync(
            "You have no registered characters. Use !register first.",
            ephemeral: true);
        return;
    }

    // Get the user's characters
    var characters = registration.Characters.ToList();

    // Include characters from older registrations
    if (!string.IsNullOrWhiteSpace(registration.CharacterName) &&
        !characters.Contains(
            registration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        characters.Insert(0, registration.CharacterName);
    }

    if (characters.Count == 0)
    {
        await component.RespondAsync(
            "You have no registered characters.",
            ephemeral: true);
        return;
    }

    // Create a dropdown containing registered characters
    var menu = new SelectMenuBuilder()
        .WithPlaceholder("Choose your healer character")
        .WithCustomId($"character-select:{raidName}:Healer")
        .WithMinValues(1)
        .WithMaxValues(1);

    foreach (var character in characters)
     {
        menu.AddOption(character, character);
     }

     var components = new ComponentBuilder()
        .WithSelectMenu(menu)
        .Build();

        await component.RespondAsync(
        $"💚 Choose your character for {raidName}:",
        components: components,
        ephemeral: true);

        return;

        case "raid-dps":

    // Find the user's registered characters
    var dpsRegistration = registrations.FirstOrDefault(
        r => r.DiscordUserId == component.User.Id);

    if (dpsRegistration == null)
    {
        await component.RespondAsync(
            "You have no registered characters. Use !register first.",
            ephemeral: true);
        return;
    }

    // Get registered characters
    var dpsCharacters = dpsRegistration.Characters.ToList();

    // Include characters from older registrations
    if (!string.IsNullOrWhiteSpace(dpsRegistration.CharacterName) &&
        !dpsCharacters.Contains(
            dpsRegistration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        dpsCharacters.Insert(0, dpsRegistration.CharacterName);
    }

    if (dpsCharacters.Count == 0)
    {
        await component.RespondAsync(
            "You have no registered characters.",
            ephemeral: true);
        return;
    }

    // Create DPS character dropdown
    var dpsMenu = new SelectMenuBuilder()
        .WithPlaceholder("Choose your DPS character")
        .WithCustomId($"character-select:{raidName}:DPS")
        .WithMinValues(1)
        .WithMaxValues(1);

    foreach (var character in dpsCharacters)
    {
        dpsMenu.AddOption(character, character);
    }

    var dpsComponents = new ComponentBuilder()
        .WithSelectMenu(dpsMenu)
        .Build();

    await component.RespondAsync(
        $"⚔️ Choose your DPS character for {raidName}:",
        components: dpsComponents,
        ephemeral: true);

    return;

     case "raid-leave":

    // Find this user's signup for the selected raid
    var signupToRemove = signups.FirstOrDefault(
        s => s.RaidName.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase)
            && s.DiscordUserId == component.User.Id);

    if (signupToRemove == null)
    {
        await component.RespondAsync(
            $"You are not signed up for {raidName}.",
            ephemeral: true);
        return;
    }

    // Remove the signup
    signups.Remove(signupToRemove);

    // Save the updated signup list
    SaveSignups();

    await component.RespondAsync(
        $"🚪 You have left {raidName}.",
        ephemeral: true);

    return;
    }

    await component.RespondAsync(
        response,
        ephemeral: true);
    }
    // Handle character selection and save raid signup
    async Task CharacterSelected(SocketMessageComponent component)
    {
    var customId = component.Data.CustomId;

    if (!customId.StartsWith("character-select:"))
    {
        await component.RespondAsync(
            "Unknown character selection.",
            ephemeral: true);
        return;
    }

    var parts = customId.Split(':', 3);

    if (parts.Length != 3)
    {
        await component.RespondAsync(
            "Invalid character selection.",
            ephemeral: true);
        return;
    }

    var raidName = parts[1];
    var role = parts[2];
    var characterName = component.Data.Values.FirstOrDefault();

    if (string.IsNullOrWhiteSpace(characterName))
    {
        await component.RespondAsync(
            "No character selected.",
            ephemeral: true);
        return;
    }

    // Check the raid exists
    var raid = raids.FirstOrDefault(
        r => r.Name.Equals(
            raidName,
            StringComparison.OrdinalIgnoreCase));

    if (raid == null)
    {
        await component.RespondAsync(
            "Raid not found.",
            ephemeral: true);
        return;
    }
    if (raid.ChannelId != 0 && raid.ChannelId != component.Channel.Id)
    {
    await component.RespondAsync(
        "Please sign up in the raid's assigned Discord channel.",
        ephemeral: true);
    return;
    }

    // Find the user's registered characters
    var registration = registrations.FirstOrDefault(
        r => r.DiscordUserId == component.User.Id);

    if (registration == null)
    {
        await component.RespondAsync(
            "No characters registered.",
            ephemeral: true);
        return;
    }

    // Include older registrations
    var characters = registration.Characters.ToList();

    if (!string.IsNullOrWhiteSpace(registration.CharacterName) &&
        !characters.Contains(
            registration.CharacterName,
            StringComparer.OrdinalIgnoreCase))
    {
        characters.Add(registration.CharacterName);
    }

    // Verify character ownership
    var selectedCharacter = characters.FirstOrDefault(
        c => c.Equals(
            characterName,
            StringComparison.OrdinalIgnoreCase));

    if (selectedCharacter == null)
    {
        await component.RespondAsync(
            "That character is not registered to you.",
            ephemeral: true);
        return;
    }

    // Prevent duplicate signups
    var existingSignup = signups.FirstOrDefault(
        s => s.RaidName.Equals(
            raid.Name,
            StringComparison.OrdinalIgnoreCase)
            && s.DiscordUserId == component.User.Id);

    if (existingSignup != null)
    {
        await component.RespondAsync(
            "You are already signed up for this raid.",
            ephemeral: true);
        return;
    }

    // Create the signup
    var signup = new RaidSignup
    {
        RaidName = raid.Name,
        PlayerName = selectedCharacter,
        Role = role,
        DiscordUserId = component.User.Id
    };

    signups.Add(signup);
    SaveSignups();

    if (rosterMessageIds.TryGetValue(raid.Name, out var messageId))
    {
        if (rosterChannelIds.TryGetValue(raid.Name, out var channelId))
    {
    Console.WriteLine($"Saved roster channel for {raid.Name}: {channelId}");
    }
    
    var rosterChannel = rosterChannelIds.TryGetValue(raid.Name, out var savedChannelId)
    ? client.GetChannel(savedChannelId) as IMessageChannel
    : null;

    Console.WriteLine(
    rosterChannel != null
        ? $"Roster channel resolved for {raid.Name}"
        : $"Roster channel unavailable for {raid.Name}");

   var existingMessage = rosterChannel != null
    ? await rosterChannel.GetMessageAsync(messageId)
    : null;

    var updatedRoster = signups
    .Where(s => s.RaidName.Equals(
        raid.Name,
        StringComparison.OrdinalIgnoreCase))
    .ToList();
    var updatedResponse =
    $"Roster for {raid.Name}\n\n" +
    $"Tanks\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("Tank", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}\n\n" +
    $"Healers\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("Healer", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}\n\n" +
    $"DPS\n{string.Join("\n", updatedRoster
        .Where(s => s.Role.Equals("DPS", StringComparison.OrdinalIgnoreCase))
        .Select(s => "- " + s.PlayerName))}";
    if (existingMessage != null && rosterChannel != null)
    {
    await rosterChannel.ModifyMessageAsync(
    messageId,
    msg => msg.Content = updatedResponse
    );

    Console.WriteLine($"Live roster updated for {raid.Name}");
    }

    Console.WriteLine(
        existingMessage != null
            ? $"Roster message retrieved for {raid.Name}"
            : $"Roster message not found for {raid.Name}");
    }

    await component.RespondAsync(
        $"✅ {selectedCharacter} signed up for {raid.Name} as {role}!",
        ephemeral: true);
    }