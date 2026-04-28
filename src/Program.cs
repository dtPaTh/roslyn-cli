using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Serialization;
using RoslynCli.Commands;

var root = new RootCommand("Roslyn-based C# code analyzer for Claude Code");
root.AddCommand(SymbolsCommand.Build());
root.AddCommand(HierarchyCommand.Build());
root.AddCommand(RefsCommand.Build());
root.AddCommand(CallsCommand.Build());

return await root.InvokeAsync(args);

namespace RoslynCli
{
    internal static class JsonOptions
    {
        public static readonly JsonSerializerOptions Default = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
    }
}
