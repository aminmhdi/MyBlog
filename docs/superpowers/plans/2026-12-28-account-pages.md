# Account pages redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give all 29 account screens the site's own look, layout and wording.

**Architecture:** Each stock screen gets a `.cshtml` in this project whose `@model` is the built-in page model (`Microsoft.AspNetCore.Identity.UI.V5.Pages.Account[.Manage].Internal.*`). Identity's own convention then supplies the working logic, so no `.cshtml.cs` is added. Two layouts carry the frame: one panel for signed-out screens, menu plus panel for settings.

**Tech Stack:** ASP.NET Core 10 Razor Pages, Identity UI 10.0.15, Bootstrap 5, jQuery validation.

**Spec:** `docs/superpowers/specs/2026-12-28-account-pages-design.md`

## Global Constraints

- No changes to page addresses, emails, the database or any `.cshtml.cs`; no new libraries.
- Wording: "Sign in", "Sign out", "Create account". Sentence case.
- Every field name, handler name, hidden field and `returnUrl` of the built-in templates is kept.
- Write built-in models as full names in `@model`: importing their namespace clashes with this project's own `RegisterModel`, `IndexModel` and `ManageNavPages`.
- Works in light and dark mode, and at 360 px wide.
- Not committed by the implementer: a push to `main` deploys.

## Review Focus

- Google sign-in not configured: no divider, button, menu entry or developer note.
- Account made with Google, so without a password: "Password" opens the set-password screen; deletion doesn't ask for a password.
- Server-side errors (wrong password, taken email) show in an error box; no empty box when only a field is wrong.
- `returnUrl` survives sign in, create account, Google and the two-factor steps.
- Long email address or display name on a phone: wraps, no sideways scrolling.

### Task 1: Frame

**Files:** in `src/MyBlog.Web/Areas/Identity/Pages/Account/`: create `_ViewStart.cshtml`, `_AccountLayout.cshtml`, `_ExternalLogins.cshtml`, `_PasswordRules.cshtml`, `Manage/_Layout.cshtml`; modify `Manage/_ManageNav.cshtml`. Modify `Pages/Shared/_LoginPartial.cshtml`, `wwwroot/css/site.css`.

**Interfaces, produces:**
- Both layouts print `ViewData["Title"]` as the heading and load the validation scripts, so pages contain only their content.
- `_ExternalLogins` takes `(IList<AuthenticationScheme>? Schemes, string? ReturnUrl)` and prints nothing without schemes.
- `_PasswordRules` prints `<div id="password-rules">`; password fields point to it with `aria-describedby`.
- CSS: `.account`, `.account-settings`, `.account-nav`, `.account-lead`, `.account-links`, `.account-part`.

- [ ] Build: `dotnet build src/MyBlog.Web` succeeds.

### Task 2: Signed-out screens (16)

AccessDenied, ConfirmEmail, ConfirmEmailChange, ExternalLogin, ForgotPassword, ForgotPasswordConfirmation, Lockout, Login, LoginWith2fa, LoginWithRecoveryCode, Logout, Register, RegisterConfirmation, ResendEmailConfirmation, ResetPassword, ResetPasswordConfirmation.

- [ ] Each shows one heading, one short line, one main button. Confirmation screens lead to the next step.

### Task 3: Settings screens (13)

Index, Email, ChangePassword, SetPassword, ExternalLogins, TwoFactorAuthentication, EnableAuthenticator, ShowRecoveryCodes, GenerateRecoveryCodes, ResetAuthenticator, Disable2fa, PersonalData, DeletePersonalData.

- [ ] The deletion warning says what goes: comments, reactions and ratings; and that an author must hand over posts first.

### Task 4: Check in the running app

Run against a scratch database and a fake mail server, with and without Google configured.

- [ ] Full journey works: create account, confirm by email, sign in, wrong password, edit profile, change email, change password, turn on two-factor, sign in with a code and with a recovery code, turn it off, reset password, download data, delete account.
- [ ] Each Review Focus line checked.
- [ ] Screenshots of the main screens in light, dark and at phone width.
- [ ] `dotnet test` passes.
