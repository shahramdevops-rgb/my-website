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
