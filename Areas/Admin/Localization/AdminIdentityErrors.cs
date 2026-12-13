using Microsoft.AspNetCore.Identity;
using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Localization
{
    // Identity's messages (weak password, name taken …) in the dashboard language.
    public class AdminIdentityErrors : IdentityErrorDescriber
    {
        private static IdentityError E(IdentityError e, string text, params object?[] args)
        {
            e.Description = T(text, args);
            return e;
        }

        public override IdentityError PasswordTooShort(int length) =>
            E(base.PasswordTooShort(length), "Passwords must be at least {0} characters.", length);

        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            E(base.PasswordRequiresNonAlphanumeric(), "Passwords must have at least one symbol (for example @ or #).");

        public override IdentityError PasswordRequiresDigit() =>
            E(base.PasswordRequiresDigit(), "Passwords must have at least one number (0-9).");

        public override IdentityError PasswordRequiresLower() =>
            E(base.PasswordRequiresLower(), "Passwords must have at least one lowercase letter (a-z).");

        public override IdentityError PasswordRequiresUpper() =>
            E(base.PasswordRequiresUpper(), "Passwords must have at least one uppercase letter (A-Z).");

        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
            E(base.PasswordRequiresUniqueChars(uniqueChars), "Passwords must use at least {0} different characters.", uniqueChars);

        public override IdentityError PasswordMismatch() =>
            E(base.PasswordMismatch(), "The current password is incorrect");

        public override IdentityError DuplicateUserName(string userName) =>
            E(base.DuplicateUserName(userName), "The username \"{0}\" is already taken.", userName);

        public override IdentityError DuplicateEmail(string email) =>
            E(base.DuplicateEmail(email), "The email \"{0}\" is already used by another account.", email);

        public override IdentityError InvalidUserName(string? userName) =>
            E(base.InvalidUserName(userName), "Use letters, numbers and . _ @ + - only (no spaces)");

        public override IdentityError InvalidEmail(string? email) =>
            E(base.InvalidEmail(email), "Enter a valid email");

        public override IdentityError UserAlreadyInRole(string role) =>
            E(base.UserAlreadyInRole(role), "The account already has the {0} role.", role);

        public override IdentityError ConcurrencyFailure() =>
            E(base.ConcurrencyFailure(), "Someone else changed this account at the same time. Open it again and retry.");

        public override IdentityError DefaultError() =>
            E(base.DefaultError(), "Something went wrong. Please try again.");
    }
}
