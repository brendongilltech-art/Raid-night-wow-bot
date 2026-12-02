using Discord;
using Discord.WebSocket;

var config = new DiscordSocketConfig
{
    GatewayIntents =
        GatewayIntents.Guilds |
        GatewayIntents.GuildMessages |
        GatewayIntents.MessageContent
};

var client = new DiscordSocketClient(config);

client.Log += Log;
client.MessageReceived += MessageReceived;

var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");



await client.LoginAsync(
    TokenType.Bot,
    token
);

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
    Console.WriteLine($"Length: {message.Content.Length}");

    if (message.Author.IsBot)
        return;

    if (message.Content.Trim() == "!ping")
    {
        await message.Channel.SendMessageAsync("Pong!");
    }
}