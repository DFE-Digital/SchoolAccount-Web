// Short names for the handler types that tests substitute, so test fields stay readable.
global using ActionHandler = SchoolAccount.Application.Abstractions.Messaging.IQueryHandler<
    SchoolAccount.Application.Features.Collect.Actions.GetAction.GetActionQuery,
    SchoolAccount.Application.Features.Collect.Actions.GetAction.GetActionResponse
>;
global using FeedbackCommandHandler = SchoolAccount.Application.Abstractions.Messaging.ICommandHandler<SchoolAccount.Application.Features.Feedback.FeedbackCommand>;
