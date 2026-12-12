using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AgentWars.Guardrails.Tests.Naming;

/// <summary>Walks one syntax tree and records every name that breaks the contract.</summary>
/// <remarks>
/// <para>Purpose: Holds the declaration rules of <see cref="NamingRules"/>.</para>
/// <para>When to use: Only from <see cref="NamingRules.Check"/>.</para>
/// <para>Expected outcome: <see cref="Violations"/> holds every violation after the walk.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NamingWalker : CSharpSyntaxWalker
{
    /// <summary>The path of the file, relative to the repository root.</summary>
    /// <remarks>
    /// <para>Purpose: Names the file in each violation and gives the expected namespace.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: The constructor argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly string _path;

    /// <summary>The violations found so far.</summary>
    /// <remarks>
    /// <para>Purpose: Collects results while the walk goes on.</para>
    /// <para>When to use: Read it through <see cref="Violations"/>.</para>
    /// <para>Expected outcome: Grows during the walk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<NamingViolation> _found = [];

    /// <summary>Starts a walk over one file.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the file's path.</para>
    /// <para>When to use: Once for each file.</para>
    /// <para>Expected outcome: A walker with no violations yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path relative to the repository root.</param>
    internal NamingWalker(string path) => _path = path;

    /// <summary>The violations found by the walk.</summary>
    /// <remarks>
    /// <para>Purpose: The walker's result.</para>
    /// <para>When to use: After <c>Visit</c> returns.</para>
    /// <para>Expected outcome: Violations in the order they were found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal IReadOnlyList<NamingViolation> Violations => _found;

    /// <summary>Checks the namespace and the file name, and walks on.</summary>
    /// <remarks>
    /// <para>Purpose: A namespace equals its folder path with dots, and a file holds a type of its own name.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a different namespace or a missing type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The compilation unit.</param>
    public override void VisitCompilationUnit(CompilationUnitSyntax node)
    {
        List<string> topLevelTypes =
        [
            .. node.DescendantNodes(child => child is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
                .Where(child => child is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
                .Select(child => child is BaseTypeDeclarationSyntax type ? type.Identifier.ValueText : ((DelegateDeclarationSyntax)child).Identifier.ValueText),
        ];
        if (topLevelTypes.Count > 0)
        {
            string expected = string.Join('.', _path.Split('/')[..^1]);
            BaseNamespaceDeclarationSyntax? declared = node.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
            string actual = declared?.Name.ToString() ?? "(none)";
            if (actual != expected)
            {
                Add(declared?.Name ?? (SyntaxNode)node, NamingRules.NamespaceRule, $"{actual}, expected {expected}");
            }

            string stem = Path.GetFileNameWithoutExtension(_path);
            if (!topLevelTypes.Contains(stem, StringComparer.Ordinal))
            {
                Add(node, NamingRules.FileNameRule, $"{stem} declares {string.Join(", ", topLevelTypes)}");
            }
        }

        base.VisitCompilationUnit(node);
    }

    /// <summary>Checks a class name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase and avoid the banned suffixes.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The class declaration.</param>
    public override void VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        CheckType(node.Identifier, false);
        base.VisitClassDeclaration(node);
    }

    /// <summary>Checks a struct name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase and avoid the banned suffixes.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The struct declaration.</param>
    public override void VisitStructDeclaration(StructDeclarationSyntax node)
    {
        CheckType(node.Identifier, false);
        base.VisitStructDeclaration(node);
    }

    /// <summary>Checks a record name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase and avoid the banned suffixes.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The record declaration.</param>
    public override void VisitRecordDeclaration(RecordDeclarationSyntax node)
    {
        CheckType(node.Identifier, false);
        base.VisitRecordDeclaration(node);
    }

    /// <summary>Checks an interface name.</summary>
    /// <remarks>
    /// <para>Purpose: An interface starts with <c>I</c> and a capital letter.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The interface declaration.</param>
    public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node)
    {
        CheckType(node.Identifier, true);
        base.VisitInterfaceDeclaration(node);
    }

    /// <summary>Checks an enum name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase and avoid the banned suffixes.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The enum declaration.</param>
    public override void VisitEnumDeclaration(EnumDeclarationSyntax node)
    {
        CheckType(node.Identifier, false);
        base.VisitEnumDeclaration(node);
    }

    /// <summary>Checks a delegate name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase and avoid the banned suffixes.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The delegate declaration.</param>
    public override void VisitDelegateDeclaration(DelegateDeclarationSyntax node)
    {
        CheckType(node.Identifier, false);
        base.VisitDelegateDeclaration(node);
    }

    /// <summary>Checks an enum member name.</summary>
    /// <remarks>
    /// <para>Purpose: Enum members are PascalCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The enum member.</param>
    public override void VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node)
    {
        CheckPascal(node.Identifier);
        base.VisitEnumMemberDeclaration(node);
    }

    /// <summary>Checks a method's name and its <c>Async</c> suffix.</summary>
    /// <remarks>
    /// <para>Purpose: Methods are PascalCase, and a method that returns a task ends in <c>Async</c>, except tests and <c>Main</c>. Overrides and explicit implementations keep the name of what they replace.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The method declaration.</param>
    public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        if (!IsInherited(node.Modifiers, node.ExplicitInterfaceSpecifier))
        {
            CheckPascal(node.Identifier);
            string name = node.Identifier.ValueText;
            if (ReturnsTask(node.ReturnType) && !name.EndsWith("Async", StringComparison.Ordinal) && name != "Main" && !IsTest(node))
            {
                Add(node.Identifier, "Async", name);
            }
        }

        base.VisitMethodDeclaration(node);
    }

    /// <summary>Checks a local function name.</summary>
    /// <remarks>
    /// <para>Purpose: Local functions are PascalCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The local function.</param>
    public override void VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        CheckPascal(node.Identifier);
        base.VisitLocalFunctionStatement(node);
    }

    /// <summary>Checks a property name.</summary>
    /// <remarks>
    /// <para>Purpose: Properties are PascalCase, unless they override or explicitly implement.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The property declaration.</param>
    public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node)
    {
        if (!IsInherited(node.Modifiers, node.ExplicitInterfaceSpecifier))
        {
            CheckPascal(node.Identifier);
        }

        base.VisitPropertyDeclaration(node);
    }

    /// <summary>Checks an event name.</summary>
    /// <remarks>
    /// <para>Purpose: Events are PascalCase, unless they override or explicitly implement.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The event declaration.</param>
    public override void VisitEventDeclaration(EventDeclarationSyntax node)
    {
        if (!IsInherited(node.Modifiers, node.ExplicitInterfaceSpecifier))
        {
            CheckPascal(node.Identifier);
        }

        base.VisitEventDeclaration(node);
    }

    /// <summary>Checks the names of an event field.</summary>
    /// <remarks>
    /// <para>Purpose: Events are PascalCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The event field declaration.</param>
    public override void VisitEventFieldDeclaration(EventFieldDeclarationSyntax node)
    {
        foreach (VariableDeclaratorSyntax variable in node.Declaration.Variables)
        {
            CheckPascal(variable.Identifier);
        }

        base.VisitEventFieldDeclaration(node);
    }

    /// <summary>Checks the names of a field.</summary>
    /// <remarks>
    /// <para>Purpose: A field is PascalCase when it is constant, <c>static readonly</c> or not private, and <c>_camelCase</c> otherwise.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The field declaration.</param>
    public override void VisitFieldDeclaration(FieldDeclarationSyntax node)
    {
        bool isConstant = node.Modifiers.Any(SyntaxKind.ConstKeyword);
        bool isStaticReadonly = node.Modifiers.Any(SyntaxKind.StaticKeyword) && node.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
        bool isVisible = node.Modifiers.Any(modifier => modifier.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword or SyntaxKind.ProtectedKeyword);
        foreach (VariableDeclaratorSyntax variable in node.Declaration.Variables)
        {
            if (isConstant || isStaticReadonly || isVisible)
            {
                CheckPascal(variable.Identifier);
                continue;
            }

            if (!NamingRules.UnderscoreCamelCase().IsMatch(variable.Identifier.ValueText))
            {
                Add(variable.Identifier, "Casing", $"{variable.Identifier.ValueText}, expected _camelCase");
            }

            CheckNumbers(variable.Identifier);
        }

        base.VisitFieldDeclaration(node);
    }

    /// <summary>Checks a parameter name.</summary>
    /// <remarks>
    /// <para>Purpose: Parameters are camelCase. The positional parameters of a record are PascalCase, because they become properties.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The parameter.</param>
    public override void VisitParameter(ParameterSyntax node)
    {
        if (node.Identifier.IsKind(SyntaxKind.IdentifierToken))
        {
            if (node.Parent?.Parent is RecordDeclarationSyntax)
            {
                CheckPascal(node.Identifier);
            }
            else
            {
                CheckCamel(node.Identifier);
            }
        }

        base.VisitParameter(node);
    }

    /// <summary>Checks the names of local variables.</summary>
    /// <remarks>
    /// <para>Purpose: Locals are camelCase. A local constant may also be PascalCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The variable declarator.</param>
    public override void VisitVariableDeclarator(VariableDeclaratorSyntax node)
    {
        bool isField = node.Parent?.Parent is FieldDeclarationSyntax or EventFieldDeclarationSyntax;
        if (!isField)
        {
            bool isConstant = node.Parent?.Parent is LocalDeclarationStatementSyntax local && local.IsConst;
            if (isConstant && NamingRules.PascalCase().IsMatch(node.Identifier.ValueText))
            {
                CheckNumbers(node.Identifier);
            }
            else
            {
                CheckCamel(node.Identifier);
            }
        }

        base.VisitVariableDeclarator(node);
    }

    /// <summary>Checks a foreach variable.</summary>
    /// <remarks>
    /// <para>Purpose: Locals are camelCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The foreach statement.</param>
    public override void VisitForEachStatement(ForEachStatementSyntax node)
    {
        CheckCamel(node.Identifier);
        base.VisitForEachStatement(node);
    }

    /// <summary>Checks a variable made by a pattern, an <c>out</c> argument or a deconstruction.</summary>
    /// <remarks>
    /// <para>Purpose: Locals are camelCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The designation.</param>
    public override void VisitSingleVariableDesignation(SingleVariableDesignationSyntax node)
    {
        CheckCamel(node.Identifier);
        base.VisitSingleVariableDesignation(node);
    }

    /// <summary>Checks a catch variable.</summary>
    /// <remarks>
    /// <para>Purpose: Locals are camelCase.</para>
    /// <para>When to use: Called by the walk.</para>
    /// <para>Expected outcome: A violation for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The catch declaration.</param>
    public override void VisitCatchDeclaration(CatchDeclarationSyntax node)
    {
        if (node.Identifier.IsKind(SyntaxKind.IdentifierToken))
        {
            CheckCamel(node.Identifier);
        }

        base.VisitCatchDeclaration(node);
    }

    /// <summary>Tells whether a member's name comes from somewhere else.</summary>
    /// <remarks>
    /// <para>Purpose: A member marked <c>override</c>, such as Godot's <c>_Ready</c>, and an explicit interface implementation keep the name of what they replace.</para>
    /// <para>When to use: Before checking a method, property or event name.</para>
    /// <para>Expected outcome: True for an override or an explicit implementation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modifiers">The member's modifiers.</param>
    /// <param name="explicitInterface">The explicit interface specifier, or null.</param>
    private static bool IsInherited(SyntaxTokenList modifiers, ExplicitInterfaceSpecifierSyntax? explicitInterface) =>
        explicitInterface is not null || modifiers.Any(SyntaxKind.OverrideKeyword);

    /// <summary>Tells whether a return type is a task.</summary>
    /// <remarks>
    /// <para>Purpose: A method that returns <c>Task</c> or <c>ValueTask</c> ends in <c>Async</c>.</para>
    /// <para>When to use: By the method check.</para>
    /// <para>Expected outcome: True for <c>Task</c>, <c>Task&lt;T&gt;</c>, <c>ValueTask</c> and <c>ValueTask&lt;T&gt;</c>, qualified or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The return type.</param>
    private static bool ReturnsTask(TypeSyntax type)
    {
        TypeSyntax simple = type is QualifiedNameSyntax qualified ? qualified.Right : type;
        string name = simple switch
        {
            GenericNameSyntax generic => generic.Identifier.ValueText,
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            _ => string.Empty,
        };
        return name is "Task" or "ValueTask";
    }

    /// <summary>Tells whether a method is a test.</summary>
    /// <remarks>
    /// <para>Purpose: Test methods carry <c>[Fact]</c> or <c>[Theory]</c>, and need no <c>Async</c> suffix.</para>
    /// <para>When to use: By the <c>Async</c> check.</para>
    /// <para>Expected outcome: True when either attribute is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="method">The method.</param>
    private static bool IsTest(MethodDeclarationSyntax method) =>
        method.AttributeLists.SelectMany(list => list.Attributes).Any(attribute =>
        {
            string name = attribute.Name is QualifiedNameSyntax qualified ? qualified.Right.ToString() : attribute.Name.ToString();
            return name is "Fact" or "Theory" or "FactAttribute" or "TheoryAttribute";
        });

    /// <summary>Checks a type name.</summary>
    /// <remarks>
    /// <para>Purpose: Types are PascalCase, interfaces start with <c>I</c> and a capital, and no type ends in a banned suffix.</para>
    /// <para>When to use: For each type declaration.</para>
    /// <para>Expected outcome: Violations for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="identifier">The type's name token.</param>
    /// <param name="isInterface">Whether the type is an interface.</param>
    private void CheckType(SyntaxToken identifier, bool isInterface)
    {
        string name = identifier.ValueText;
        CheckPascal(identifier);
        if (isInterface && !(name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1])))
        {
            Add(identifier, "Interface", name);
        }

        string? banned = NamingRules.BannedSuffixes.FirstOrDefault(suffix => name.EndsWith(suffix, StringComparison.Ordinal));
        if (banned is not null)
        {
            Add(identifier, "BannedSuffix", $"{name} ends in {banned}");
        }
    }

    /// <summary>Checks that a name is PascalCase and has no plan number.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by types, methods, properties, events, enum members and constants.</para>
    /// <para>When to use: For each such name.</para>
    /// <para>Expected outcome: Violations for a bad casing or a numbered name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="identifier">The name token.</param>
    private void CheckPascal(SyntaxToken identifier)
    {
        if (!NamingRules.PascalCase().IsMatch(identifier.ValueText))
        {
            Add(identifier, "Casing", identifier.ValueText);
        }

        CheckNumbers(identifier);
    }

    /// <summary>Checks that a parameter or local name is camelCase and has no plan number.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by parameters and locals. A name of underscores only is a discard and is allowed.</para>
    /// <para>When to use: For each such name.</para>
    /// <para>Expected outcome: Violations for a bad casing or a numbered name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="identifier">The name token.</param>
    private void CheckCamel(SyntaxToken identifier)
    {
        string name = identifier.ValueText;
        if (!name.All(letter => letter == '_') && !NamingRules.CamelCase().IsMatch(name))
        {
            Add(identifier, "Casing", name);
        }

        CheckNumbers(identifier);
    }

    /// <summary>Checks that a name carries no plan number or map layer number.</summary>
    /// <remarks>
    /// <para>Purpose: Identifiers say strategic or tactical, never <c>Res1</c> or <c>Tool2</c>.</para>
    /// <para>When to use: For each checked name.</para>
    /// <para>Expected outcome: A violation for a numbered name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="identifier">The name token.</param>
    private void CheckNumbers(SyntaxToken identifier)
    {
        if (NamingRules.NumberedName().IsMatch(identifier.ValueText))
        {
            Add(identifier, "Numbers", identifier.ValueText);
        }
    }

    /// <summary>Records a violation at a token.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a token into a line number.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: One more violation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="token">The token.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="name">The name or description.</param>
    private void Add(SyntaxToken token, string rule, string name) =>
        _found.Add(new NamingViolation(_path, token.GetLocation().GetLineSpan().StartLinePosition.Line + 1, rule, name));

    /// <summary>Records a violation at a node.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a node into a line number.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: One more violation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="name">The name or description.</param>
    private void Add(SyntaxNode node, string rule, string name) =>
        _found.Add(new NamingViolation(_path, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, rule, name));
}
