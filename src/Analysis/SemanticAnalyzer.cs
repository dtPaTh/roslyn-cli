using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.MSBuild;
using RoslynCli.Models;

namespace RoslynCli.Analysis;

public static class SemanticAnalyzer
{
    private static bool _msbuildRegistered;

    private static void EnsureMsBuild()
    {
        if (_msbuildRegistered) return;
        MSBuildLocator.RegisterDefaults();
        _msbuildRegistered = true;
    }

    public static async Task<List<RefInfo>> FindRefsAsync(string symbolName, string solutionPath)
    {
        EnsureMsBuild();
        var results = new List<RefInfo>();

        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(solutionPath);

        foreach (var project in solution.Projects)
        {
            var compilation = await project.GetCompilationAsync();
            if (compilation == null) continue;

            foreach (var doc in project.Documents)
            {
                var tree = await doc.GetSyntaxTreeAsync();
                var root = await doc.GetSyntaxRootAsync();
                if (tree == null || root == null) continue;

                var model = compilation.GetSemanticModel(tree);
                var lines = (await doc.GetTextAsync()).Lines;

                foreach (var identifier in root.DescendantTokens()
                    .Where(t => t.ValueText == symbolName))
                {
                    var symbol = model.GetSymbolInfo(identifier.Parent!).Symbol
                        ?? model.GetDeclaredSymbol(identifier.Parent!);
                    if (symbol == null) continue;

                    var line = identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var context = lines[line - 1].ToString().Trim();
                    results.Add(new RefInfo(doc.FilePath ?? "", line, context));
                }
            }
        }

        return results;
    }

    public static async Task<CallGraphInfo> GetCallsAsync(string methodName, string solutionPath, string? containingType = null)
    {
        EnsureMsBuild();
        var calls = new List<CallInfo>();
        string foundFile = "";

        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(solutionPath);

        foreach (var project in solution.Projects)
        {
            var compilation = await project.GetCompilationAsync();
            if (compilation == null) continue;

            foreach (var doc in project.Documents)
            {
                var root = await doc.GetSyntaxRootAsync();
                if (root == null) continue;
                var tree = await doc.GetSyntaxTreeAsync();
                if (tree == null) continue;

                var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(m => m.Identifier.Text == methodName);

                if (containingType != null)
                    methods = methods.Where(m => m.Ancestors()
                        .OfType<BaseTypeDeclarationSyntax>()
                        .Any(t => t.Identifier.Text == containingType));

                foreach (var method in methods)
                {
                    foundFile = doc.FilePath ?? "";
                    var model = compilation.GetSemanticModel(tree);

                    foreach (var invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                    {
                        var line = tree.GetLineSpan(invocation.Span).StartLinePosition.Line + 1;
                        var symbol = model.GetSymbolInfo(invocation).Symbol;
                        var name = symbol?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                            ?? invocation.Expression.ToString();
                        var ct = symbol?.ContainingType?.Name;
                        calls.Add(new CallInfo(name, line, ct));
                    }
                }
            }
        }

        return new CallGraphInfo(methodName, foundFile, calls);
    }

    public static async Task<HierarchyInfo> GetHierarchyAsync(string typeName, string solutionPath)
    {
        EnsureMsBuild();

        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(solutionPath);

        INamedTypeSymbol? typeSymbol = null;
        foreach (var project in solution.Projects)
        {
            var compilation = await project.GetCompilationAsync();
            typeSymbol = compilation?.GetTypeByMetadataName(typeName)
                ?? compilation?.GlobalNamespace.GetMembers()
                    .OfType<INamespaceSymbol>()
                    .SelectMany(ns => ns.GetMembers().OfType<INamedTypeSymbol>())
                    .FirstOrDefault(t => t.Name == typeName);
            if (typeSymbol != null) break;
        }

        if (typeSymbol == null)
            return new HierarchyInfo(typeName, "", [], [], []);

        var bases = typeSymbol.BaseType is { SpecialType: not SpecialType.System_Object } b
            ? [b.Name] : new List<string>();
        var interfaces = typeSymbol.Interfaces.Select(i => i.Name).ToList();
        var location = typeSymbol.Locations.FirstOrDefault();
        var file = location?.SourceTree?.FilePath ?? "";

        var derived = await SymbolFinder.FindDerivedClassesAsync(typeSymbol, solution);
        var derivedList = derived
            .Select(d =>
            {
                var loc = d.Locations.FirstOrDefault();
                var line = loc?.GetLineSpan().StartLinePosition.Line + 1 ?? 0;
                return new DerivedTypeInfo(d.Name, loc?.SourceTree?.FilePath ?? "", line);
            })
            .ToList();

        return new HierarchyInfo(typeName, file, bases, interfaces, derivedList);
    }
}
