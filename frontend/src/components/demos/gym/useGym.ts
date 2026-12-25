import { useCallback, useEffect, useState } from "react";
import { browserApi } from "@/lib/api/browser";
import { askDemo, type DemoAnswer, type DemoFailure } from "@/lib/demos/ask";
import { type Gym, laterOf } from "@/lib/demos/gym";
import { type GymConnection, readGym, watchGym } from "@/lib/demos/watch-gym";

/** A click on a locker the API has not answered yet; `member` is the one who is coming in. */
export type PendingLocker = { locker: number; member?: number };

export type Notice = { kind: "failure"; failure: DemoFailure } | { kind: "reset" };

/** The gym as everybody sees it, how its changes reach this page, and what a visitor can do at the desk. */
export function useGym() {
  const [gym, setGym] = useState<Gym | null>(null);
  const [connection, setConnection] = useState<GymConnection>("connecting");
  const [pending, setPending] = useState<readonly PendingLocker[]>([]);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [resetting, setResetting] = useState(false);

  const show = useCallback((arrived: Gym) => setGym((shown) => laterOf(shown, arrived)), []);

  useEffect(() => {
    let stop = () => {};
    // Only a visible page watches. The API has room for a limited number of watchers, and over HTTP/1.1 a browser opens
    // six connections to a site at most: a few forgotten tabs would use them all up.
    const follow = () => {
      stop();
      stop =
        document.visibilityState === "visible"
          ? watchGym({ onGym: show, onConnection: setConnection })
          : () => {};
    };

    follow();
    document.addEventListener("visibilitychange", follow);
    return () => {
      stop();
      document.removeEventListener("visibilitychange", follow);
    };
  }, [show]);

  async function read() {
    const answer = await readGym();
    if (answer.ok) show(answer.data);
  }

  async function send(click: PendingLocker, request: () => Promise<DemoAnswer<Gym>>) {
    setPending((clicks) => [...clicks, click]);
    setNotice(null);
    const answer = await request();
    if (answer.ok) show(answer.data);
    else {
      setNotice({ kind: "failure", failure: answer.failure });
      // What was refused was probably decided on an old picture.
      await read();
    }
    setPending((clicks) => clicks.filter((other) => other !== click));
  }

  function checkIn(member: number, locker: number) {
    void send({ locker, member }, () =>
      askDemo(() =>
        browserApi.POST("/api/demos/gym/checkins", {
          body: { memberNumber: member, lockerNumber: locker },
        }),
      ),
    );
  }

  /** Ends this one visit: by the time the click arrives, the locker may have somebody else in it. */
  function checkOut(locker: number, visitId: string) {
    void send({ locker }, () =>
      askDemo(() =>
        browserApi.POST("/api/demos/gym/checkins/{visitId}/checkout", {
          params: { path: { visitId } },
        }),
      ),
    );
  }

  async function reset() {
    setResetting(true);
    setNotice(null);
    const answer = await askDemo(() =>
      browserApi.POST("/api/demos/{key}/reset", { params: { path: { key: "gym" } } }),
    );
    setNotice(answer.ok ? { kind: "reset" } : { kind: "failure", failure: answer.failure });
    await read();
    setResetting(false);
  }

  return { gym, connection, pending, notice, resetting, checkIn, checkOut, reset };
}
