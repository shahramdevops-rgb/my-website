# Case study: Pasargad Plus (P6-T9)

The text and pictures of the flagship project, ready to be entered in the admin panel. What the site shows lives in its
database; these files are the draft. After an edit in the panel the panel's version counts, not this one.

## Permission

| | |
|---|---|
| Case study and demo | given by the client, recorded 2026-10-18 |
| The gym's name on the site | given by the client, recorded 2026-12-24 |
| Not covered | figures about people or money, details of the server |

Never linked or shown: the staff's panel, and any picture of the real gym's data. The pictures come from the made-up gym of
the gym project's own `npm run screenshots` (`docs/screenshots/desk-dark.png`, `inside-dark.png`). Its pictures of the member list
and of a member's profile are left out on purpose: invented phone numbers can belong to somebody.

## What goes into the form

| Field | Persian | English |
|---|---|---|
| Title | سیستم مدیریت باشگاه پاسارگاد پلاس | Pasargad Plus gym management system |
| Address (slug) | `pasargad-plus-gym` | `pasargad-plus-gym` |
| Summary | سیستمی که پذیرش یک باشگاه واقعی هر روز با آن کار می‌کند: عضویت، کمدها، پرداخت‌ها، بوفه، پیامک و گزارش‌ها. از دیتابیس تا سرور را به‌تنهایی ساختم. | The system a real gym's front desk works with every day: memberships, lockers, payments, the café, text messages and reports. I built it on my own, from the database to the server. |
| Case study | `fa.md` | `en.md` |
| Cover, what it shows | نقشهٔ ۷۲ کمد باشگاه: کمدهای آزاد سبز و کمدهای پر قرمزند، و کنارشان اعضایی که پلنشان رو به پایان است | A map of the gym's 72 lockers: free ones are green, taken ones red, with a list of members whose plan is about to end |

The same in both languages:

| Field | Value |
|---|---|
| Status | live, featured on the home page |
| Started on / finished on | 2026-09-17 / empty |
| Technologies | C#, .NET, EF Core, PostgreSQL, React, TypeScript, Tailwind CSS, Docker, Linux, Git & GitHub |
| Live address | `https://pasargadgymplus.ir/` (the gym's public site) |
| Source code | empty: whether to link it is Shahram's decision |
| Health check address | `https://pasargadgymplus.ir/api/site/prices` |
| Live demo | Gym: check-in and lockers |

**Why that health address:** the public site itself is static files and would answer with the system down. The prices on it are
read from the gym's API and database, so this address answers only while all of it works. It is public, and not the panel's.

## Steps

1. New project in Persian: the fields above, `fa.md` as the case study, `desk.webp` as the cover.
2. In the text, delete the line with `inside.webp`, leave the cursor there and use "Image in the case study" with the
   description from that line. Create the project.
3. "Write the English version": the facts are taken over. Title, summary and `en.md`; in the line with `inside.webp` put the
   address the picture got in the Persian text. Upload the cover again with its English description, because the description is
   stored with the file.
4. Look at both pages, in both themes.

## Where the statements come from

Everything was checked on 2026-12-25 in the gym's own repository, against the release of 24 December that runs at the gym.

| Statement | Source |
|---|---|
| First commit 2026-09-17, on the server 2026-09-25, real members since 2026-10-02 | git log; `docs/ROADMAP.md` 6.4 |
| One application; rules in the domain project | `docs/adr/0001` |
| Random locker first, then the map; sale and check-in in one transaction | `docs/ROADMAP.md` 6.5.5, 6.5.7; `CheckInHandler` |
| Rules repeated in PostgreSQL | `docs/adr/0007`; `AttendanceConfiguration`, migration `AddSubscriptions` |
| Money never edited, debt calculated | `docs/adr/0008` |
| Separate sign-in for members and trainers | `docs/adr/0010`; `docs/ROADMAP.md` phase 15 |
| Invented gym made by the real code | `docs/adr/0009` |
| 4,374 back-end and 1,659 front-end tests | `docs/ROADMAP.md` 17.1, "Released" |
| More than 40 changes from daily use | `docs/ROADMAP.md` 6.5.1 to 6.5.43 |
| No request over 500 ms in four days; 22.8 s → 0.11 s | `docs/performance-review.md` |
| Backups and the rehearsed restore | `docs/ROADMAP.md` 6.3 |
| The refund, the early payment, the cancelled messages | `docs/ROADMAP.md` 6.5.37, 6.5.42, 10.16 |

**If the gym's system changes one of these** (a wallet for members is being built on a branch of its own), change the text.
