import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { FakeEventSource } from "@/lib/demos/fake-event-source";
import type { Gym, GymMovement } from "@/lib/demos/gym";
import type { Locale } from "@/lib/i18n/config";
import en from "../../../../messages/en.json";
import fa from "../../../../messages/fa.json";
import { GymDemo } from "./GymDemo";

const api = vi.hoisted(() => ({ GET: vi.fn(), POST: vi.fn() }));
vi.mock("@/lib/api/browser", () => ({ browserApi: api }));

const names = [
  ["سارا م.", "Sara M."],
  ["علی ر.", "Ali R."],
  ["نگار ک.", "Negar K."],
  ["رضا ت.", "Reza T."],
] as const;

let second = 0;

/** Six lockers; `inside` says which member has which. Every call is a later picture than the one before. */
function gym(inside: Record<number, number> = {}, movements: GymMovement[] = []): Gym {
  second++;
  return {
    takenAt: new Date(Date.UTC(2026, 11, 25, 10, 0, second)).toISOString(),
    members: names.map(([nameFa, nameEn], index) => ({ number: index + 1, nameFa, nameEn })),
    lockers: [1, 2, 3, 4, 5, 6].map((number) => {
      const memberNumber = inside[number];
      return {
        number,
        visit: memberNumber ? { id: `visit-${number}-${memberNumber}`, memberNumber } : null,
      };
    }),
    movements,
  };
}

function movement(fields: Partial<GymMovement>): GymMovement {
  return {
    visitId: "visit",
    kind: "in",
    memberNumber: 1,
    lockerNumber: 1,
    at: "2026-12-25T10:00:00Z",
    inside: 1,
    ...fields,
  };
}

function later<T>() {
  let answer!: (value: T) => void;
  const promise = new Promise<T>((resolve) => (answer = resolve));
  return { promise, answer };
}

const arrives = (picture: Gym) => act(async () => FakeEventSource.last.send(picture));

async function renderDemo(picture: Gym, locale: Locale = "en") {
  render(
    <NextIntlClientProvider locale={locale} messages={{ en, fa }[locale]}>
      <GymDemo />
    </NextIntlClientProvider>,
  );
  await arrives(picture);
}

const locker = (number: number) =>
  screen.getByRole("button", { name: new RegExp(`^Locker ${number}:`) });
const atDesk = () =>
  screen.getByRole<HTMLSelectElement>("combobox", { name: "Member at the desk" });
const connection = () => screen.getByTestId("gym-connection");

function setVisibility(state: DocumentVisibilityState) {
  vi.spyOn(document, "visibilityState", "get").mockReturnValue(state);
  act(() => void document.dispatchEvent(new Event("visibilitychange")));
}

beforeEach(() => {
  vi.resetAllMocks();
  second = 0;
  vi.stubGlobal("EventSource", FakeEventSource);
  FakeEventSource.reset();
  api.GET.mockResolvedValue({ data: gym() });
});

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe("GymDemo", () => {
  it("names every locker with who has it, and sums the gym up in words", async () => {
    await renderDemo(gym({ 2: 1, 5: 3 }));

    expect(locker(1)).toHaveAccessibleName("Locker 1: Free");
    expect(locker(2)).toHaveAccessibleName("Locker 2: Sara M.");
    expect(screen.getByTestId("gym-summary")).toHaveTextContent(
      "Free lockers: 4 · Members inside: 2",
    );
    expect(connection()).toHaveTextContent("Live");
    // Only who is outside can come in.
    expect([...atDesk().options].map(({ text }) => text)).toEqual(["Ali R.", "Reza T."]);
  });

  it("speaks Persian on the Persian page, names and digits too", async () => {
    await renderDemo(gym({ 2: 1 }), "fa");

    expect(screen.getByRole("button", { name: "کمد ۲: سارا م." })).toBeInTheDocument();
    expect(screen.getByTestId("gym-summary")).toHaveTextContent("کمد آزاد: ۵ · اعضای داخل: ۱");
  });

  it("gives a free locker to the chosen member, shows it at once and puts the next one at the desk", async () => {
    await renderDemo(gym());
    const post = later<{ data: Gym }>();
    api.POST.mockReturnValue(post.promise);
    fireEvent.change(atDesk(), { target: { value: "3" } });

    fireEvent.click(locker(4));

    expect(locker(4)).toHaveAccessibleName("Locker 4: Negar K.");
    expect(locker(4)).toHaveAttribute("data-state", "pending");
    expect(atDesk()).toHaveValue("1");
    // Nothing to do there until the answer is in.
    fireEvent.click(locker(4));
    expect(api.POST.mock.calls).toEqual([
      ["/api/demos/gym/checkins", { body: { memberNumber: 3, lockerNumber: 4 } }],
    ]);

    await act(async () => post.answer({ data: gym({ 4: 3 }) }));
    expect(locker(4)).toHaveAttribute("data-state", "taken");
  });

  it("lets several members in one after another without waiting for the answers", async () => {
    await renderDemo(gym());
    api.POST.mockReturnValue(new Promise(() => {}));

    fireEvent.click(locker(1));
    fireEvent.click(locker(2));

    const sent = api.POST.mock.calls.map(([, { body }]) => body as unknown);
    expect(sent).toEqual([
      { memberNumber: 1, lockerNumber: 1 },
      { memberNumber: 2, lockerNumber: 2 },
    ]);
  });

  it("ends the visit it shows, by the visit's id", async () => {
    await renderDemo(gym({ 2: 1 }));
    api.POST.mockResolvedValue({ data: gym() });

    fireEvent.click(locker(2));

    await waitFor(() => expect(locker(2)).toHaveAccessibleName("Locker 2: Free"));
    expect(api.POST.mock.calls).toEqual([
      [
        "/api/demos/gym/checkins/{visitId}/checkout",
        { params: { path: { visitId: "visit-2-1" } } },
      ],
    ]);
  });

  it.each([
    ["demo.locker_taken", "Somebody was faster: that locker is already taken."],
    ["demo.member_inside", "Somebody was faster: that member is already inside."],
  ])(
    "says why a locker was refused (%s) and shows the gym as it really is",
    async (code, words) => {
      await renderDemo(gym());
      api.POST.mockResolvedValue({ error: { code } });
      api.GET.mockResolvedValue({ data: gym({ 1: 4 }) });

      fireEvent.click(locker(1));

      expect(await screen.findByRole("alert")).toHaveTextContent(words);
      await waitFor(() => expect(locker(1)).toHaveAccessibleName("Locker 1: Reza T."));
      expect(locker(1)).toHaveAttribute("data-state", "taken");
    },
  );

  it("doesn't go back to an older picture that arrives late", async () => {
    await renderDemo(gym());
    const old = gym();
    const answer = gym({ 1: 1 });
    api.POST.mockResolvedValue({ data: answer });

    fireEvent.click(locker(1));
    await waitFor(() => expect(locker(1)).toHaveAttribute("data-state", "taken"));
    await arrives(old);

    expect(locker(1)).toHaveAccessibleName("Locker 1: Sara M.");
  });

  it("shows what others do, in the list, in the chart and to a screen reader", async () => {
    const came = movement({ visitId: "a", at: "2026-12-25T09:57:00Z" });
    await renderDemo(gym({ 1: 1 }, [came]));
    // The first picture is not news.
    expect(screen.getByRole("status")).toBeEmptyDOMElement();

    const next = movement({ visitId: "b", memberNumber: 2, lockerNumber: 3, inside: 2 });
    await arrives(gym({ 1: 1, 3: 2 }, [came, next]));

    expect(screen.getByRole("status")).toHaveTextContent("Ali R. came in · Locker 3 · 2 inside");
    const list = screen.getByRole("list", { name: "Arrivals and departures" });
    expect(
      within(list)
        .getAllByRole("listitem")
        .map((item) => item.textContent),
    ).toEqual([
      "Ali R. came injust nowLocker 3 · 2 inside",
      "Sara M. came in3 minutes agoLocker 1 · 1 inside",
    ]);
    expect(
      screen.getByRole("img", {
        name: "Members inside: now 2 of 6, at least 1 and at most 2 lately",
      }),
    ).toBeInTheDocument();
  });

  it("reads out the column under the pointer, and the newest one otherwise", async () => {
    await renderDemo(
      gym({ 1: 1 }, [
        movement({ visitId: "a" }),
        movement({ visitId: "b", memberNumber: 2, lockerNumber: 3, inside: 2 }),
        movement({ visitId: "b", kind: "out", memberNumber: 2, lockerNumber: 3, inside: 1 }),
      ]),
    );
    const readout = screen.getByTestId("gym-chart-readout");
    const columns = screen.getAllByTestId("gym-chart-column");
    expect(columns).toHaveLength(3);
    expect(readout).toHaveTextContent("Ali R. left · Locker 3 · 1 inside");

    fireEvent.pointerEnter(columns[1] as HTMLElement);
    expect(readout).toHaveTextContent("Ali R. came in · Locker 3 · 2 inside");

    fireEvent.pointerLeave(screen.getByRole("img"), { pointerType: "mouse" });
    expect(readout).toHaveTextContent("Ali R. left");
  });

  it("says what to do when every locker is taken", async () => {
    await renderDemo({ ...gym({ 1: 1, 2: 2 }), lockers: gym({ 1: 1, 2: 2 }).lockers.slice(0, 2) });

    expect(screen.getByTestId("gym-summary")).toHaveTextContent("End a visit to make room");
  });

  it("has nobody to let in when all members are inside", async () => {
    await renderDemo(gym({ 1: 1, 2: 2, 3: 3, 4: 4 }));

    fireEvent.click(locker(5));

    expect(locker(5)).toHaveAttribute("aria-disabled", "true");
    expect(api.POST).not.toHaveBeenCalled();
  });

  it("resets the gym, and explains a reset that came too soon", async () => {
    await renderDemo(gym({ 1: 1 }));
    api.POST.mockResolvedValue({ data: { resetAt: "2026-12-25T10:00:00Z" } });
    api.GET.mockResolvedValue({ data: gym({ 6: 4 }) });
    const reset = screen.getByRole("button", { name: "Reset the gym" });

    fireEvent.click(reset);
    expect(await screen.findByText("The gym is back in its starting state.")).toBeInTheDocument();
    await waitFor(() => expect(locker(6)).toHaveAccessibleName("Locker 6: Reza T."));

    api.POST.mockResolvedValue({ error: { code: "demo.reset_cooldown" } });
    await waitFor(() => expect(reset).toBeEnabled());
    fireEvent.click(reset);
    expect(await screen.findByRole("alert")).toHaveTextContent("Try again in a minute");
  });

  it("watches only while the page is visible", async () => {
    await renderDemo(gym());

    setVisibility("hidden");
    expect(FakeEventSource.last.readyState).toBe(FakeEventSource.CLOSED);
    expect(FakeEventSource.opened).toHaveLength(1);

    setVisibility("visible");
    expect(FakeEventSource.opened).toHaveLength(2);
    await arrives(gym({ 1: 1 }));
    expect(locker(1)).toHaveAccessibleName("Locker 1: Sara M.");
  });

  it("closes the connection when the visitor goes to another page", async () => {
    const { unmount } = render(
      <NextIntlClientProvider locale="en" messages={en}>
        <GymDemo />
      </NextIntlClientProvider>,
    );

    unmount();

    expect(FakeEventSource.last.readyState).toBe(FakeEventSource.CLOSED);
  });

  it("says that the demo can't be reached, and recovers by itself", async () => {
    api.GET.mockResolvedValue({ error: "" });
    render(
      <NextIntlClientProvider locale="en" messages={en}>
        <GymDemo />
      </NextIntlClientProvider>,
    );

    act(() => FakeEventSource.last.refuse());
    expect(await screen.findByRole("alert")).toHaveTextContent("can't be reached");
    expect(connection()).toHaveTextContent("The server isn't answering");

    await arrives(gym());
    expect(screen.queryByRole("alert")).toBeNull();
    expect(connection()).toHaveTextContent("Live");
  });

  it("moves through the lockers with the arrow keys, as one Tab stop", async () => {
    await renderDemo(gym());

    locker(1).focus();
    fireEvent.keyDown(locker(1), { key: "ArrowDown" });
    expect(locker(6)).toHaveFocus();
    // The last row is shorter: there is nothing to the right.
    fireEvent.keyDown(locker(6), { key: "ArrowRight" });
    expect(locker(6)).toHaveFocus();
    fireEvent.keyDown(locker(6), { key: "ArrowUp" });

    expect(locker(1)).toHaveFocus();
    const tabStops = within(screen.getByRole("grid"))
      .getAllByRole("button")
      .filter((button) => button.tabIndex === 0);
    expect(tabStops).toEqual([locker(1)]);
  });
});
