# About page — Design

Date: 2026-12-29. Approved by the owner in conversation.

## Intent

People who find the blog can see the owner's professional background: a creative portfolio page made from the resume, in the site's own look.

## Goals

- **About** in the main menu, after Categories, opening `/about`. The page is also in the sitemap.
- **Opening:** slow sea waves behind the photo; the name appears as if written in ink.
- **Results that act themselves out** (all from Vodafone): the 20-minute bar shrinks to 4, billing time drops by 90%, .NET Framework 4.6 turns into .NET 8.
- **Career line:** one ink line draws itself down the page as you scroll, and each job appears as the line reaches it.
- Then skills, education, languages and the social links.
- Works in light and dark mode and on phones. Visitors who turn off motion, or whose browser can't run the animations, get the full page without them.

## Non-goals

- CV download, contact form or contact button. The owner chose social links only.
- Editing the page in the admin area: like the home intro, the text is part of the page.
- An animation library.

## Content rules

- Source: `Amin Mohammadi CV 1.docx`, 10 November 2026. Same facts, shorter and cleaner English.
- No phone number or email address, and no names of Vodafone's internal tools.
- Rashin ends in December 2020. The CV says 2022, but also "2 years and 6 months", and Chargoon starts in December 2020.
- Left out because a reader can't tell what they measure: "30% speed", "25% impact", "less than 40%".

## Approaches

1. **CSS only: load animations plus scroll-driven animations. Chosen.** No script to load or maintain, and browsers without scroll-driven animations simply show the finished page.
2. A script that watches the scroll position: reaches older browsers, but it is more code and can leave content hidden when it fails.
3. An animation library: more effects than the page needs, and a dependency.

## Left to the builder

Layout details, colours within the "ink & sea" theme, and which resume points to keep for each job.
