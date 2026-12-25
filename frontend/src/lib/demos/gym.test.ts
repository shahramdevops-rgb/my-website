import { describe, expect, it } from "vitest";
import { type Gym, laterOf, memberName, membersOutside, momentOf } from "./gym";

const gym = (fields: Partial<Gym> = {}): Gym => ({
  takenAt: "2026-12-25T10:00:00Z",
  members: [1, 2, 3].map((number) => ({
    number,
    nameFa: `عضو ${number}`,
    nameEn: `Member ${number}`,
  })),
  lockers: [
    { number: 1, visit: null },
    { number: 2, visit: { id: "visit", memberNumber: 1 } },
  ],
  movements: [],
  ...fields,
});

describe("laterOf", () => {
  // .NET leaves out trailing zeros, so the texts can't be compared as they are.
  const older = gym({ takenAt: "2026-12-25T10:00:00.5+00:00" });
  const newer = gym({ takenAt: "2026-12-25T10:00:00.5123456+00:00" });

  it("keeps the newer picture when an older one arrives late", () => {
    expect(laterOf(newer, older)).toBe(newer);
    expect(laterOf(older, newer)).toBe(newer);
  });

  it("takes what arrives when there is nothing yet, or nothing newer", () => {
    expect(laterOf(null, older)).toBe(older);
    const again = gym({ takenAt: older.takenAt });
    expect(laterOf(older, again)).toBe(again);
  });
});

it("offers the members who are neither inside nor on their way in", () => {
  expect(membersOutside(gym(), []).map(({ number }) => number)).toEqual([2, 3]);
  expect(membersOutside(gym(), [2]).map(({ number }) => number)).toEqual([3]);
});

it("names a member in the page's language, and nobody without a word", () => {
  const [member] = gym().members;

  expect(memberName(member, "fa")).toBe("عضو 1");
  expect(memberName(member, "en")).toBe("Member 1");
  expect(memberName(undefined, "en")).toBe("");
});

it("counts from the newest movement when it is younger than the picture", () => {
  const movement = {
    visitId: "visit",
    kind: "in",
    memberNumber: 1,
    lockerNumber: 2,
    at: "2026-12-25T10:00:00.004Z",
    inside: 1,
  } as const;

  expect(momentOf(gym({ movements: [movement] }))).toEqual(new Date("2026-12-25T10:00:00.004Z"));
  expect(momentOf(gym())).toEqual(new Date("2026-12-25T10:00:00Z"));
});
