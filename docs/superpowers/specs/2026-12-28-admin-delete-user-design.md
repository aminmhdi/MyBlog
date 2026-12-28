# Admin: delete a user — Design

Date: 2026-12-28. Approved by the owner in conversation.

## Intent

Admins can remove any other user and all their data from the Users page, for example spam accounts or "erase my data" requests.

## Goals

- A **Delete** button on every row of the Users page except the admin's own.
- A confirmation box first, naming the person (name and email) and what will be lost, including how many posts.
- Deleting removes the account, comments, reactions, ratings **and posts**, including everyone's comments, reactions and ratings on those posts.
- All or nothing: if a step fails, nothing is deleted.

## Non-goals

- Deleting your own account doesn't change: it is still refused while you have posts.
- Moving posts to another author, undo, bulk delete.

## Rules kept from today

- A comment that others replied to stays as "[deleted]", so the thread survives.
- Page visits still count but lose their link to the person.
- Uploaded images stay on the server, as when a post is deleted.
- Replies starting with "@Name" keep that name: they are other people's text.

## Approaches

1. **Browser confirmation box, as when deleting a category or post. Chosen.** Consistent, no new page.
2. A confirmation page where the admin types the email: safer against misclicks, but an extra page.

For posts, the owner chose deleting them over moving them to the acting admin or refusing until they are gone.
