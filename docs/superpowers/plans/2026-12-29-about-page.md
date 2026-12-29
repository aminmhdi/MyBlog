# About page Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An animated portfolio page at `/about`, linked from the main menu.

**Architecture:** One Razor page without a page model (the text is static) and one stylesheet that only this page loads, as the admin area does with `admin.css`. All motion is CSS: load animations in the opening, scroll-driven animations (`animation-timeline: view()`) below it.

**Tech Stack:** ASP.NET Core 10 Razor Pages, CSS. No new package or script.

**Spec:** `docs/superpowers/specs/2026-12-29-about-page-design.md`

## Global Constraints

- The finished state is the normal style. Animations only exist inside `@media screen and (prefers-reduced-motion: no-preference)`, and scroll-driven ones also inside `@supports (animation-timeline: view())`.
- Colours come from the variables in `site.css`.
- No phone number, email address or internal tool names on the page.
- Not committed by the implementer: a push to `main` deploys.

## Review Focus

- Motion turned off, or no scroll-driven animations: every job and number is visible.
- A very tall window: the last job and the end of the line still appear at the bottom of the page.
- A narrow phone (360px): no sideways scrolling, the name fits.
- Printing: the whole page is on paper, not only the part scrolled to.
- A visitor who stops scrolling halfway through a bar: the number shown matches the bar's length.

### Task 1: The page, the menu item and the sitemap

**Files:** create `src/MyBlog.Web/Pages/About.cshtml`; modify `src/MyBlog.Web/Pages/Shared/_Layout.cshtml`, `src/MyBlog.Web/Pages/Sitemap.cshtml.cs`.

- [x] `@page "/about"`, title "About", a description, content by the spec's rules, `_SocialLinks` at the end.
- [x] About in the menu after Categories; `Entry("/About")` in the sitemap after `/Categories`.
- [x] `/about` returns 200, the home page links to it, `/sitemap.xml` lists it.

### Task 2: The look and the motion

**Files:** create `src/MyBlog.Web/wwwroot/css/about.css`.

- [x] Opening, results, career line, skills and closing, in light and dark.
- [x] A way to pause the waves, because they never stop by themselves (WCAG 2.2.2).
- [x] In a real browser: each Review Focus line, light and dark, desktop and phone, with screenshots.
- [x] `dotnet test` passes.
