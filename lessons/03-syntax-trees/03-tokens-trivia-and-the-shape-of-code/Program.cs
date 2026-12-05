using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RoslynDeepDive.Companion.Roslyn;
using RoslynDeepDive.Companion.Shared;

LessonConsole.Header("Tokens, trivia and the shape of code: a flagged configuration file");

//lang=C#
const string source = """
using System;

namespace Flags;

/// <summary>Feature switches for the checkout flow.</summary>
public static class CheckoutFlags
{
    // The legacy path is kept for one release.
    public const bool NewCart = true;

#if DEBUG
    public const string Channel = "debug";
#else
    public const string Channel = "release";
#endif

    /* Temporary switch until the migration lands. */
    public const bool FastLane = false;
}
""";

var tree = CompilationFactory.Parse(source);
var root = tree.GetRoot();
var trivia = root.DescendantTrivia(descendIntoTrivia: false).ToArray();

var comments = trivia.Count(item => item.IsKind(SyntaxKind.SingleLineCommentTrivia)
    || item.IsKind(SyntaxKind.MultiLineCommentTrivia)
    || item.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
    || item.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));
var directives = trivia.Count(item => item.IsDirective);
var whitespace = trivia.Count(item => item.IsKind(SyntaxKind.WhitespaceTrivia));
var endOfLines = trivia.Count(item => item.IsKind(SyntaxKind.EndOfLineTrivia));

LessonConsole.Section("Counting the text the grammar leaves out");
LessonConsole.Result("comments", comments);
LessonConsole.Result("directives", directives);
LessonConsole.Result("whitespace pieces", whitespace);
LessonConsole.Result("line breaks", endOfLines);
LessonConsole.Result("outer trivia", trivia.Length);
LessonConsole.Result("with structured trivia", root.DescendantTrivia(descendIntoTrivia: true).Count());

LessonConsole.Section("The structured pieces");
foreach (var structured in trivia.Where(item => item.GetStructure() is not null))
{
    LessonConsole.Bullet($"{structured.Kind()} @ {Display.Location(structured.GetLocation())}");
}

LessonConsole.Section("Trivia belongs to a token");
var commentOwner = root.DescendantTokens()
    .First(token => token.LeadingTrivia.Any(item => item.IsKind(SyntaxKind.MultiLineCommentTrivia)));
LessonConsole.Result("token after the block comment", commentOwner.Text);
LessonConsole.Result("its leading trivia", string.Join(", ", commentOwner.LeadingTrivia.Select(item => item.Kind().ToString())));
var fastLane = root.DescendantTokens().First(token => token.Text == "FastLane");
LessonConsole.Result("FastLane token kind", fastLane.Kind());
LessonConsole.Result("previous token", fastLane.GetPreviousToken().Kind());
LessonConsole.Note("Comments and directives live on tokens as leading or trailing trivia; the token stream alone does not show them.");
