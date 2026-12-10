using Platform.Workflow.Abstractions;

namespace Sample.Services;

/// <summary>Khởi chạy workflow cho demo Onboarding.</summary>
public static class OnboardingWorkflowRunner
{
    /// <summary>
    /// Chạy workflow, trả <c>WorkflowInstanceId</c>; engine không chạy được ⇒ <c>null</c> để demo dùng id in-memory.
    /// </summary>
    public static async Task<string?> TryStartAsync(
        IWorkflowService workflowService,
        string workflowDefinitionId,
        string processCode,
        string correlationId,
        CancellationToken cancellationToken)
    {
        try
        {
            var runResult = await workflowService.RunAsync(
                workflowDefinitionId,
                new Dictionary<string, object> { ["ProcessCode"] = processCode },
                correlationId: correlationId,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(runResult?.WorkflowInstanceId) ? null : runResult.WorkflowInstanceId;
        }
        catch
        {
            // Fallback in-memory demo (giữ nguyên hành vi trước khi tách khỏi controller).
            return null;
        }
    }
}
