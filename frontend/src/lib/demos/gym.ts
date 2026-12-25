// The gym demo without React (P6-T12): what its parts need to know about a picture of the gym.
import type { components } from "@/lib/api/schema";
import type { Locale } from "@/lib/i18n/config";

export type Gym = components["schemas"]["GymDto"];
export type GymMember = components["schemas"]["GymMemberDto"];
export type GymLocker = components["schemas"]["GymLockerDto"];
export type GymMovement = components["schemas"]["GymMovementDto"];

/**
 * The picture to show when another one arrives. They come on two ways (the stream, and the answer to a click), so an
 * older one can arrive after a newer one.
 */
export function laterOf(shown: Gym | null, arrived: Gym): Gym {
  return shown && Date.parse(shown.takenAt) > Date.parse(arrived.takenAt) ? shown : arrived;
}

export function memberName(member: GymMember | undefined, locale: Locale): string {
  return (locale === "fa" ? member?.nameFa : member?.nameEn) ?? "";
}

/** Who can be checked in: not inside, and not on the way in through a click that has no answer yet. */
export function membersOutside(gym: Gym, arriving: readonly number[]): GymMember[] {
  const inside = new Set(arriving);
  for (const { visit } of gym.lockers) if (visit) inside.add(visit.memberNumber);
  return gym.members.filter(({ number }) => !inside.has(number));
}

/** A visit has two movements at most: it begins and it ends. */
export function movementKey({ visitId, kind }: GymMovement): string {
  return `${visitId}-${kind}`;
}

/**
 * The moment "3 minutes ago" is counted from: the server's, because the visitor's clock may be wrong. Not simply
 * `takenAt`: a movement can be a few milliseconds younger than the start of the picture it is in.
 */
export function momentOf({ takenAt, movements }: Gym): Date {
  return new Date(Math.max(...[takenAt, ...movements.map(({ at }) => at)].map(Date.parse)));
}
