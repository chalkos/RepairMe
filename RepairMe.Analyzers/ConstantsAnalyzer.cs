using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace RepairMe.Analyzers
{
    /// <summary>
    /// Keeps every constant in the RepairMeConstants class. Reports constants, literal-initialised static readonly
    /// fields and numeric literals declared anywhere else, and any reference to the class by name instead of the
    /// project's global <c>using static</c>.
    /// </summary>
    /// <remarks>
    /// Numeric literals are allowed when they are neutral arithmetic (0, 1, 2, 0.5, and -1 through unary minus),
    /// an enum member's value, an attribute argument, or the default of a field or property on a [Serializable]
    /// type, where saved settings declare their own defaults.
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ConstantsAnalyzer : DiagnosticAnalyzer
    {
        private const string ConstantsClass = "RepairMeConstants";
        private const string Category = "Maintainability";

        internal static readonly DiagnosticDescriptor ConstOutsideConstants = new(
            "RM0001",
            "Constant declared outside RepairMeConstants",
            "Constant '{0}' must be declared in RepairMeConstants",
            Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

        internal static readonly DiagnosticDescriptor NumericLiteralOutsideConstants = new(
            "RM0002",
            "Numeric literal outside RepairMeConstants",
            "Numeric literal '{0}' must be a RepairMeConstants value or computed from one",
            Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

        internal static readonly DiagnosticDescriptor LiteralStaticReadonly = new(
            "RM0003",
            "Literal-initialised static readonly field outside RepairMeConstants",
            "Static readonly field '{0}' is initialised from literals and must be declared in RepairMeConstants",
            Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

        internal static readonly DiagnosticDescriptor QualifiedConstantsReference = new(
            "RM0004",
            "RepairMeConstants referenced by name",
            "Refer to constants as Group.Name through the project's global using static, not through '{0}'",
            Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

        private static readonly double[] NeutralValues = { 0, 1, 2, 0.5 };

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
            ImmutableArray.Create(ConstOutsideConstants, NumericLiteralOutsideConstants, LiteralStaticReadonly,
                QualifiedConstantsReference);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeField, SyntaxKind.FieldDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeLocal, SyntaxKind.LocalDeclarationStatement);
            context.RegisterSyntaxNodeAction(AnalyzeNumericLiteral, SyntaxKind.NumericLiteralExpression);
            context.RegisterSyntaxNodeAction(AnalyzeIdentifier, SyntaxKind.IdentifierName);
        }

        // The global using static is generated code, so only hand-written aliases and qualified names are reported.
        private static void AnalyzeIdentifier(SyntaxNodeAnalysisContext context)
        {
            var identifier = (IdentifierNameSyntax)context.Node;
            if (identifier.Identifier.Text != ConstantsClass)
                return;

            var reported = identifier.Parent is QualifiedNameSyntax qualified && qualified.Right == identifier
                ? qualified
                : (SyntaxNode)identifier;
            context.ReportDiagnostic(Diagnostic.Create(QualifiedConstantsReference, reported.GetLocation(), reported.ToString()));
        }

        private static void AnalyzeField(SyntaxNodeAnalysisContext context)
        {
            var field = (FieldDeclarationSyntax)context.Node;
            if (InConstantsClass(field))
                return;

            var isConst = field.Modifiers.Any(SyntaxKind.ConstKeyword);
            var isLiteralStaticReadonly = field.Modifiers.Any(SyntaxKind.StaticKeyword)
                                          && field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);

            foreach (var variable in field.Declaration.Variables)
            {
                if (isConst)
                    Report(context, ConstOutsideConstants, variable.Identifier);
                else if (isLiteralStaticReadonly && variable.Initializer != null && ContainsLiteral(variable.Initializer))
                    Report(context, LiteralStaticReadonly, variable.Identifier);
            }
        }

        private static void AnalyzeLocal(SyntaxNodeAnalysisContext context)
        {
            var local = (LocalDeclarationStatementSyntax)context.Node;
            if (!local.IsConst || InConstantsClass(local))
                return;

            foreach (var variable in local.Declaration.Variables)
                Report(context, ConstOutsideConstants, variable.Identifier);
        }

        private static void AnalyzeNumericLiteral(SyntaxNodeAnalysisContext context)
        {
            var literal = (LiteralExpressionSyntax)context.Node;
            if (IsNeutral(literal.Token.Value)
                || InConstantsClass(literal)
                || literal.FirstAncestorOrSelf<EnumMemberDeclarationSyntax>() != null
                || literal.FirstAncestorOrSelf<AttributeArgumentSyntax>() != null
                || IsSerializableMemberDefault(literal))
                return;

            context.ReportDiagnostic(Diagnostic.Create(NumericLiteralOutsideConstants, literal.GetLocation(), literal.Token.Text));
        }

        private static void Report(SyntaxNodeAnalysisContext context, DiagnosticDescriptor descriptor, SyntaxToken identifier)
            => context.ReportDiagnostic(Diagnostic.Create(descriptor, identifier.GetLocation(), identifier.Text));

        private static bool InConstantsClass(SyntaxNode node)
            => node.Ancestors().OfType<ClassDeclarationSyntax>().Any(c => c.Identifier.Text == ConstantsClass);

        private static bool ContainsLiteral(SyntaxNode node)
            => node.DescendantNodesAndSelf().Any(n => n.IsKind(SyntaxKind.NumericLiteralExpression)
                                                      || n.IsKind(SyntaxKind.StringLiteralExpression)
                                                      || n.IsKind(SyntaxKind.InterpolatedStringExpression));

        private static bool IsNeutral(object? value)
            => value switch
            {
                int i => NeutralValues.Contains(i),
                uint u => NeutralValues.Contains(u),
                long l => NeutralValues.Contains(l),
                ulong ul => NeutralValues.Contains(ul),
                float f => NeutralValues.Contains(f),
                double d => NeutralValues.Contains(d),
                decimal m => NeutralValues.Contains((double)m),
                _ => false,
            };

        private static bool IsSerializableMemberDefault(SyntaxNode literal)
        {
            var initializer = literal.FirstAncestorOrSelf<EqualsValueClauseSyntax>();
            var member = initializer?.Parent switch
            {
                VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax field } => (MemberDeclarationSyntax)field,
                PropertyDeclarationSyntax property => property,
                _ => null,
            };

            return member?.Parent is TypeDeclarationSyntax type
                   && type.AttributeLists.SelectMany(list => list.Attributes)
                       .Any(attribute => attribute.Name.ToString() is "Serializable" or "System.Serializable" or "SerializableAttribute");
        }
    }
}
