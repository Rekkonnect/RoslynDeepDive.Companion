using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using RoslynDeepDive.Companion.Shared;
using RoslynDeepDive.Companion.Workspaces;

LessonConsole.Header("Generating members: scaffolding a counter and a report method");

//lang=C#
var source = """
namespace Telemetry;

public sealed class Metrics
{
    public int Count { get; private set; }
}
""";

using var session = WorkspaceFactory.Create(source, "GeneratorDemo", "Metrics.cs");
var document = session.Document;
var editor = await DocumentEditor.CreateAsync(document);
var generator = editor.Generator;
var root = (CompilationUnitSyntax)(await document.GetSyntaxRootAsync())!;
var classDeclaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();

var field = generator.FieldDeclaration(
    "_reports",
    generator.TypeExpression(SpecialType.System_Int32),
    Accessibility.Private);
var method = generator.MethodDeclaration(
    "Report",
    returnType: generator.TypeExpression(SpecialType.System_String),
    accessibility: Accessibility.Public,
    statements:
    [
        generator.ReturnStatement(generator.LiteralExpression("healthy")),
    ]);

editor.ReplaceNode(classDeclaration, generator.AddMembers(classDeclaration, field, method));

var changedDocument = editor.GetChangedDocument();
var changedRoot = (CompilationUnitSyntax)(await changedDocument.GetSyntaxRootAsync())!;

LessonConsole.Section("Generated members");
var changedField = changedRoot.DescendantNodes().OfType<FieldDeclarationSyntax>()
    .Single(declaration => declaration.Declaration.Variables.Any(variable => variable.Identifier.Text == "_reports"));
var changedMethod = changedRoot.DescendantNodes().OfType<MethodDeclarationSyntax>()
    .Single(declaration => declaration.Identifier.Text == "Report");
LessonConsole.Code(changedField.NormalizeWhitespace(eol: "\n").ToFullString());
LessonConsole.Code(changedMethod.NormalizeWhitespace(eol: "\n").ToFullString());

var memberCount = changedRoot.DescendantNodes().OfType<MemberDeclarationSyntax>()
    .Count(member => member.Parent is ClassDeclarationSyntax);
LessonConsole.Result("members in Metrics", memberCount);
LessonConsole.Note("The generator chose the spelling; the document editor only inserted the generated nodes.");
