## Problem

The front desk of Pasargad Plus does several things at once. A member arrives, takes one of 72 lockers, uses up a session of their plan, may still owe money from last week, and buys something at the café on the way out. Few people use the system, but its rules are many: a plan is a number of sessions and can be frozen, a payment can be partial, and a locker belongs to one person at a time.

At the end of the day the gym also needs answers it can rely on: what was sold, how much money came in, and who still owes something.

I built the whole system on my own, from the database to the server, and I keep it running. The front desk has worked with it every day since October 2026.

![A list of twelve members with their locker, time of arrival, used sessions and the last day of their plan](inside.webp)

*Everyone who is inside right now. The pictures on this page show an invented gym; no real member appears in them.*

## Architecture

It is one application and one PostgreSQL database, on one Linux server with Docker. Three front ends use it: the staff's panel, an app for members and trainers, and the gym's public site.

- **The rules live in their own project.** It knows neither the database nor the web, so more than a thousand tests run without starting either.
- **The front end is React and TypeScript**, in Persian and right to left. Its types are generated from the API's OpenAPI document, so a change on one side breaks the other side's build, not the front desk.
- **Time is stored one way.** The database holds moments in UTC and Gregorian dates; only the browser turns them into the Persian calendar.

## Key decisions

### One application, not microservices

One gym, one server and one developer. A payment and a plan change together in one transaction, with no network between them. The whole reasoning is on the [engineering decisions](/en/decisions) page.

### The locker map is the entrance

At first the system picked a free locker at random and showed the lockers as a table. After the first days at the real front desk that became a map of the 72 lockers as they stand in the building, and staff click the one they give out, like a seat in a cinema.

If the member has no plan, it is sold in the same box. The sale and the check-in are one transaction: if somebody else has just taken that locker, nothing is sold either.

### Important rules are checked twice

The code checks first and gives the front desk a clear message. Then PostgreSQL checks again: a partial unique index allows one open visit per locker and per member, and an exclusion constraint refuses two plans that cover the same day.

Two requests at the same moment can both see a free locker. The database is the one place that sees both of them. The price is that a rule lives in two places and a change touches both. The live demo on this page is guarded the same way.

### Money is never edited

A mistake is cancelled with a reason, and the money that goes back is a row of its own. Debt isn't stored either: it is added up from its items every time, so the front desk can always say what it is made of.

### Members and staff don't share a sign-in

Since November 2026 members see their plan and their visits in their own app, and trainers run their sessions there. It works on the same database, but it has its own address, its own key and a one-time code by text message. A member's token is refused everywhere in the staff's part, even if somebody gets a permission wrong.

### The pictures come from the real code

A screenshot of the real gym would show real people. So one command makes up a gym: it plays three months of members, visits and payments through the same code the front desk uses, on a clock that it moves forward itself. When a rule changes, the invented gym follows it.

## Results

- The first commit was on 17 September 2026. The system was on the server eight days later, and real members have been registered in it since 2 October.
- More than 40 changes came out of the front desk's daily work with it.
- The release of 24 December passed more than 4,300 back-end tests, many of them against a real PostgreSQL, and more than 1,600 front-end tests.
- In the four days of server logs I went through in October, no request took longer than half a second.
- There is a backup every night and one before every release. Restoring one was rehearsed before the launch.

## What went wrong

### An index was missing

In October the real database was still too small to show a slow query, so I filled another one with three years of invented data. The list of members in debt took 23 seconds. Payments for café orders had no index, and PostgreSQL read the whole payments table once per order.

With the index, and without JIT compilation for the app's queries, it takes 0.11 seconds. A test now fails if either of the two is lost.

### A refund that somebody had to remember

Cancelling a plan and giving the money back were two buttons. Once the second one wasn't pressed, and a cancelled plan kept its money. Now cancelling gives the money back in the same step, and the second button is gone.

### A payment that looked too early

A payment for a small sale read the sale first and then waited for its turn. If the sale was cancelled during that wait, the payment could land on a cancelled sale. A code review found it in December. Now the sale is read again once it is the payment's turn, and a test makes the two meet on purpose.

### Text messages that never arrived

The text message provider accepted some messages and cancelled them afterwards. The panel only listed them as cancelled. Now the system asks about the day's messages every 15 minutes and sends a cancelled one again, five times at most.
