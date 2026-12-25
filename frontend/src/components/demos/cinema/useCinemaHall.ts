import { useCallback, useEffect, useRef, useState } from "react";
import { browserApi } from "@/lib/api/browser";
import { askDemo, type DemoFailure } from "@/lib/demos/ask";
import {
  type CinemaHall,
  type CinemaSeat,
  isSameSeat,
  pickFreeSeat,
  type SeatPlace,
  type SeatState,
  withSeatState,
} from "@/lib/demos/cinema";

/** How often the hall is read again while the page is visible: other visitors use it too. */
const refreshMs = 5_000;

export type Notice =
  | { kind: "failure"; failure: DemoFailure }
  | { kind: "bought"; count: number; total: number }
  | { kind: "reset" }
  | { kind: "full" };

/** One buyer's side of the race. `ms` is measured in the browser, from sending the request to its answer. */
export type RaceAnswer = { outcome: "bought" | "taken" | "failed"; ms: number };
export type RaceResult = { seat: SeatPlace; you: RaceAnswer; stranger: RaceAnswer };

type Busy = "buying" | "racing" | "resetting";
/** A click the API has not answered yet. */
type Pending = { place: SeatPlace; state: SeatState };

/** `stranger`: without this browser's cookie, so the API sees a visitor it has never met. */
async function buy(seats: readonly SeatPlace[], stranger = false) {
  return askDemo(() =>
    browserApi.POST("/api/demos/cinema/purchases", {
      body: { seats: seats.map(({ row, number }) => ({ row, number })) },
      ...(stranger ? { credentials: "omit" } : {}),
    }),
  );
}

async function timedPurchase(seat: SeatPlace, stranger: boolean): Promise<RaceAnswer> {
  const start = performance.now();
  const answer = await buy([seat], stranger);
  const ms = performance.now() - start;
  if (answer.ok) return { outcome: "bought", ms };
  return { outcome: answer.failure === "seatTaken" ? "taken" : "failed", ms };
}

/**
 * The hall and everything a visitor can do in it. A click shows at once and is taken back if the API refuses it. The
 * requests themselves go one after another: every answer is the whole hall, and two that overtake each other would
 * leave the older one on the screen.
 */
export function useCinemaHall() {
  const [answered, setAnswered] = useState<CinemaHall | null>(null);
  const [unreachable, setUnreachable] = useState(false);
  const [pending, setPending] = useState<readonly Pending[]>([]);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [refused, setRefused] = useState<SeatPlace | null>(null);
  const [race, setRace] = useState<RaceResult | null>(null);
  const [busy, setBusy] = useState<Busy | null>(null);
  const queue = useRef<Promise<void>>(Promise.resolve());

  const enqueue = useCallback((task: () => Promise<void>) => {
    queue.current = queue.current.then(task);
    return queue.current;
  }, []);

  const read = useCallback(async () => {
    const answer = await askDemo(() => browserApi.GET("/api/demos/cinema"));
    if (answer.ok) setAnswered(answer.data);
    setUnreachable(!answer.ok);
  }, []);

  const refresh = useCallback(() => void enqueue(read), [enqueue, read]);

  useEffect(() => {
    refresh();
    const timer = setInterval(() => {
      if (document.visibilityState === "visible") refresh();
    }, refreshMs);
    return () => clearInterval(timer);
  }, [refresh]);

  const hall =
    answered &&
    pending.reduce((shown, { place, state }) => withSeatState(shown, place, state), answered);

  function toggle(seat: CinemaSeat) {
    const hold = seat.state === "free";
    if (!hold && seat.state !== "yours") return;

    const click: Pending = { place: seat, state: hold ? "yours" : "free" };
    const path = { params: { path: { row: seat.row, number: seat.number } } };
    setPending((clicks) => [...clicks, click]);
    setNotice(null);
    setRefused(null);

    void enqueue(async () => {
      const answer = await askDemo(() =>
        hold
          ? browserApi.PUT("/api/demos/cinema/seats/{row}/{number}/hold", path)
          : browserApi.DELETE("/api/demos/cinema/seats/{row}/{number}/hold", path),
      );
      if (answer.ok) setAnswered(answer.data);
      else {
        setNotice({ kind: "failure", failure: answer.failure });
        setRefused(seat);
        await read();
      }
      setPending((clicks) => clicks.filter((other) => other !== click));
    });
  }

  function run(name: Busy, task: () => Promise<void>) {
    setBusy(name);
    setNotice(null);
    setRefused(null);
    void enqueue(async () => {
      await task();
      await read();
      setBusy(null);
    });
  }

  function buyHeldSeats() {
    const seats = hall?.seats.filter((seat) => seat.state === "yours") ?? [];
    if (seats.length === 0) return;
    run("buying", async () => {
      const answer = await buy(seats);
      setNotice(
        answer.ok
          ? { kind: "bought", count: seats.length, total: answer.data.total }
          : { kind: "failure", failure: answer.failure },
      );
    });
  }

  /** Two real purchases of one seat, sent together: this visitor's and a stranger's. */
  function startRace() {
    const seat = pickFreeSeat(hall?.seats ?? []);
    if (!seat) {
      setNotice({ kind: "full" });
      return;
    }

    setRace(null);
    run("racing", async () => {
      // A coin decides who sends first; otherwise the same one would win nearly every time.
      const youFirst = Math.random() < 0.5;
      const [first, second] = await Promise.all([
        timedPurchase(seat, !youFirst),
        timedPurchase(seat, youFirst),
      ]);
      setRace({
        seat: { row: seat.row, number: seat.number },
        you: youFirst ? first : second,
        stranger: youFirst ? second : first,
      });
    });
  }

  function reset() {
    run("resetting", async () => {
      const answer = await askDemo(() =>
        browserApi.POST("/api/demos/{key}/reset", { params: { path: { key: "cinema" } } }),
      );
      if (answer.ok) setRace(null);
      setNotice(answer.ok ? { kind: "reset" } : { kind: "failure", failure: answer.failure });
    });
  }

  return {
    hall,
    /** Changes with every answer of the API, so the countdown starts anew from the API's number. */
    answered,
    unreachable,
    notice,
    race,
    busy,
    isRefused: (seat: SeatPlace) => refused !== null && isSameSeat(refused, seat),
    refresh,
    toggle,
    buyHeldSeats,
    startRace,
    reset,
  };
}
