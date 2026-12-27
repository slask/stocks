using FastEndpoints;
using FluentValidation;

namespace StocksAPI.Backoffice.SetColorSyncable;

public class SetColorSyncableValidator : Validator<SetColorSyncableRequest>
{
    public SetColorSyncableValidator()
    {
        RuleFor(x => x.IsSyncable)
            .NotNull().WithMessage("IsSyncable is required");
    }
}
