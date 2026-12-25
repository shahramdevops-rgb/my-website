// How every live demo talks to the API: an answer is a value, also when it is a refusal or none at all.

/** Problem codes of the API (`DemoErrors` in PersonalSite.Application) → keys of `demos.failures`. */
const failureKeys = {
  "demo.seat_taken": "seatTaken",
  "demo.too_many_seats": "tooManySeats",
  "demo.locker_taken": "lockerTaken",
  "demo.member_inside": "memberInside",
  "demo.reset_cooldown": "resetCooldown",
  "request.rate_limited": "rateLimited",
} as const;

export type DemoFailure = (typeof failureKeys)[keyof typeof failureKeys] | "unavailable";

export type DemoAnswer<T> = { ok: true; data: T } | { ok: false; failure: DemoFailure };

/** Sends one request of the generated client. A request that never got an answer fails like a 500, not by throwing. */
export async function askDemo<T>(
  request: () => Promise<{ data?: T; error?: unknown }>,
): Promise<DemoAnswer<T>> {
  try {
    const { data, error } = await request();
    return data === undefined ? { ok: false, failure: failureOf(error) } : { ok: true, data };
  } catch {
    return { ok: false, failure: "unavailable" };
  }
}

function failureOf(problem: unknown): DemoFailure {
  const code =
    typeof problem === "object" && problem !== null && "code" in problem ? problem.code : undefined;
  return typeof code === "string" && Object.hasOwn(failureKeys, code)
    ? failureKeys[code as keyof typeof failureKeys]
    : "unavailable";
}
