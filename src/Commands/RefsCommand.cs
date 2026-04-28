using System.CommandLine;
using System.Text.Json;
using RoslynCli.Analysis;

namespace RoslynCli.Commands;

public static class RefsCommand
{
    public static Command Build()
    {
        var symbolArg = new Argument<string>("symbol", "Symbol name to find references for");
        var pathArg = new Argument<string>("path", "Directory to search");
        var solutionOpt = new Option<FileInfo?>("--solution", "Solution file for semantic resolution");

        var cmd = new Command("refs", "Find all usages of a symbol") { symbolArg, pathArg, solutionOpt };

        cmd.SetHandler(async (symbol, path, solution) =>
        {
            if (solution != null)
            {
                var result = await SemanticAnalyzer.FindRefsAsync(symbol, solution.FullName);
                Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions.Default));
                return;
            }

            var files = Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories);
            var result2 = SyntaxAnalyzer.FindRefs(symbol, files);
            Console.WriteLine(JsonSerializer.Serialize(result2, JsonOptions.Default));
        }, symbolArg, pathArg, solutionOpt);

        return cmd;
    }
}
