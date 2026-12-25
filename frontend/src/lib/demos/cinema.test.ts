import { describe, expect, it } from "vitest";
import {
  askCinema,
  type CinemaSeat,
  countStates,
  moveFocus,
  pickFreeSeat,
  seatRows,
  type SeatState,
  totalPrice,
  withSeatState,
} from "./cinema";

const seat = (row: number, number: number, state: SeatState = "free", price = 80_000) =>
  ({ row, number, state, price }) satisfies CinemaSeat;

describe("seatRows", () => {
  it("groups the seats by row, in the order of the rows", () => {
    const rows = seatRows([seat(1, 1), seat(1, 2), seat(2, 1), seat(10, 1)]);

    expect(rows.map((row) => row.map(({ row: r, number }) => `${r}-${number}`))).toEqual([
      ["1-1", "1-2"],
      ["2-1"],
      ["10-1"],
    ]);
  });
});

describe("withSeatState", () => {
  it("changes that seat only and leaves the hall it got alone", () => {
    const hall = { seats: [seat(1, 1), seat(1, 2)], holdSecondsLeft: null, maxSeats: 6 };

    const shown = withSeatState(hall, { row: 1, number: 2 }, "yours");

    expect(shown.seats.map(({ state }) => state)).toEqual(["free", "yours"]);
    expect(hall.seats.map(({ state }) => state)).toEqual(["free", "free"]);
  });
});

it("counts the states and adds up the prices", () => {
  const seats = [seat(1, 1, "sold"), seat(1, 2, "yours"), seat(8, 1, "yours", 150_000)];

  expect(countStates(seats)).toEqual({ free: 0, yours: 2, held: 0, bought: 0, sold: 1 });
  expect(totalPrice(seats.slice(1))).toBe(230_000);
});

describe("pickFreeSeat", () => {
  const seats = [seat(1, 1, "sold"), seat(1, 2), seat(1, 3, "held"), seat(1, 4)];

  it.each([
    [0, 2],
    [0.49, 2],
    [0.5, 4],
    [0.999, 4],
  ])("picks only free seats (random %s → seat %s)", (random, number) => {
    expect(pickFreeSeat(seats, random)?.number).toBe(number);
  });

  it("has nothing to pick in a full hall", () => {
    expect(pickFreeSeat([seat(1, 1, "sold")])).toBeUndefined();
  });
});

describe("moveFocus", () => {
  const size = { rows: 8, seats: 12 };

  it.each([
    ["ArrowRight", { row: 3, number: 6 }],
    ["ArrowLeft", { row: 3, number: 4 }],
    ["ArrowDown", { row: 4, number: 5 }],
    ["ArrowUp", { row: 2, number: 5 }],
    ["Home", { row: 3, number: 1 }],
    ["End", { row: 3, number: 12 }],
  ])("%s moves one step or to the end of the row", (key, expected) => {
    expect(moveFocus({ row: 3, number: 5 }, key, size)).toEqual(expected);
  });

  it.each([
    [{ row: 1, number: 1 }, "ArrowLeft"],
    [{ row: 1, number: 1 }, "ArrowUp"],
    [{ row: 8, number: 12 }, "ArrowRight"],
    [{ row: 8, number: 12 }, "ArrowDown"],
  ])("stays inside the hall (%o, %s)", (from, key) => {
    expect(moveFocus(from, key, size)).toEqual(from);
  });

  it("leaves other keys to the browser", () => {
    expect(moveFocus({ row: 1, number: 1 }, "Tab", size)).toBeUndefined();
  });
});

describe("askCinema", () => {
  it("passes the answer on", async () => {
    expect(await askCinema(async () => ({ data: 1 }))).toEqual({ ok: true, data: 1 });
  });

  it.each([
    [{ code: "demo.seat_taken" }, "seatTaken"],
    [{ code: "demo.too_many_seats" }, "tooManySeats"],
    [{ code: "demo.reset_cooldown" }, "resetCooldown"],
    [{ code: "request.rate_limited" }, "rateLimited"],
    [{ code: "something.new" }, "unavailable"],
    [{ code: "toString" }, "unavailable"],
    ["<html>502</html>", "unavailable"],
    [undefined, "unavailable"],
  ])("turns the problem %o into %s", async (error, failure) => {
    expect(await askCinema(async () => ({ error }))).toEqual({ ok: false, failure });
  });

  it("answers instead of throwing when the network is down", async () => {
    const offline = async () => {
      throw new TypeError("Failed to fetch");
    };

    expect(await askCinema(offline)).toEqual({ ok: false, failure: "unavailable" });
  });
});
