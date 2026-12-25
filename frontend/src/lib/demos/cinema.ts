// The cinema demo without React (P6-T11): what the seat map and its panels need to know about a hall.
import type { components } from "@/lib/api/schema";

export type CinemaHall = components["schemas"]["CinemaHallDto"];
export type CinemaSeat = components["schemas"]["CinemaSeatDto"];
export type SeatState = components["schemas"]["CinemaSeatState"];
export type SeatPlace = components["schemas"]["SeatPlace"];

export const seatStates = [
  "free",
  "yours",
  "held",
  "bought",
  "sold",
] as const satisfies SeatState[];

export function seatKey({ row, number }: SeatPlace): string {
  return `${row}-${number}`;
}

export function isSameSeat(a: SeatPlace, b: SeatPlace): boolean {
  return a.row === b.row && a.number === b.number;
}

/** The seats row by row, as they stand in the hall. */
export function seatRows(seats: readonly CinemaSeat[]): CinemaSeat[][] {
  return Object.values(Object.groupBy(seats, (seat) => seat.row)).filter(
    (row) => row !== undefined,
  );
}

/** The hall with one seat in another state: what a click shows before the API has answered. */
export function withSeatState(hall: CinemaHall, place: SeatPlace, state: SeatState): CinemaHall {
  return {
    ...hall,
    seats: hall.seats.map((seat) => (isSameSeat(seat, place) ? { ...seat, state } : seat)),
  };
}

export function countStates(seats: readonly CinemaSeat[]): Record<SeatState, number> {
  const counts: Record<SeatState, number> = { free: 0, yours: 0, held: 0, bought: 0, sold: 0 };
  for (const seat of seats) counts[seat.state]++;
  return counts;
}

export function totalPrice(seats: readonly CinemaSeat[]): number {
  return seats.reduce((sum, seat) => sum + seat.price, 0);
}

/** Any free seat, for the two buyers of the race; undefined in a full hall. `random` is 0 ≤ x < 1. */
export function pickFreeSeat(
  seats: readonly CinemaSeat[],
  random: number = Math.random(),
): CinemaSeat | undefined {
  const free = seats.filter((seat) => seat.state === "free");
  return free[Math.floor(random * free.length)];
}

/**
 * Where a key moves the focus in the hall: one seat at a time, Home/End to the ends of a row. The hall is drawn the
 * same way round in both languages, so "right" is always the next number. Undefined for any other key.
 */
export function moveFocus(
  from: SeatPlace,
  key: string,
  size: { rows: number; seats: number },
): SeatPlace | undefined {
  const clamp = (value: number, max: number) => Math.min(Math.max(value, 1), max);
  switch (key) {
    case "ArrowRight":
      return { ...from, number: clamp(from.number + 1, size.seats) };
    case "ArrowLeft":
      return { ...from, number: clamp(from.number - 1, size.seats) };
    case "ArrowDown":
      return { ...from, row: clamp(from.row + 1, size.rows) };
    case "ArrowUp":
      return { ...from, row: clamp(from.row - 1, size.rows) };
    case "Home":
      return { ...from, number: 1 };
    case "End":
      return { ...from, number: size.seats };
    default:
      return undefined;
  }
}

/** Problem codes of the API (`DemoErrors` in PersonalSite.Application) → keys of `demos.cinema.failures`. */
const failureKeys = {
  "demo.seat_taken": "seatTaken",
  "demo.too_many_seats": "tooManySeats",
  "demo.reset_cooldown": "resetCooldown",
  "request.rate_limited": "rateLimited",
} as const;

export type CinemaFailure = (typeof failureKeys)[keyof typeof failureKeys] | "unavailable";

export type CinemaAnswer<T> = { ok: true; data: T } | { ok: false; failure: CinemaFailure };

/** Sends one request of the generated client. A request that never got an answer fails like a 500, not by throwing. */
export async function askCinema<T>(
  request: () => Promise<{ data?: T; error?: unknown }>,
): Promise<CinemaAnswer<T>> {
  try {
    const { data, error } = await request();
    return data === undefined ? { ok: false, failure: failureOf(error) } : { ok: true, data };
  } catch {
    return { ok: false, failure: "unavailable" };
  }
}

function failureOf(problem: unknown): CinemaFailure {
  const code =
    typeof problem === "object" && problem !== null && "code" in problem ? problem.code : undefined;
  return typeof code === "string" && Object.hasOwn(failureKeys, code)
    ? failureKeys[code as keyof typeof failureKeys]
    : "unavailable";
}
