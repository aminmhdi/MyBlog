# RSS feed, tags and scheduled publishing: Design

Date: 2026-12-29. Approved by the owner in conversation.

## Intent

The owner can write ahead, and readers can follow the blog and find related posts. This replaces the "no RSS, no tags" non-goal in the 2026-12-08 design.

## Goals

**Scheduled publishing**

- The post editor has an optional "Publish on" date and time, entered in the browser's local time and stored in UTC.
- Empty: Publish works as before. Future time: the post shows as Scheduled and goes live at that time.
- Until then the post is hidden everywhere: home, search and its suggestions, categories and their counts, tag pages, the feed, its own link (not found), comments, reactions and ratings.
- A scheduled post can get a new time, be published now, or go back to drafts. A past time is refused.

**Tags**

- Typed in the editor, separated by commas; new ones are created on save.
- Names match ignoring case ("Docker" = "docker"); "C#" and "C++" stay separate.
- Shown on the post page. Each links to a page listing its public posts.

**RSS**

- Newest 20 public posts: title, summary, link, date, category and tags.
- Summaries only: the footer says posts may not be republished.
- Linked in the footer and discoverable by feed readers.

## Non-goals

A tag admin page, a page of all tags, tag suggestions while typing, feeds per category or tag, changing the date of a post that is already live.

## Constraints

- Existing posts keep their status, date and address. The migration only adds tables.
- No new packages.

## Approaches

1. **Scheduling: a published post with a future date, compared with the clock on each visit. Chosen.** Never late, no moving parts. Every place that decides "is this public?" must use the same rule, so the rule lives in one place.
2. Scheduling: a background job that flips the status. Late after a restart, and nothing else has to happen at that moment.
3. **Tags: free text in the editor. Chosen.** A managed list like categories adds a step to every new tag.

## Builder's calls

- Moving a scheduled post back to drafts clears its date, so a later Publish means now. An unpublished post that was live keeps its original date, as before.
- Limits: 10 tags per post, 50 characters per tag.
- A tag page without public posts is "not found", so a draft's tags don't leak.
- Tag addresses follow the category rule (`/tag/docker`, `-2` on a clash).
- The feed is at `/feed.xml` and is not counted as a page visit.
- The unpublished article `docs/posts/inside-this-blog.html` loses its claim that these three features are missing.
