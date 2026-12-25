import { browserApi } from "@/lib/api/browser";
import type { paths } from "@/lib/api/schema";
import { askDemo } from "./ask";
import type { Gym } from "./gym";

/** How the page learns of changes right now; keys of `demos.gym.connection`. */
export type GymConnection = "connecting" | "live" | "reconnecting" | "polling" | "offline";

type Watcher = {
  onGym: (gym: Gym) => void;
  onConnection: (connection: GymConnection) => void;
};

// The generated client can't read a stream, but the contract still knows the path and the type of what arrives.
const streamUrl = "/api/demos/gym/stream" satisfies keyof paths;

/** The API sends its first picture at once. One that takes longer is stuck somewhere, e.g. in a proxy that collects. */
const firstPictureMs = 5_000;
/** The API sends the picture again after 25 quiet seconds. Longer silence: the connection is dead and nobody said so. */
const silenceMs = 40_000;
/** The browser connects again by itself after 3 to 5 seconds; this leaves it two tries. */
const reconnectMs = 10_000;
/** Without a stream: the pause before the next try. */
const pauseMs = 5_000;

export const readGym = () => askDemo(() => browserApi.GET("/api/demos/gym"));

/**
 * Follows the gym until the returned function is called: over the live stream and, whenever that isn't available, by
 * reading the gym every few seconds and trying the stream again in between.
 */
export function watchGym({ onGym, onConnection }: Watcher): () => void {
  let source: EventSource | undefined;
  let timer: ReturnType<typeof setTimeout> | undefined;
  let stopped = false;

  function giveUpAfter(ms: number) {
    clearTimeout(timer);
    timer = setTimeout(() => void readInstead(), ms);
  }

  function connect() {
    const stream = new EventSource(streamUrl);
    let live = false;
    source = stream;
    giveUpAfter(firstPictureMs);

    stream.onmessage = (event: MessageEvent<string>) => {
      live = true;
      giveUpAfter(silenceMs);
      onConnection("live");
      onGym(JSON.parse(event.data) as Gym);
    };
    stream.onerror = () => {
      // CLOSED: the browser won't try again (204: too many are watching; or an error answer). Otherwise it does.
      if (stream.readyState === EventSource.CLOSED) void readInstead();
      else if (live) {
        live = false;
        giveUpAfter(reconnectMs);
        onConnection("reconnecting");
      }
    };
  }

  async function readInstead() {
    source?.close();
    clearTimeout(timer);
    const answer = await readGym();
    if (stopped) return;

    if (answer.ok) onGym(answer.data);
    onConnection(answer.ok ? "polling" : "offline");
    timer = setTimeout(connect, pauseMs);
  }

  connect();
  return () => {
    stopped = true;
    source?.close();
    clearTimeout(timer);
  };
}
