using System.CommandLine;
using System.Text.Json;
using RoslynCli.Analysis;

namespace RoslynCli.Commands;

public static class CallsCommand
{
    public static Command Build()
    {
        var methodArg = new Argument<string>("method", "Method name to analyze");
        var fileArg = new Argument<FileInfo>("file", "C# file containing the method");
        var solutionOpt = new Option<FileInfo?>("--solution", "Solution file for semantic resolution");
        var typeOpt = new Option<string?>("--type", "Containing type name (disambiguates overloads)");

        var cmd = new Command("calls", "Show what a method calls") { methodArg, fileArg, solutionOpt, typeOpt };

        cmd.SetHandler(async (method, file, solution, type) =>
        {
            if (solution != null)
            {
                var result = await SemanticAnalyzer.GetCallsAsync(method, solution.FullName, type);
                Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions.Default));
                return;
            }

            var result2 = SyntaxAnalyzer.GetCalls(method, file.FullName);
            Console.WriteLine(JsonSerializer.Serialize(result2, JsonOptions.Default));
        }, methodArg, fileArg, solutionOpt, typeOpt);

        return cmd;
    }
}
