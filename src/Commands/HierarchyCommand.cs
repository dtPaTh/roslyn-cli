using System.CommandLine;
using System.Text.Json;
using RoslynCli.Analysis;

namespace RoslynCli.Commands;

public static class HierarchyCommand
{
    public static Command Build()
    {
        var typeArg = new Argument<string>("type", "Type name to analyze");
        var pathArg = new Argument<string>("path", "File or directory to search");
        var solutionOpt = new Option<FileInfo?>("--solution", "Solution file for full semantic resolution");

        var cmd = new Command("hierarchy", "Show base classes, interfaces, and derived types") { typeArg, pathArg, solutionOpt };

        cmd.SetHandler(async (type, path, solution) =>
        {
            if (solution != null)
            {
                var result = await SemanticAnalyzer.GetHierarchyAsync(type, solution.FullName);
                Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions.Default));
                return;
            }

            var files = GetCsFiles(path);
            var result2 = SyntaxAnalyzer.GetHierarchy(type, files);
            Console.WriteLine(JsonSerializer.Serialize(result2, JsonOptions.Default));
        }, typeArg, pathArg, solutionOpt);

        return cmd;
    }

    private static IEnumerable<string> GetCsFiles(string path) =>
        File.Exists(path) ? [path] : Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories);
}
