import { describe, expect, it } from "vitest";
import {
  type CinemaSeat,
  countStates,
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
