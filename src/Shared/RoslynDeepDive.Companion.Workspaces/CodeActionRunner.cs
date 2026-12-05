using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;

namespace RoslynDeepDive.Companion.Workspaces;

/// <summary>
/// The same path a host uses to preview and apply a code action: ask for its
/// operations, take the resulting solution, and read the changed document.
/// </summary>
public static class CodeActionRunner
{
    public static async Task<Document> ApplyFirstAsync(
        Document document,
        CodeAction action,
        CancellationToken cancellationToken = default)
    {
        var operations = await action.GetOperationsAsync(cancellationToken).ConfigureAwait(false);
        var apply = operations.OfType<ApplyChangesOperation>().Single();
        return apply.ChangedSolution.GetDocument(document.Id) ?? document;
    }

    public static async Task<string> ApplyFirstTextAsync(
        Document document,
        CodeAction action,
        CancellationToken cancellationToken = default)
    {
        var changed = await ApplyFirstAsync(document, action, cancellationToken).ConfigureAwait(false);
        return (await changed.GetTextAsync(cancellationToken).ConfigureAwait(false)).ToString();
    }
}
