// A tiny stand-in for the .NET API, so e2e tests run without the API and a database. Its answers are typed with
// the generated schema: if the contract changes, `pnpm typecheck` flags this file too. Started by
// playwright.config.ts with `node e2e/mock-api.ts` (Node 24 runs TypeScript by stripping the types).
import { randomUUID } from "node:crypto";
import { createServer, type IncomingMessage, type ServerResponse } from "node:http";
import type { components } from "../src/lib/api/schema";

type SiteInfo = components["schemas"]["SiteInfoDto"];
type Resume = components["schemas"]["ResumeProfile"];

const siteInfo: SiteInfo = {
  // Must match e2e/smoke.spec.ts.
  name: { fa: "نام آزمایشی e2e", en: "e2e test name" },
  // Must match e2e/layout.spec.ts and e2e/contact.spec.ts: two links configured, Telegram not (hidden).
  social: { email: "e2e@example.com", gitHub: "https://github.com/e2e", telegram: null },
  features: {
    newsletterSignup: false,
    comments: false,
    analytics: false,
    semanticSearch: false,
    // Must match e2e/assistant.spec.ts. What the site is like without it: page.test.tsx of Home and of the assistant.
    assistant: true,
  },
};

// Must match e2e/home.spec.ts, e2e/about.spec.ts and e2e/resume.spec.ts.
function resume(lang: "fa" | "en"): Resume {
  return {
    basics: {
      name: siteInfo.name[lang],
      headline: lang === "fa" ? "عنوان آزمایشی e2e" : "e2e test headline",
      summary: "e2e",
      location: "e2e",
    },
    links: [],
    experience: [
      {
        organization: lang === "fa" ? "سازمان آزمایشی e2e" : "e2e organization",
        role: lang === "fa" ? "نقش آزمایشی e2e" : "e2e role",
        start: "2020-09",
        end: null,
        location: null,
        summary: "e2e summary",
        highlights: ["e2e highlight 1", "e2e highlight 2"],
        tech: ["csharp", "react"],
      },
      // Six entries share C#, as in the real résumé: its keyboard card is the tallest one (keyboard.spec.ts).
      ...[2, 3, 4, 5, 6].map((n) => ({
        organization: lang === "fa" ? `سازمان آزمایشی ${n}` : `e2e organization ${n}`,
        role: lang === "fa" ? `نقش آزمایشی ${n}` : `e2e role ${n}`,
        start: "2019-01",
        end: "2020-08",
        location: null,
        summary: "e2e summary",
        highlights: [],
        tech: ["csharp"],
      })),
    ],
    // Newest first, like the real résumé.
    education: [
      {
        institution: "e2e university 2",
        degree: "MSc",
        field: "e2e field",
        start: "2000-01",
        end: "2002-01",
      },
      {
        institution: "e2e university 1",
        degree: "BSc",
        field: "e2e field",
        start: "1996-01",
        end: "2000-01",
      },
    ],
    skills: [
      { category: lang === "fa" ? "گروه آزمایشی e2e" : "e2e group", items: ["C#", "React"] },
    ],
    techStack: [
      {
        id: "csharp",
        name: "C#",
        // Two lines on the card, like the real one.
        description:
          "e2e description that is long enough to need a second line on the keyboard's card.",
        category: "backend",
      },
      { id: "dotnet", name: ".NET", description: "e2e", category: "backend" },
      { id: "react", name: "React", description: "e2e", category: "frontend" },
    ],
    // Must match e2e/keyboard.spec.ts: the small top row.
    alsoUsed: [
      { id: "python", name: "Python", description: "e2e", category: "backend" },
      { id: "redis", name: "Redis", description: "e2e", category: "database" },
    ],
  };
}

// The admin account and its session; must match e2e/admin.spec.ts. The real API checks a cookie encrypted with
// Data Protection; here one fixed value stands for "signed in".
type Dashboard = components["schemas"]["AdminDashboardDto"];
const admin = { email: "admin@e2e.test", password: "e2e correct passphrase" };
/** Signing in with this email answers 429, as the API's `login` rate limit would. */
const rateLimitedEmail = "limited@e2e.test";
const sessionCookie = "__Host-admin=e2e-session";
const dashboard: Dashboard = {
  posts: 12,
  projects: 3,
  pendingComments: 4,
  unreadMessages: 2,
  subscribers: 1234,
};

// The content index (P12-T2); must match e2e/admin.spec.ts. "Re-index all" keeps it busy for a moment, as in the API.
type ContentIndex = components["schemas"]["ContentIndexStatusDto"];
const indexingMilliseconds = 1500;
let indexingUntil = 0;
function contentIndex(): ContentIndex {
  return {
    isEnabled: true,
    isBusy: Date.now() < indexingUntil,
    lastRunFailed: false,
    model: "multilingual-e5-small",
    documents: 14,
    chunks: 1103,
    updatedAt: indexingUntil === 0 ? "2026-12-24T10:00:00Z" : "2026-12-25T10:00:00Z",
  };
}

// The projects of the admin panel (P6-T5); must match e2e/admin-projects.spec.ts, which changes them and starts every
// test with POST /e2e/reset-projects. The rules checked here are only those the tests need; the real ones have their
// own integration tests.
type ProjectDetails = components["schemas"]["ProjectDetailsDto"];
type ProjectListItem = components["schemas"]["ProjectListItemDto"];
type CreateProject = components["schemas"]["CreateProjectCommand"];
type MediaFile = components["schemas"]["MediaFileDto"];

function mockProject(n: number, fields: Partial<ProjectDetails>): ProjectDetails {
  return {
    id: `00000000-0000-7000-8000-00000000000${n}`,
    language: "en",
    translationGroup: `00000000-0000-7000-8000-0000000000a${n}`,
    slug: `e2e-project-${n}`,
    title: `e2e project ${n}`,
    summary: "e2e summary",
    bodyMarkdown: "## Problem\n\ne2e text",
    bodyHtml: '<h2 id="problem" dir="auto">Problem</h2><p dir="auto">e2e text</p>',
    status: "live",
    isFeatured: false,
    sortOrder: n,
    liveUrl: null,
    sourceUrl: null,
    healthUrl: null,
    demoKey: null,
    techStack: ["csharp"],
    coverImageId: null,
    coverImageUrl: null,
    startedOn: null,
    finishedOn: null,
    createdAt: "2026-12-24T10:00:00Z",
    updatedAt: "2026-12-24T10:00:00Z",
    ...fields,
  };
}

function initialProjects(): ProjectDetails[] {
  return [
    mockProject(1, { liveUrl: "https://one.example.com", startedOn: "2024-03-01" }),
    // Two have a live demo, in both languages; must match e2e/cinema-demo.spec.ts and e2e/gym-demo.spec.ts.
    mockProject(2, { demoKey: "cinema" }),
    mockProject(3, { status: "archived", demoKey: "gym" }),
    mockProject(4, {
      language: "fa",
      translationGroup: "00000000-0000-7000-8000-0000000000a2",
      slug: "e2e-project-2",
      title: "نمونه‌کار آزمایشی ۲",
      demoKey: "cinema",
    }),
    mockProject(5, {
      language: "fa",
      translationGroup: "00000000-0000-7000-8000-0000000000a3",
      slug: "e2e-project-3",
      title: "نمونه‌کار آزمایشی ۳",
      status: "archived",
      demoKey: "gym",
    }),
  ];
}

let projects = initialProjects();
let nextProject = 6;
const coverUrl = "/media/e2e/cover.png";
const cover: MediaFile = {
  id: "00000000-0000-7000-8000-0000000000c0",
  url: coverUrl,
  originalFileName: "cover.png",
  contentType: "image/png",
  sizeBytes: 68,
  width: 1,
  height: 1,
  altText: null,
};
// A real 1 × 1 PNG, so the browser shows it.
const coverBytes = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
  "base64",
);

const port = Number(process.env.MOCK_API_PORT ?? 3101);

function json(response: ServerResponse, status: number, body: unknown, headers = {}): void {
  response.writeHead(status, { "content-type": "application/json", ...headers });
  response.end(JSON.stringify(body));
}

function problem(response: ServerResponse, status: number, code?: string, headers = {}): void {
  response.writeHead(status, { "content-type": "application/problem+json", ...headers });
  response.end(JSON.stringify({ status, ...(code ? { code } : {}) }));
}

function signedIn(request: IncomingMessage): boolean {
  return (request.headers.cookie ?? "").split(/;\s*/).includes(sessionCookie);
}

async function readJson(request: IncomingMessage): Promise<Record<string, unknown>> {
  let body = "";
  for await (const chunk of request) body += chunk;
  try {
    return JSON.parse(body) as Record<string, unknown>;
  } catch {
    return {};
  }
}

function toListItem(project: ProjectDetails): ProjectListItem {
  const { id, language, translationGroup, slug, title, status, isFeatured, sortOrder, updatedAt } =
    project;
  return { id, language, translationGroup, slug, title, status, isFeatured, sortOrder, updatedAt };
}

// What visitors read (P6-T7); must match e2e/projects.spec.ts.
type PublicProject = components["schemas"]["PublicProjectDto"];
type PublicProjectDetails = components["schemas"]["PublicProjectDetailsDto"];

function toPublic(project: ProjectDetails): PublicProject {
  const { slug, title, summary, status, isFeatured, liveUrl, startedOn, finishedOn, demoKey } =
    project;
  const profile = resume(project.language);
  const known = [...profile.techStack, ...profile.alsoUsed];
  return {
    slug,
    title,
    summary,
    status,
    isFeatured,
    liveUrl,
    startedOn,
    finishedOn,
    demoKey,
    techStack: project.techStack.flatMap((id) =>
      known.filter((tech) => tech.id === id).map(({ name, category }) => ({ id, name, category })),
    ),
    cover: project.coverImageUrl
      ? { url: project.coverImageUrl, width: 1200, height: 600, altText: "e2e cover" }
      : null,
  };
}

function toPublicDetails(project: ProjectDetails): PublicProjectDetails {
  const { slug, title, summary, status, liveUrl, startedOn, finishedOn, techStack, cover } =
    toPublic(project);
  return {
    slug,
    title,
    summary,
    status,
    liveUrl,
    startedOn,
    finishedOn,
    techStack,
    cover,
    demoKey: project.demoKey,
    sourceUrl: project.sourceUrl,
    bodyHtml: project.bodyHtml,
    tableOfContents: [...project.bodyHtml.matchAll(/<h2 id="([^"]+)"[^>]*>([^<]+)</g)].map(
      ([, id = "", text = ""]) => ({ level: 2, id, text }),
    ),
    translations: projects
      .filter((other) => other !== project && other.translationGroup === project.translationGroup)
      .map(({ language, slug: otherSlug }) => ({ language, slug: otherSlug })),
  };
}

/** `GET /api/projects?lang=` and `GET /api/projects/{lang}/{slug}`; false when the path is not one of them. */
function handlePublicProjects(response: ServerResponse, url: URL): boolean {
  if (url.pathname === "/api/projects") {
    const items = projects
      .filter((project) => project.language === url.searchParams.get("lang"))
      .toSorted((a, b) => a.sortOrder - b.sortOrder)
      .map(toPublic);
    json(response, 200, {
      items,
      page: 1,
      pageSize: 100,
      totalCount: items.length,
      totalPages: 1,
    });
    return true;
  }

  // The live status (P6-T8): the first project answers, the second doesn't, the third couldn't be checked.
  if (url.pathname === "/api/projects/health") {
    const minutesAgo = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString();
    const states = [
      { state: "up", checkedAt: minutesAgo(3) },
      { state: "down", checkedAt: minutesAgo(3) },
      { state: "unknown", checkedAt: null },
    ];
    json(
      response,
      200,
      projects
        .filter((project) => project.language === url.searchParams.get("lang"))
        .toSorted((a, b) => a.sortOrder - b.sortOrder)
        .map(({ slug }, index) => ({ slug, ...(states[index] ?? states[2]) })),
    );
    return true;
  }

  const [, lang, slug] = /^\/api\/projects\/([^/]+)\/([^/]+)$/.exec(url.pathname) ?? [];
  if (!lang) return false;
  const project = projects.find((other) => other.language === lang && other.slug === slug);
  if (project) json(response, 200, toPublicDetails(project));
  else problem(response, 404, "project.not_found");
  return true;
}

// The hall of the cinema demo (P6-T11); must match e2e/cinema-demo.spec.ts, the only file that changes it and which
// starts every test with a reset of it. One request at a time runs here, so two purchases of one seat can't
// both win; that the real API gets this right under load is what its integration tests check.
type CinemaHall = components["schemas"]["CinemaHallDto"];
type CinemaSeat = CinemaHall["seats"][number];
type CinemaPurchase = components["schemas"]["CinemaPurchaseRequest"];

function initialSeats(): CinemaSeat[] {
  return Array.from({ length: 96 }, (_, index) => {
    const row = Math.floor(index / 12) + 1;
    const number = (index % 12) + 1;
    const state = row === 1 && number === 2 ? "sold" : row === 1 && number === 3 ? "held" : "free";
    return { row, number, state, price: row <= 2 ? 80_000 : row <= 6 ? 120_000 : 150_000 };
  });
}

let seats = initialSeats();
/** Sold behind the visitor's back: their page still shows it free. */
const soldElsewhere = { row: 8, number: 12 };

function hall(): CinemaHall {
  const holds = seats.some((seat) => seat.state === "yours");
  return { seats, holdSecondsLeft: holds ? 180 : null, maxSeats: 6 };
}

/** /api/demos/cinema/* and the hall's reset; false when the path is not one of them. */
async function handleCinema(
  request: IncomingMessage,
  response: ServerResponse,
  path: string,
): Promise<boolean> {
  if (request.method === "POST" && path === "/api/demos/cinema/reset") {
    seats = initialSeats();
    json(response, 200, { resetAt: new Date().toISOString() });
    return true;
  }
  if (request.method === "GET" && path === "/api/demos/cinema") {
    json(response, 200, hall());
    return true;
  }

  if (request.method === "POST" && path === "/api/demos/cinema/purchases") {
    const { seats: places } = (await readJson(request)) as unknown as CinemaPurchase;
    const wanted = seats.filter((seat) =>
      places.some((place) => place.row === seat.row && place.number === seat.number),
    );
    if (wanted.some((seat) => seat.state !== "free" && seat.state !== "yours")) {
      problem(response, 409, "demo.seat_taken");
      return true;
    }
    for (const seat of wanted) seat.state = "bought";
    json(response, 200, {
      seats: places,
      total: wanted.reduce((sum, seat) => sum + seat.price, 0),
    });
    return true;
  }

  const [, row, number] = /^\/api\/demos\/cinema\/seats\/(\d+)\/(\d+)\/hold$/.exec(path) ?? [];
  const seat = seats.find((other) => other.row === Number(row) && other.number === Number(number));
  if (!seat) return false;
  if (seat.row === soldElsewhere.row && seat.number === soldElsewhere.number) seat.state = "sold";
  if (request.method === "PUT" && seat.state !== "free") problem(response, 409, "demo.seat_taken");
  else {
    seat.state = request.method === "PUT" ? "yours" : "free";
    json(response, 200, hall());
  }
  return true;
}

// The gym demo (P6-T12); must match e2e/gym-demo.spec.ts, the only file that changes it.
type Gym = components["schemas"]["GymDto"];
type GymVisit = { id: string; memberNumber: number; lockerNumber: number };

const gymMembers = Array.from({ length: 20 }, (_, index) => ({
  number: index + 1,
  nameFa: `عضو ${index + 1}`,
  nameEn: `Member ${index + 1}`,
}));
/** Taken behind the visitor's back: their page still shows it free. */
const takenElsewhere = 15;
let gymVisits: GymVisit[] = [];
let gymMovements: Gym["movements"] = [];

function gymMoves(kind: "in" | "out", visit: GymVisit): void {
  gymVisits = gymVisits.filter((other) => other.id !== visit.id);
  if (kind === "in") gymVisits.push(visit);
  const { id: visitId, memberNumber, lockerNumber } = visit;
  const at = new Date().toISOString();
  gymMovements.push({ visitId, kind, memberNumber, lockerNumber, at, inside: gymVisits.length });
}

function resetGym(): void {
  gymVisits = [];
  gymMovements = [];
  for (const [memberNumber, lockerNumber] of [
    [2, 4],
    [5, 11],
    [7, 12],
  ] as const)
    gymMoves("in", { id: randomUUID(), memberNumber, lockerNumber });
}
resetGym();

function gym(): Gym {
  const visitOf = (locker: number) => gymVisits.find((visit) => visit.lockerNumber === locker);
  return {
    takenAt: new Date().toISOString(),
    members: gymMembers,
    lockers: Array.from({ length: 15 }, (_, index) => {
      const visit = visitOf(index + 1);
      return {
        number: index + 1,
        visit: visit ? { id: visit.id, memberNumber: visit.memberNumber } : null,
      };
    }),
    movements: gymMovements.slice(-24),
  };
}

/** /api/demos/gym/* and the gym's reset; false when the path is not one of them. */
async function handleGym(
  request: IncomingMessage,
  response: ServerResponse,
  path: string,
): Promise<boolean> {
  if (request.method === "GET" && path === "/api/demos/gym") {
    json(response, 200, gym());
    return true;
  }
  if (request.method === "GET" && path === "/api/demos/gym/stream") {
    // Not a real stream: a forwarded answer (forwardApiToMock) reaches the browser only when it is complete. One picture,
    // then the browser comes back for the next after `retry` ms. Real streams are the API's integration tests.
    response.writeHead(200, { "content-type": "text/event-stream" });
    response.end(`retry: 300\ndata: ${JSON.stringify(gym())}\n\n`);
    return true;
  }
  if (request.method === "POST" && path === "/api/demos/gym/reset") {
    resetGym();
    json(response, 200, { resetAt: new Date().toISOString() });
    return true;
  }
  if (request.method === "POST" && path === "/api/demos/gym/checkins") {
    const visit = (await readJson(request)) as unknown as Omit<GymVisit, "id">;
    const taken = () => gymVisits.some(({ lockerNumber }) => lockerNumber === visit.lockerNumber);
    if (visit.lockerNumber === takenElsewhere && !taken())
      gymMoves("in", { id: randomUUID(), memberNumber: 20, lockerNumber: takenElsewhere });

    if (taken()) problem(response, 409, "demo.locker_taken");
    else {
      gymMoves("in", { ...visit, id: randomUUID() });
      json(response, 200, gym());
    }
    return true;
  }

  const [, id] = /^\/api\/demos\/gym\/checkins\/([\w-]+)\/checkout$/.exec(path) ?? [];
  if (request.method !== "POST" || !id) return false;
  const visit = gymVisits.find((other) => other.id === id);
  if (visit) gymMoves("out", visit);
  json(response, 200, gym());
  return true;
}

// The assistant (P12-T9); must match e2e/assistant.spec.ts. A word in the question decides what happens to it. The answer
// comes in one go: a forwarded one (forwardApiToMock) reaches the browser only when it is complete. How it grows piece by
// piece is tested in Assistant.test.tsx, and with a real stream in the API's integration tests.
type AssistantEvent = components["schemas"]["AssistantEvent"];
type AssistantQuestion = components["schemas"]["AssistantQuestion"];

function assistantEvents({ language, question }: AssistantQuestion): AssistantEvent[] {
  const fa = language === "fa";
  const passage = (number: number, path: string, title: string, heading: string | null) => ({
    number,
    path,
    title,
    heading,
    text: fa ? `متن آزمایشی ${number}` : `e2e passage ${number}`,
    similarity: 0.86 - number / 100,
  });
  const passages: AssistantEvent = {
    type: "passages",
    passages: [
      passage(1, "/about", fa ? "درباره من" : "About", null),
      passage(2, "/resume", fa ? "رزومه" : "Resume", fa ? "تحصیلات" : "Education"),
      passage(3, "/resume", fa ? "رزومه" : "Resume", fa ? "مهارت‌ها" : "Skills"),
      passage(4, "/services", fa ? "خدمات" : "Services", null),
    ],
  };
  const text: AssistantEvent[] = (
    fa
      ? ["برق خوانده است ", "[۲]. ", "سیستم می‌سازد [۱]."]
      : ["Studied ", "electronics [2]. ", "Builds systems [1]."]
  ).map((piece) => ({ type: "text", text: piece }));
  const done = (outcome: "answered" | "notFound", cited: number[]): AssistantEvent => ({
    type: "done",
    outcome,
    cited,
    facts: {
      embeddingMs: 12,
      searchMs: 3,
      model: "e2e-model",
      firstTextMs: 640,
      modelMs: 2310,
      inputTokens: 1830,
      outputTokens: 64,
    },
  });

  if (question.includes("budget")) return [passages, { type: "failed", reason: "budgetSpent" }];
  if (question.includes("break off")) return [passages, ...text.slice(0, 1)];
  if (question.includes("weather")) return [passages, done("notFound", [])];
  return [passages, ...text, done("answered", [2, 1])];
}

/** `POST /api/assistant/messages`; false for any other request. */
async function handleAssistant(
  request: IncomingMessage,
  response: ServerResponse,
  path: string,
): Promise<boolean> {
  if (request.method !== "POST" || path !== "/api/assistant/messages") return false;
  const asked = (await readJson(request)) as unknown as AssistantQuestion;
  if (asked.question.includes("too many")) {
    problem(response, 429, "request.rate_limited", { "retry-after": "1800" });
    return true;
  }
  response.writeHead(200, { "content-type": "text/event-stream" });
  response.end(
    assistantEvents(asked)
      .map((event) => `data: ${JSON.stringify(event)}\n\n`)
      .join(""),
  );
  return true;
}

/** Tells the front-end that projects changed, as the API does after every save, before it answers (P6-T6). */
async function revalidateProjects(): Promise<void> {
  const { APP_URL, REVALIDATE_SECRET } = process.env;
  if (!APP_URL) return;
  await fetch(`${APP_URL}/internal/revalidate`, {
    method: "POST",
    headers: { authorization: `Bearer ${REVALIDATE_SECRET}`, "content-type": "application/json" },
    body: JSON.stringify({ tags: ["projects"] }),
  });
}

/** Answers with the first broken rule, or null when `fields` can be saved as project `id`. */
function refuseProject(
  response: ServerResponse,
  fields: CreateProject,
  id: string | null,
): true | null {
  const invalid = (status: number, code: string, errors: Record<string, string[]>) => {
    response.writeHead(status, { "content-type": "application/problem+json" });
    response.end(JSON.stringify({ status, code, errors }));
    return true as const;
  };

  const errors: Record<string, string[]> = {};
  if (!fields.title) errors.title = ["required"];
  if (!/^[a-z0-9]+(-[a-z0-9]+)*$/.test(fields.slug)) errors.slug = ["invalid_slug"];
  if (!fields.summary) errors.summary = ["required"];
  if (fields.healthUrl?.startsWith("http:")) errors.healthUrl = ["https_required"];
  if (Object.keys(errors).length > 0) return invalid(400, "project.invalid", errors);

  const taken = projects.some(
    (other) => other.id !== id && other.language === fields.language && other.slug === fields.slug,
  );
  return taken ? invalid(409, "project.slug_taken", { slug: ["taken"] }) : null;
}

/** /api/admin/projects, /api/admin/projects/{id} and /api/admin/media, for a signed-in admin. */
async function handleProjects(
  request: IncomingMessage,
  response: ServerResponse,
  path: string,
): Promise<boolean> {
  const [, id, action] = /^\/api\/admin\/projects(?:\/([^/]+))?(?:\/([^/]+))?$/.exec(path) ?? [];
  const method = request.method;

  if (method === "POST" && path === "/api/admin/media") {
    let body = "";
    for await (const chunk of request.setEncoding("latin1")) body += chunk;
    // The API looks at the file's bytes too, not at its name.
    if (body.includes("\x89PNG")) json(response, 201, cover);
    else problem(response, 400, "media.unsupported_type");
    return true;
  }
  if (!path.startsWith("/api/admin/projects")) return false;

  if (method === "GET" && !id) {
    const items = projects.toSorted(
      (a, b) => a.language.localeCompare(b.language) || a.sortOrder - b.sortOrder,
    );
    json(response, 200, {
      items: items.map(toListItem),
      page: 1,
      pageSize: 100,
      totalCount: items.length,
      totalPages: 1,
    });
    return true;
  }

  if (method === "PUT" && id === "order") {
    const { language, ids } = (await readJson(request)) as { language: string; ids: string[] };
    const known = projects.filter((project) => project.language === language);
    if (known.length !== ids.length || known.some((project) => !ids.includes(project.id))) {
      problem(response, 409, "project.order_outdated");
      return true;
    }
    projects = projects.map((project) =>
      project.language === language ? { ...project, sortOrder: ids.indexOf(project.id) } : project,
    );
    await revalidateProjects();
    response.writeHead(204).end();
    return true;
  }

  if (method === "POST" && !id) {
    const fields = (await readJson(request)) as unknown as CreateProject;
    if (refuseProject(response, fields, null)) return true;
    const n = nextProject++;
    const { translationGroup, ...rest } = fields;
    const created = mockProject(n, {
      ...rest,
      ...(translationGroup ? { translationGroup } : {}),
      coverImageUrl: fields.coverImageId ? coverUrl : null,
    });
    projects.push(created);
    await revalidateProjects();
    json(response, 201, created);
    return true;
  }

  const project = projects.find((candidate) => candidate.id === id);
  if (!project) {
    problem(response, 404, "project.not_found");
    return true;
  }
  if (method === "GET") {
    json(response, 200, project);
    return true;
  }
  if (method === "DELETE") {
    projects = projects.filter((other) => other !== project);
    await revalidateProjects();
    response.writeHead(204).end();
    return true;
  }
  if (method === "PUT") {
    const fields = await readJson(request);
    if (action !== "featured") {
      const candidate = { ...project, ...fields } as CreateProject;
      if (refuseProject(response, candidate, project.id)) return true;
      fields.coverImageUrl = candidate.coverImageId ? coverUrl : null;
    }
    projects = projects.map((other) => (other === project ? { ...project, ...fields } : other));
    await revalidateProjects();
    if (action === "featured") response.writeHead(204).end();
    else
      json(
        response,
        200,
        projects.find((other) => other.id === id),
      );
    return true;
  }
  return false;
}

/** /api/auth/* and /api/admin/*; false when the path is not one of them. */
async function handleAdmin(
  request: IncomingMessage,
  response: ServerResponse,
  path: string,
): Promise<boolean> {
  if (request.method === "POST" && path === "/api/auth/login") {
    const { email, password } = await readJson(request);
    if (email === rateLimitedEmail)
      problem(response, 429, "request.rate_limited", { "retry-after": "120" });
    else if (email === admin.email && password === admin.password) {
      response.writeHead(204, {
        "set-cookie": `${sessionCookie}; Path=/; Secure; HttpOnly; SameSite=Strict`,
      });
      response.end();
    } else problem(response, 401, "auth.invalid_credentials");
    return true;
  }

  if (request.method === "POST" && path === "/api/auth/logout") {
    response.writeHead(204, {
      "set-cookie":
        "__Host-admin=; Path=/; Secure; HttpOnly; SameSite=Strict; Expires=Thu, 01 Jan 1970 00:00:00 GMT",
    });
    response.end();
    return true;
  }

  if (request.method === "GET" && path === "/api/auth/me") {
    if (signedIn(request)) json(response, 200, { email: admin.email });
    else problem(response, 401);
    return true;
  }

  if (request.method === "GET" && path === "/api/admin/dashboard") {
    if (signedIn(request)) json(response, 200, dashboard);
    else problem(response, 401);
    return true;
  }

  if (signedIn(request) && path === "/api/admin/content-index") {
    json(response, 200, contentIndex());
    return true;
  }
  if (signedIn(request) && path === "/api/admin/content-index/rebuild") {
    indexingUntil = Date.now() + indexingMilliseconds;
    response.writeHead(202).end();
    return true;
  }

  if (path.startsWith("/api/admin/")) {
    if (signedIn(request)) return handleProjects(request, response, path);
    problem(response, 401);
    return true;
  }

  return false;
}

createServer(async (request, response) => {
  const url = new URL(request.url ?? "/", "http://localhost");
  if (request.method === "POST" && url.pathname === "/e2e/reset-projects") {
    projects = initialProjects();
    await revalidateProjects();
    response.writeHead(204).end();
    return;
  }
  if (url.pathname === coverUrl) {
    response.writeHead(200, { "content-type": "image/png" }).end(coverBytes);
    return;
  }
  if (await handleAdmin(request, response, url.pathname)) return;
  if (await handleCinema(request, response, url.pathname)) return;
  if (await handleGym(request, response, url.pathname)) return;
  if (await handleAssistant(request, response, url.pathname)) return;
  if (request.method === "GET" && handlePublicProjects(response, url)) return;
  const lang = url.searchParams.get("lang");

  if (request.method === "GET" && url.pathname === "/api/site") {
    response.writeHead(200, { "content-type": "application/json" });
    response.end(JSON.stringify(siteInfo));
    return;
  }

  if (
    request.method === "GET" &&
    url.pathname === "/api/resume" &&
    (lang === "fa" || lang === "en")
  ) {
    response.writeHead(200, { "content-type": "application/json" });
    response.end(JSON.stringify(resume(lang)));
    return;
  }

  response.writeHead(404, { "content-type": "application/problem+json" });
  response.end(JSON.stringify({ title: "Not Found", status: 404 }));
}).listen(port);
