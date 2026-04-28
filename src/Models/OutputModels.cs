namespace RoslynCli.Models;

public record MemberInfo(string Kind, string Name, int Line, string Signature);
public record SymbolTypeInfo(string Kind, string Name, int Line, string File, List<MemberInfo> Members);

public record HierarchyInfo(
    string Type,
    string File,
    List<string> Bases,
    List<string> Interfaces,
    List<DerivedTypeInfo> Derived
);
public record DerivedTypeInfo(string Name, string File, int Line);

public record RefInfo(string File, int Line, string Context);

public record CallInfo(string Name, int Line, string? ContainingType);
public record CallGraphInfo(string Method, string File, List<CallInfo> Calls);
