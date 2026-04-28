using System.CommandLine;
using System.Text.Json;
using RoslynCli.Analysis;

namespace RoslynCli.Commands;

public static class SymbolsCommand
{
    public static Command Build()
    {
        var fileArg = new Argument<FileInfo>("file", "C# file to analyze");
        var cmd = new Command("symbols", "List all types and members with line numbers") { fileArg };

        cmd.SetHandler(file =>
        {
            var result = SyntaxAnalyzer.GetSymbols(file.FullName);
            Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions.Default));
        }, fileArg);

        return cmd;
    }
}
