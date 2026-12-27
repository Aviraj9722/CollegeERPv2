using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace CollegeERP.Services;

// The framework's own messages for values it cannot read. Each runs per message, in the language of that request.
public sealed class LocalizedModelBindingMessages(IStringLocalizerFactory factory) : IConfigureOptions<MvcOptions>
{
    public void Configure(MvcOptions options)
    {
        var localizer = factory.Create(typeof(SharedResource));
        var messages = options.ModelBindingMessageProvider;
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => localizer["The value '{0}' is not valid for {1}.", value, field]);
        messages.SetMissingBindRequiredValueAccessor(field => localizer["A value for {0} is missing.", field]);
        messages.SetMissingKeyOrValueAccessor(() => localizer["A value is required."]);
        messages.SetMissingRequestBodyRequiredValueAccessor(() => localizer["A value is required."]);
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => localizer["The value '{0}' is not valid.", value]);
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => localizer["The value is not valid."]);
        messages.SetNonPropertyValueMustBeANumberAccessor(() => localizer["The value must be a number."]);
        messages.SetUnknownValueIsInvalidAccessor(field => localizer["The value is not valid for {0}.", field]);
        messages.SetValueIsInvalidAccessor(value => localizer["The value '{0}' is not valid.", value]);
        messages.SetValueMustBeANumberAccessor(field => localizer["{0} must be a number.", field]);
        messages.SetValueMustNotBeNullAccessor(value => localizer["The value '{0}' is not valid.", value]);
    }
}

// Only the errors a person can cause on the change password page. Other Identity errors are never shown.
public sealed class LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer) : IdentityErrorDescriber
{
    public override IdentityError PasswordMismatch() => new()
    {
        Code = nameof(PasswordMismatch), Description = localizer["Incorrect password."]
    };

    public override IdentityError PasswordTooShort(int length) => new()
    {
        Code = nameof(PasswordTooShort), Description = localizer["Passwords must be at least {0} characters.", length]
    };

    public override IdentityError ConcurrencyFailure() => new()
    {
        Code = nameof(ConcurrencyFailure), Description = localizer["This record was changed by someone else. Try again."]
    };
}
