# ADR-0044: A missing price is converted with the exchange rate of today

Date: 2026-12-30

Status: Accepted

Supersedes: "no conversion" (R-063 A) of [ADR-0003](ADR-0003-money-and-currencies.md). The rest of ADR-0003 stands.

Decided by: Karam

Risks: R-063

## Context

A user chooses a currency on the products screen. A product without a price in it showed "No price in USD" and could not be ordered. Karam asked
that its price is calculated in the chosen currency and shown.

## Options considered

- Where the rates come from: an external service that a job asks; rates that an administrator types; rates in the settings.
- What the converted price is for: only to be shown; also to be ordered.
- Which service: Frankfurter (no key, commercial use allowed); ExchangeRate-API (no key, asks for a link on the page); Open Exchange Rates (a key).

## Decision

- **An external service, asked by a job.** The rates are stored in the database. No request of a user waits for the service.
- **The service is [Frankfurter](https://frankfurter.dev/)**, API version 2. It needs no account and no key.
- **A converted price can be ordered.** The API calculates it again when the order is placed, and the order item keeps the price that was
  converted, its currency and the rate. A later change of the rates does not touch the order.
- **A price that the product has is never replaced** by a converted one.
- **Which price is converted:** the one in the default currency (USD), else the first one in the order of the list: EUR, SAR, AED.
- **The result is rounded to the nearest cent,** and half a cent goes up: 11.2549 is 11.25, and 11.255 is 11.26.
- **A price that the rounding would make 0.00 is 1 instead,** a whole unit of the currency (1.00 USD, not one cent), in the list and in the order. A price that somebody has set to zero
  stays zero.
- **A rate is used for one day** after the service gave it. After that the website says "No price in ..." again, and an order in that currency is refused.

## Consequences

- An order still has one currency. `Money` amounts of two currencies are still never added.
- `PriceConverter` in the Domain is the only place that converts. The list, the search, one product and a new order all use it.
- `ProductPriceDto` has `isConverted`, and the website writes it under the price. The administration sees only the prices that somebody has set.
- The table `ExchangeRates` has one row for each currency except the base, which is the default currency. The rates have 8 decimal places. A rate between
  two other currencies goes through the base. History is not kept: the order has what it needs.
- The adapter is in a new project, `Catalog.Infrastructure`, as with Payments and Identity (ADR-0020, ADR-0025). Only currency codes leave our server.
- The host needs a way to `https://api.frankfurter.dev`. Without it everything works, except the converted prices after one day.
- **The price can change between the list and the order,** when the job stores a new rate in between. **The website tells the customer that
  the price is different, after the order is placed** (Karam, 2026-12-30), not before it with a confirmation. The order already has the new price, and a
  customer cannot cancel an order by hand. The website compares the price that it showed with the one in the answer, so the API does not change.
  Built with the screen that creates an order (Milestone 7).
- A price of 0.01 SAR is 1.00 USD, but 0.02 SAR is 0.01 USD: the cheapest product costs more than the next one. It only happens with prices below about two cents.
- **Nobody compares a new rate with the old one.** A wrong rate of the service is a wrong price until its next answer. Only a rate that is not above
  zero, or above one billion, is left out.
- "One day" counts from the answer of the service, not from the date inside it. A service that answers with old rates is not noticed.
- Chosen while building, for the review of Karam: the job `update-exchange-rates` runs every hour and also when a host starts; a price that would be larger
  than an amount can be counts as no price.
- All settings are in the section `ExchangeRates`.
- Tests: the converter without a database; the list, the search, the order, the limit of one day and the update on a real SQL Server; the adapter with copies
  of real answers. No test calls the real service.

## Revisit when

The service stops or changes its terms, a customer complains about a price that changed, or a currency with three decimal places is added.
