# Admin dashboard redesign — Design

Date: 2026-12-27. Approved by the owner in conversation, with one change: Overview and Statistics become one page.

## Intent

The admin opens the area, sees how the blog is doing, and gets straight to work. Today admin is the public page layout with a row of pills, and the numbers are split over two pages.

## Goals

- **Frame:** admin has its own full-width layout: white side menu (the logo GIF has a white background), top bar with page title and page actions, slide-out menu on phones. Same fonts and blues as the site.
- **Dashboard** (replaces Overview and Statistics), top to bottom:
  - date range (default: last 30 days)
  - page views, visitor-days, sign-ups and engagement, each compared with the equally long period before
  - visits chart
  - latest comments (hide / delete) next to drafts
  - sign-ups and engagement charts
  - top posts, sources, engagement by post, daily numbers table
- **Lists:** posts, categories, comments and users share one table style with status labels, quieter actions, empty states, and sideways scrolling on narrow screens.
- **Post editor:** writing area left; status, publish, category and cover image in a panel on the right.
- **Bug fix:** a category name with an apostrophe breaks the delete confirmation, so the delete is submitted without asking.

## Non-goals

Dark mode; search, paging or bulk actions in the lists; new statistics; a comment approval queue (comments publish without approval).

## Constraints

- No new libraries, no database changes. Bootstrap 5, Chart.js and Quill are already served locally.
- Every current action keeps working, with the same authorization.

## Approaches

1. **Own layout on Bootstrap plus one small admin stylesheet. Chosen.** Reuses what is installed; public pages are untouched.
2. Ready-made admin theme (AdminLTE, Tabler): faster look, but a large dependency that ignores the site's identity.
3. Restyle the pills inside the public layout: smallest change, but still a blog page, not a dashboard.

## Calls made by Claude (owner may override)

- The page is called "Dashboard" and lives at `/Admin`. `/Admin/Stats` is removed, without a redirect.
- Comments, reactions and ratings stay one combined "Engagement" number.
- When the earlier period had zero, the card says "none in the previous N days" instead of a percentage.
- Publish and Unpublish also save the post. Today they discard unsaved edits, which gets easier to hit once Save and Publish sit side by side.
- The old overview totals (posts, comments, users) move to the heading of each list.
- Icons are a few inline SVGs, not an icon library.
