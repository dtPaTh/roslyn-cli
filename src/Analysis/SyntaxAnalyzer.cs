using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using RoslynCli.Models;

namespace RoslynCli.Analysis;

public static class SyntaxAnalyzer
{
    public static List<SymbolTypeInfo> GetSymbols(string filePath)
    {
        var code = File.ReadAllText(filePath);
        var tree = CSharpSyntaxTree.ParseText(code, path: filePath);
        var root = tree.GetRoot();
        var result = new List<SymbolTypeInfo>();

        foreach (var typeDecl in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
        {
            var kind = typeDecl switch
            {
                ClassDeclarationSyntax => "class",
                InterfaceDeclarationSyntax => "interface",
                EnumDeclarationSyntax => "enum",
                StructDeclarationSyntax => "struct",
                RecordDeclarationSyntax r => r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record",
                _ => "type"
            };

            var line = tree.GetLineSpan(typeDecl.Span).StartLinePosition.Line + 1;
            var members = GetMembers(typeDecl, tree);
            result.Add(new SymbolTypeInfo(kind, typeDecl.Identifier.Text, line, filePath, members));
        }

        return result;
    }

    private static List<MemberInfo> GetMembers(BaseTypeDeclarationSyntax typeDecl, SyntaxTree tree)
    {
        var members = new List<MemberInfo>();

        foreach (var member in typeDecl.DescendantNodes(n => n == typeDecl || n is not BaseTypeDeclarationSyntax))
        {
            var (kind, name, sig) = member switch
            {
                MethodDeclarationSyntax m => ("method", m.Identifier.Text, m.ToSignature()),
                ConstructorDeclarationSyntax c => ("constructor", c.Identifier.Text, c.ToSignature()),
                PropertyDeclarationSyntax p => ("property", p.Identifier.Text, p.ToSignature()),
                FieldDeclarationSyntax f => ("field", f.Declaration.Variables.First().Identifier.Text, f.ToSignature()),
                EventDeclarationSyntax e => ("event", e.Identifier.Text, e.ToSignature()),
                _ => (null, null, null)
            };

            if (kind == null) continue;

            var line = tree.GetLineSpan(member.Span).StartLinePosition.Line + 1;
            members.Add(new MemberInfo(kind, name!, line, sig!));
        }

        return members;
    }

    public static HierarchyInfo GetHierarchy(string typeName, IEnumerable<string> files)
    {
        HierarchyInfo? result = null;
        var derived = new List<DerivedTypeInfo>();

        foreach (var file in files)
        {
            var code = File.ReadAllText(file);
            var tree = CSharpSyntaxTree.ParseText(code, path: file);
            var root = tree.GetRoot();

            foreach (var typeDecl in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
            {
                var name = typeDecl.Identifier.Text;
                var line = tree.GetLineSpan(typeDecl.Span).StartLinePosition.Line + 1;

                if (name == typeName && result == null)
                {
                    var bases = new List<string>();
                    var interfaces = new List<string>();

                    if (typeDecl.BaseList != null)
                    {
                        foreach (var baseType in typeDecl.BaseList.Types)
                        {
                            var baseTypeName = baseType.Type.ToString();
                            if (typeDecl is ClassDeclarationSyntax && bases.Count == 0)
                                bases.Add(baseTypeName);
                            else
                                interfaces.Add(baseTypeName);
                        }
                    }

                    result = new HierarchyInfo(name, file, bases, interfaces, derived);
                }

                // Check if this type inherits from typeName
                if (typeDecl.BaseList != null)
                {
                    foreach (var baseType in typeDecl.BaseList.Types)
                    {
                        if (baseType.Type.ToString().Contains(typeName) && name != typeName)
                        {
                            derived.Add(new DerivedTypeInfo(name, file, line));
                            break;
                        }
                    }
                }
            }
        }

        return result ?? new HierarchyInfo(typeName, "", [], [], derived);
    }

    public static CallGraphInfo GetCalls(string methodName, string filePath)
    {
        var code = File.ReadAllText(filePath);
        var tree = CSharpSyntaxTree.ParseText(code, path: filePath);
        var root = tree.GetRoot();
        var calls = new List<CallInfo>();

        var method = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault(m => m.Identifier.Text == methodName);

        if (method != null)
        {
            foreach (var invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                var callName = invocation.Expression.ToString();
                var line = tree.GetLineSpan(invocation.Span).StartLinePosition.Line + 1;
                var containingType = invocation.Ancestors()
                    .OfType<BaseTypeDeclarationSyntax>()
                    .FirstOrDefault()?.Identifier.Text;
                calls.Add(new CallInfo(callName, line, containingType));
            }
        }

        return new CallGraphInfo(methodName, filePath, calls);
    }

    public static List<RefInfo> FindRefs(string symbolName, IEnumerable<string> files)
    {
        var results = new List<RefInfo>();

        foreach (var file in files)
        {
            var code = File.ReadAllText(file);
            var tree = CSharpSyntaxTree.ParseText(code, path: file);
            var root = tree.GetRoot();
            var lines = code.Split('\n');

            foreach (var identifier in root.DescendantTokens()
                .Where(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == symbolName))
            {
                var line = tree.GetLineSpan(identifier.Span).StartLinePosition.Line + 1;
                var context = lines[line - 1].Trim();
                results.Add(new RefInfo(file, line, context));
            }
        }

        return results;
    }
}

file static class SyntaxExtensions
{
    public static string ToSignature(this MethodDeclarationSyntax m) =>
        $"{m.Modifiers} {m.ReturnType} {m.Identifier}{m.TypeParameterList}{m.ParameterList}".Trim();

    public static string ToSignature(this ConstructorDeclarationSyntax c) =>
        $"{c.Modifiers} {c.Identifier}{c.ParameterList}".Trim();

    public static string ToSignature(this PropertyDeclarationSyntax p) =>
        $"{p.Modifiers} {p.Type} {p.Identifier}".Trim();

    public static string ToSignature(this FieldDeclarationSyntax f) =>
        $"{f.Modifiers} {f.Declaration}".Trim();

    public static string ToSignature(this EventDeclarationSyntax e) =>
        $"{e.Modifiers} event {e.Type} {e.Identifier}".Trim();
}
