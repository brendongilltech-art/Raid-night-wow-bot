using Discord;
using Discord.WebSocket;

var client = new DiscordSocketClient();

client.Log += Log;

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