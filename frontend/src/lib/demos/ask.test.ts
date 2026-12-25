import { describe, expect, it } from "vitest";
import { askDemo } from "./ask";

describe("askDemo", () => {
  it("passes the answer on", async () => {
    expect(await askDemo(async () => ({ data: 1 }))).toEqual({ ok: true, data: 1 });
  });

  it.each([
    [{ code: "demo.seat_taken" }, "seatTaken"],
    [{ code: "demo.too_many_seats" }, "tooManySeats"],
    [{ code: "demo.locker_taken" }, "lockerTaken"],
    [{ code: "demo.member_inside" }, "memberInside"],
    [{ code: "demo.reset_cooldown" }, "resetCooldown"],
    [{ code: "request.rate_limited" }, "rateLimited"],
    [{ code: "something.new" }, "unavailable"],
    [{ code: "toString" }, "unavailable"],
    ["<html>502</html>", "unavailable"],
    [undefined, "unavailable"],
  ])("turns the problem %o into %s", async (error, failure) => {
    expect(await askDemo(async () => ({ error }))).toEqual({ ok: false, failure });
  });

  it("answers instead of throwing when the network is down", async () => {
    const offline = async () => {
      throw new TypeError("Failed to fetch");
    };

    expect(await askDemo(offline)).toEqual({ ok: false, failure: "unavailable" });
  });
});
