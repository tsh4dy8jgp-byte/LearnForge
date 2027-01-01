using Labs.Cli;
using Labs.Engine;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var kit = Kit.Locate();
if (args is not ["--no-rebuild", ..] && Freshness.IsStale(kit)) return Freshness.Rebuild;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
return await new CommandLine(kit, Console.Out).Run(args is ["--no-rebuild", ..] ? args[1..] : args, stop.Token);
