import { useLocale, useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/Button";
import { type CinemaSeat, seatKey, totalPrice } from "@/lib/demos/cinema";
import { formatNumber } from "@/lib/format/number";

type SeatCartProps = {
  /** The seats this visitor holds. */
  seats: readonly CinemaSeat[];
  secondsLeft: number | null;
  buying: boolean;
  disabled: boolean;
  onBuy: () => void;
};

/** The held seats, their total and the way to buy them. The total is for the eye; the API adds up its own. */
export function SeatCart({ seats, secondsLeft, buying, disabled, onBuy }: SeatCartProps) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema");
  const price = (amount: number) => t("price", { amount: formatNumber(amount, locale) });

  return (
    <section aria-labelledby="cinema-cart" className="flex flex-col gap-3">
      <h3 id="cinema-cart" className="font-bold text-text">
        {t("cart.title")}
      </h3>
      {seats.length === 0 ? (
        <p className="text-sm text-muted">{t("cart.empty")}</p>
      ) : (
        <>
          <ul role="list" className="flex flex-col gap-1 text-sm">
            {seats.map((seat) => (
              <li key={seatKey(seat)} className="flex justify-between gap-4">
                <span>
                  {t("seat", {
                    row: formatNumber(seat.row, locale),
                    number: formatNumber(seat.number, locale),
                  })}
                </span>
                <span className="text-muted">{price(seat.price)}</span>
              </li>
            ))}
          </ul>
          <p className="flex justify-between gap-4 border-t border-border pt-3 font-bold">
            <span>{t("cart.total")}</span>
            <span data-testid="cinema-total">{price(totalPrice(seats))}</span>
          </p>
          {secondsLeft !== null && <HoldCountdown key={secondsLeft} seconds={secondsLeft} />}
          <Button onClick={onBuy} disabled={disabled}>
            {buying ? t("cart.buying") : t("cart.buy")}
          </Button>
        </>
      )}
    </section>
  );
}

/** Counts down between two answers of the API; each answer brings a new number (the `key` above) and corrects it. */
function HoldCountdown({ seconds }: { seconds: number }) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema.cart");
  const [left, setLeft] = useState(seconds);

  useEffect(() => {
    const timer = setInterval(() => setLeft((value) => Math.max(value - 1, 0)), 1000);
    return () => clearInterval(timer);
  }, []);

  const time = `${formatNumber(Math.floor(left / 60), locale)}:${formatNumber(left % 60, locale, { minimumIntegerDigits: 2 })}`;
  // Not a live region: a screen reader would read a number every second.
  return <p className="text-xs text-muted">{t("holdLeft", { time })}</p>;
}
