using PersonalSite.Application.Common.Results;
using PersonalSite.Application.Common.Validation;

namespace PersonalSite.Application.Assistant;

/// <summary>
/// Refusals before anything is looked up. The codes are part of the API contract. What goes wrong later is an event in
/// the answer (<see cref="AssistantFailed"/>), because by then the visitor already has the passages.
/// </summary>
public static class AssistantErrors
{
    /// <summary>As if the assistant didn't exist (404).</summary>
    public static readonly Error Disabled = new("assistant.disabled", "The assistant is switched off.", ErrorKind.NotFound);

    public static readonly Error QuestionRequired = Invalid(FieldErrorCodes.Required);

    public static readonly Error QuestionTooLong = Invalid(FieldErrorCodes.TooLong);

    private static Error Invalid(string code) => new Error(
        "assistant.invalid_question", $"Ask something, in at most {AssistantService.QuestionMaxLength} characters.", ErrorKind.Validation)
        .ForField("question", code);
}
