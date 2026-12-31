# File manager and media buttons in the editor — Design

Date: 2026-12-31. Approved by the owner in conversation.

## Intent

The admin can see, upload and delete the files that posts use, and put images and videos in a post, without touching the server.

## Goals

- A **Files** page in the admin menu: every uploaded file, newest first, with a preview, its size, the posts that use it, **Copy link** and **Delete**. It can show only images or only videos, and takes several uploads at once.
- An image and a video button in the post editor. Both open a window with the existing files and an upload button. Choosing or uploading a file inserts it at the cursor. Videos get normal player controls.
- Images (JPEG, PNG, WebP, GIF) up to 5 MB, videos (MP4, WebM) up to 90 MB. The type is checked by file signature, not by extension.
- New files keep a readable version of their name plus a random part. Existing files keep their names.
- A file that a saved post uses can't be deleted, just as a category with posts can't.

## Non-goals

Folders, renaming (it breaks links in posts), other file types, choosing a cover image from existing files, resizing, video conversion, YouTube or Vimeo embeds.

## Constraints

- Cloudflare's free plan rejects requests over 100 MB, so videos stop at 90 MB and every file is sent in its own request.
- Backups keep a full copy of all uploads for 14 days: a 90 MB video takes about 1.3 GB there.
- Pasting and dragging images into the editor keeps working.

## Approaches

1. **Read the uploads folder and look up usage in the posts. Chosen.** No new table or migration, and it lists files uploaded before this feature. It reads the content of all posts with uploads each time, which is fine for one blog.
2. A database table of files: faster for thousands of files, but needs a migration, an import of the existing files, and care to keep table and folder equal.
3. A ready-made file manager library: more features than asked for, and a dependency with its own upload endpoint to secure.
