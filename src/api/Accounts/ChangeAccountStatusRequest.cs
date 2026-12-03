using OnePlatform.Clearing.Accounts.Domain.Enums;

namespace OnePlatform.Api.Accounts;

public sealed record ChangeAccountStatusRequest(
    AccountStatus Status,
    string Reason
);