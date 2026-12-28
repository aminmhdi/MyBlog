# Account pages redesign — Design

Date: 2026-12-28. Approved by the owner in conversation, for all 29 screens.

## Intent

Readers sign up to comment, react or rate. The account pages should look as finished as the rest of the site, so readers trust them with an email and password. Today 25 of the 29 screens are Microsoft's stock Identity pages and don't match the blog.

## Goals

- **Signed-out screens:** one narrow panel with a single task and one main button. The Google button appears only when Google sign-in is configured; the developer note about external services goes away.
- **Settings:** a side menu like the admin area's, with content in panels. On phones the menu sits above the content.
- **Look:** the site's fonts, blues and sand accent, in light and dark mode.
- **Wording:** "Sign in", "Sign out" and "Create account" everywhere, including the site header. Password rules show before typing.
- **Deleting an account** is kept apart from downloading your data, with a clear warning.

## Non-goals

- A scannable QR code for two-factor setup (needs a library). The key is typed in.
- The text and look of the emails.
- New account features.

## Constraints

- Page addresses, the database and how sign-in works stay the same.
- No new libraries. Bootstrap 5 and jQuery validation are already served locally.
- Every current action keeps working, including the built-in ones we only restyle.

## Approaches

1. **Our own template for every screen, on top of the existing sign-in logic. Chosen.** Fixes look, layout and wording without touching security code.
2. Restyle with CSS only: smaller, but can't fix the wording, the layout or the developer notes.
3. Rewrite the pages and their logic: full control, but adds security risk for no visual gain.

## Calls made by Claude (owner may override)

- The settings menu says "Google" when that is the only outside sign-in; the page also lists any others.
- The header shows the reader's name without "Hello … !".
- Icons are inline SVGs, as in the admin area.
