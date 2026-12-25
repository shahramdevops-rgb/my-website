import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { CinemaHall, SeatPlace, SeatState } from "@/lib/demos/cinema";
import en from "../../../../messages/en.json";
import { CinemaDemo } from "./CinemaDemo";

const api = vi.hoisted(() => ({ GET: vi.fn(), PUT: vi.fn(), DELETE: vi.fn(), POST: vi.fn() }));
vi.mock("@/lib/api/browser", () => ({ browserApi: api }));

/** Two rows of three seats; `states` names the ones that aren't free. */
function hall(states: Record<string, SeatState> = {}): CinemaHall {
  const seats = [1, 2].flatMap((row) =>
    [1, 2, 3].map((number) => ({
      row,
      number,
      state: states[`${row}-${number}`] ?? ("free" as const),
      price: row * 100_000,
    })),
  );
  const holds = seats.some(({ state }) => state === "yours");
  return { seats, holdSecondsLeft: holds ? 125 : null, maxSeats: 6 };
}

/** A promise the test settles itself: an API that hasn't answered yet. */
function later<T>() {
  let answer!: (value: T) => void;
  const promise = new Promise<T>((resolve) => (answer = resolve));
  return { promise, answer };
}

async function renderDemo() {
  render(
    <NextIntlClientProvider locale="en" messages={en}>
      <CinemaDemo />
    </NextIntlClientProvider>,
  );
  await screen.findByRole("grid");
}

const seat = (row: number, number: number) =>
  screen.getByRole("button", { name: new RegExp(`^Row ${row}, seat ${number}:`) });

beforeEach(() => {
  vi.resetAllMocks();
  api.GET.mockResolvedValue({ data: hall() });
});

describe("CinemaDemo", () => {
  it("names every seat with its state and price, and sums the hall up in words", async () => {
    api.GET.mockResolvedValue({
      data: hall({ "1-1": "sold", "1-2": "held", "1-3": "bought", "2-1": "yours" }),
    });
    await renderDemo();

    expect(seat(1, 1)).toHaveAccessibleName("Row 1, seat 1: Sold, 100,000 toman");
    expect(seat(1, 1)).toHaveAttribute("aria-disabled", "true");
    expect(seat(2, 1)).toHaveAttribute("aria-pressed", "true");
    expect(seat(2, 2)).toHaveAccessibleName("Row 2, seat 2: Free, 200,000 toman");
    expect(screen.getByText("Free: 2 · Held by others: 1 · Sold: 2")).toBeInTheDocument();
    expect(screen.getByText("Held for you for 2:05")).toBeInTheDocument();
  });

  it("shows a picked seat and the new total before the API has answered", async () => {
    const put = later<{ data: CinemaHall }>();
    api.PUT.mockReturnValue(put.promise);
    await renderDemo();

    fireEvent.click(seat(1, 1));
    fireEvent.click(seat(2, 1));

    expect(seat(1, 1)).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByTestId("cinema-total")).toHaveTextContent("300,000 toman");
    // One request at a time: the second waits for the first one's answer.
    await waitFor(() => expect(api.PUT).toHaveBeenCalledTimes(1));

    api.PUT.mockResolvedValue({ data: hall({ "1-1": "yours", "2-1": "yours" }) });
    await act(async () => put.answer({ data: hall({ "1-1": "yours" }) }));

    await waitFor(() => expect(api.PUT).toHaveBeenCalledTimes(2));
    expect(screen.getByTestId("cinema-total")).toHaveTextContent("300,000 toman");
  });

  it("takes a refused seat back and says why", async () => {
    await renderDemo();
    api.PUT.mockResolvedValue({ error: { code: "demo.seat_taken" } });
    api.GET.mockResolvedValue({ data: hall({ "1-1": "sold" }) });

    fireEvent.click(seat(1, 1));

    expect(await screen.findByRole("alert")).toHaveTextContent("Somebody was faster");
    await waitFor(() => expect(seat(1, 1)).toHaveAccessibleName(/Sold/));
    expect(screen.queryByTestId("cinema-total")).toBeNull();
  });

  it("releases a seat of yours and never asks for a taken one", async () => {
    api.GET.mockResolvedValue({ data: hall({ "1-1": "yours", "1-2": "sold", "1-3": "held" }) });
    api.DELETE.mockResolvedValue({ data: hall() });
    await renderDemo();

    for (const number of [1, 2, 3]) fireEvent.click(seat(1, number));

    await waitFor(() => expect(api.DELETE).toHaveBeenCalledTimes(1));
    expect(api.DELETE.mock.calls[0]?.[1]).toEqual({ params: { path: { row: 1, number: 1 } } });
    expect(api.PUT).not.toHaveBeenCalled();
  });

  it("buys the held seats and says what they cost, by the API's own sum", async () => {
    api.GET.mockResolvedValue({ data: hall({ "1-1": "yours", "1-2": "yours" }) });
    await renderDemo();
    api.POST.mockResolvedValue({ data: { seats: [], total: 200_000 } });
    api.GET.mockResolvedValue({ data: hall({ "1-1": "bought", "1-2": "bought" }) });

    fireEvent.click(screen.getByRole("button", { name: "Buy" }));

    expect(await screen.findByText(/Seats bought: 2, for 200,000 toman/)).toBeInTheDocument();
    expect(api.POST.mock.calls[0]?.[1]).toEqual({
      body: {
        seats: [
          { row: 1, number: 1 },
          { row: 1, number: 2 },
        ],
      },
    });
    await waitFor(() => expect(seat(1, 1)).toHaveAccessibleName(/Bought by you/));
  });

  it("races two purchases of one free seat, only one of them with this visitor's cookie", async () => {
    await renderDemo();
    type Purchase = { body: { seats: SeatPlace[] }; credentials?: string };
    const stranger = later<{ data: { seats: SeatPlace[]; total: number } }>();
    api.POST.mockImplementation((_path: string, { credentials }: Purchase) =>
      credentials === "omit"
        ? stranger.promise
        : Promise.resolve({ error: { code: "demo.seat_taken" } }),
    );

    fireEvent.click(screen.getByRole("button", { name: "Simulate a simultaneous purchase" }));

    // Both are on their way before either was answered: that is what makes it a race.
    await waitFor(() => expect(api.POST).toHaveBeenCalledTimes(2));
    const sent = api.POST.mock.calls.map(([, purchase]) => purchase as Purchase);
    expect(sent[0]?.body).toEqual(sent[1]?.body);
    expect(sent.filter(({ credentials }) => credentials === "omit")).toHaveLength(1);
    await act(async () => stranger.answer({ data: { seats: [], total: 100_000 } }));

    const result = await screen.findByTestId("cinema-race-result");
    await waitFor(() => expect(result).toHaveTextContent("Seat already taken"));
    const [you, other] = within(result).getAllByRole("definition");
    expect(you).toHaveTextContent("Seat already taken");
    expect(other).toHaveTextContent("Bought the seat");
    expect(result).toHaveTextContent("exactly one buyer wins");
  });

  it("doesn't explain a race nobody won", async () => {
    await renderDemo();
    api.POST.mockRejectedValue(new TypeError("Failed to fetch"));

    fireEvent.click(screen.getByRole("button", { name: "Simulate a simultaneous purchase" }));

    const result = await screen.findByTestId("cinema-race-result");
    await waitFor(() => expect(within(result).getAllByText("No answer")).toHaveLength(2));
    expect(result).not.toHaveTextContent("exactly one buyer wins");
  });

  it("has no seat to race for in a full hall", async () => {
    const all = ["1-1", "1-2", "1-3", "2-1", "2-2", "2-3"];
    api.GET.mockResolvedValue({ data: hall(Object.fromEntries(all.map((key) => [key, "sold"]))) });
    await renderDemo();

    fireEvent.click(screen.getByRole("button", { name: "Simulate a simultaneous purchase" }));

    expect(await screen.findByText(/No free seat is left/)).toBeInTheDocument();
    expect(api.POST).not.toHaveBeenCalled();
  });

  it("moves through the hall with the arrow keys, as one Tab stop", async () => {
    await renderDemo();
    const tabStops = () =>
      within(screen.getByRole("grid"))
        .getAllByRole("button")
        .filter((button) => button.tabIndex === 0);

    seat(1, 1).focus();
    fireEvent.keyDown(seat(1, 1), { key: "ArrowRight" });
    fireEvent.keyDown(seat(1, 2), { key: "ArrowDown" });

    expect(seat(2, 2)).toHaveFocus();
    expect(tabStops()).toEqual([seat(2, 2)]);
  });

  it("says that the demo can't be reached, and tries again", async () => {
    api.GET.mockResolvedValue({ error: "" });
    render(
      <NextIntlClientProvider locale="en" messages={en}>
        <CinemaDemo />
      </NextIntlClientProvider>,
    );
    expect(await screen.findByRole("alert")).toHaveTextContent("can't be reached");

    api.GET.mockResolvedValue({ data: hall() });
    fireEvent.click(screen.getByRole("button", { name: "Try again" }));

    expect(await screen.findByRole("grid")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).toBeNull();
  });
});
