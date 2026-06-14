using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace WhereDidItEnd.PluginGenerator;

[Generator]
public class PluginRegistrationGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<ImmutableArray<string?>> pluginClasses = context.SyntaxProvider
           .CreateSyntaxProvider(IsPluginClass, GetPluginInfo)
           .Where(m => m is not null)
           .Collect();

        context.RegisterSourceOutput(pluginClasses, GenerateRegistration);
    }

    private static bool IsPluginClass(SyntaxNode node, CancellationToken ct)
    {
        if(node is not ClassDeclarationSyntax classDecl) return false;

        if(classDecl.BaseList is null) return false;

        foreach(BaseTypeSyntax baseType in classDecl.BaseList.Types)
        {
            string typeName = GetSimpleTypeName(baseType.Type);

            if(typeName == "IPlugin") return true;
        }

        return false;
    }

    private static string? GetPluginInfo(GeneratorSyntaxContext context, CancellationToken ct)
    {
        if(context.Node is not ClassDeclarationSyntax classDecl) return null;

        if(classDecl.Modifiers.Any(m => m.IsKind(SyntaxKind.AbstractKeyword))) return null;

        string? namespaceName = GetNamespace(classDecl);
        string  className     = classDecl.Identifier.Text;

        return string.IsNullOrEmpty(namespaceName) ? className : $"{namespaceName}.{className}";
    }

    private static void GenerateRegistration(SourceProductionContext context, ImmutableArray<string?> plugins)
    {
        var validPlugins = plugins.Where(p => p is not null).ToList();

        if(validPlugins.Count == 0) return;

        var sb = new StringBuilder();
        sb.AppendLine("namespace WhereDidItEnd.Plugins;");
        sb.AppendLine();
        sb.AppendLine("partial class PluginRegistry");
        sb.AppendLine("{");
        sb.AppendLine("    private static partial void RegisterPluginsImpl()");
        sb.AppendLine("    {");

        foreach(string? plugin in validPlugins)
        {
            if(plugin is null) continue;

            sb.AppendLine($"        RegisterPlugin(new {plugin}());");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");

        context.AddSource("PluginRegistry.g.cs", sb.ToString());
    }

    private static string GetSimpleTypeName(TypeSyntax typeSyntax)
    {
        return typeSyntax switch
               {
                   IdentifierNameSyntax ins => ins.Identifier.Text,
                   QualifiedNameSyntax qns  => qns.Right.Identifier.Text,
                   GenericNameSyntax gns    => gns.Identifier.Text,
                   _                        => ""
               };
    }

    private static string? GetNamespace(SyntaxNode? node)
    {
        while(node is not null)
        {
            if(node is NamespaceDeclarationSyntax ns) return ns.Name.ToString();

            if(node is FileScopedNamespaceDeclarationSyntax fsns) return fsns.Name.ToString();

            node = node.Parent;
        }

        return null;
    }
}