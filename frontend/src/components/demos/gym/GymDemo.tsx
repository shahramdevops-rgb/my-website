"use client";

import { useLocale, useTranslations } from "next-intl";
import { type ChangeEvent, useState } from "react";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { FormField } from "@/components/ui/FormField";
import {
  type GymLocker,
  type GymMovement,
  memberName,
  membersOutside,
  momentOf,
} from "@/lib/demos/gym";
import { demoSectionId } from "@/lib/demos/live-demos";
import type { GymConnection } from "@/lib/demos/watch-gym";
import { formatNumber } from "@/lib/format/number";
import { cn } from "@/lib/ui/cn";
import { CodeExcerpts } from "../CodeExcerpts";
import { CapacityChart } from "./CapacityChart";
import { codeExcerpts } from "./code-excerpt";
import { LockerGrid } from "./LockerGrid";
import { MovementList, MovementNews } from "./MovementList";
import { useGym } from "./useGym";

/**
 * The gym demo (P6-T12, ADR-027): one front desk for everybody on this page, kept up to date by the API itself. Like the
 * cinema, the server renders it empty at its full size and the browser fills it.
 */
export function GymDemo() {
  const locale = useLocale();
  const t = useTranslations("demos.gym");
  const failures = useTranslations("demos.failures");
  const { gym, connection, pending, notice, resetting, checkIn, checkOut, reset } = useGym();
  const [chosen, setChosen] = useState<number | null>(null);

  const outside = gym
    ? membersOutside(
        gym,
        pending.flatMap(({ member }) => member ?? []),
      )
    : [];
  // The chosen one, until they are inside, whoever let them in; then the next one is at the desk.
  const atDesk = outside.find(({ number }) => number === chosen) ?? outside[0];
  const lockers = gym?.lockers ?? [];
  const inside = lockers.filter(({ visit }) => visit !== null).length;
  const movements = gym?.movements ?? [];
  const newest = movements.at(-1);

  function pick({ number, visit }: GymLocker) {
    if (visit) checkOut(number, visit.id);
    else if (atDesk) checkIn(atDesk.number, number);
  }

  const headline = ({ kind, memberNumber }: GymMovement) =>
    t(`movements.${kind}`, {
      name: memberName(
        gym?.members.find(({ number }) => number === memberNumber),
        locale,
      ),
    });
  const describe = (movement: GymMovement) =>
    `${headline(movement)} · ${t("movements.details", {
      locker: formatNumber(movement.lockerNumber, locale),
      inside: formatNumber(movement.inside, locale),
    })}`;

  return (
    <div className="flex flex-col gap-10">
      <div>
        <div className="mb-6 flex flex-wrap items-center justify-between gap-x-6 gap-y-1 text-sm">
          <ConnectionState connection={connection} />
          {/* The best way to see that it is live. */}
          <a
            href={`#${demoSectionId}`}
            target="_blank"
            rel="noopener"
            className="text-accent underline-offset-4 hover:underline"
          >
            {t("secondTab")}
          </a>
        </div>
        {!gym && connection === "offline" && (
          <Alert variant="danger" className="mb-6">
            {t("unreachable")}
          </Alert>
        )}

        <div className="grid gap-6 xl:grid-cols-[15rem_minmax(0,1fr)]">
          <FormField
            name="member"
            label={t("member")}
            hint={t("hint")}
            options={outside.map((member) => ({
              value: String(member.number),
              label: memberName(member, locale),
            }))}
            value={atDesk ? String(atDesk.number) : ""}
            onChange={(event: ChangeEvent<HTMLSelectElement>) =>
              setChosen(Number(event.target.value))
            }
            disabled={!gym}
          />
          <div className="flex flex-col gap-4">
            <LockerGrid
              gym={gym}
              pending={pending}
              canCheckIn={atDesk !== undefined}
              disabled={resetting}
              onPick={pick}
            />
            <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-1 text-sm text-muted">
              <p data-testid="gym-summary">
                {!gym
                  ? t("loading")
                  : inside === lockers.length
                    ? t("full")
                    : t("summary", {
                        free: formatNumber(lockers.length - inside, locale),
                        inside: formatNumber(inside, locale),
                      })}
              </p>
              <Button variant="link" onClick={() => void reset()} disabled={!gym || resetting}>
                {t("reset")}
              </Button>
            </div>
            {notice?.kind === "failure" && (
              <Alert variant="danger">{failures(notice.failure)}</Alert>
            )}
            {notice?.kind === "reset" && <Alert variant="success">{t("resetDone")}</Alert>}
          </div>
        </div>
      </div>

      {newest && <MovementNews newest={newest} describe={describe} />}
      <div className="grid gap-8 border-t border-border pt-6 lg:grid-cols-[minmax(0,1fr)_17rem]">
        <CapacityChart movements={movements} capacity={lockers.length} describe={describe} />
        <MovementList
          movements={movements}
          now={gym ? momentOf(gym) : new Date(0)}
          headline={headline}
        />
      </div>

      <section aria-labelledby="gym-live" className="border-t border-border pt-6">
        <h3 id="gym-live" className="text-xl font-bold text-text">
          {t("live.title")}
        </h3>
        <p className="mt-2 max-w-2xl text-muted">{t("live.push")}</p>
        <p className="mt-2 max-w-2xl text-muted">{t("live.guard")}</p>
        <CodeExcerpts excerpts={codeExcerpts} />
      </section>
    </div>
  );
}

function ConnectionState({ connection }: { connection: GymConnection }) {
  const t = useTranslations("demos.gym.connection");

  return (
    <p data-testid="gym-connection" className="flex items-center gap-2 text-muted">
      <span
        aria-hidden="true"
        className={cn(
          "size-2 shrink-0 rounded-full",
          connection === "live" ? "bg-success" : "border border-muted",
        )}
      />
      {t(connection)}
    </p>
  );
}
