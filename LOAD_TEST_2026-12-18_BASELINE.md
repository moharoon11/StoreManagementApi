# Load Test Report: Baseline

## Test case

**ID:** LT-BASE-001  
**Purpose:** Confirm the deployed API accepts a newly registered user without a subscription and can serve an authenticated, read-only database endpoint.  
**Environment:** `http://superbill.flyasp.net` (test deployment)  
**Execution date:** 2026-12-18

### Preconditions

- The subscription-free API branch is deployed to the test host.
- A unique synthetic user can be registered on that host.
- Requests use the test host only; no production client credentials are used.

### Procedure

1. Fetch `/swagger/v1/swagger.json` and verify `/api/subscription` routes are absent.
2. Register a unique synthetic account through `POST /api/auth/register`.
3. Log in through `POST /api/auth/login` and use the returned bearer token.
4. Send 10 sequential `GET /api/categories` requests with that token.
5. Record response statuses and elapsed request times. Do not record the generated password or token.

### Pass criteria

- Swagger contains no subscription routes.
- Registration and login both return HTTP 200.
- All 10 authenticated category requests return HTTP 200.

## Execution results

| Check | Result |
|---|---:|
| Subscription routes in deployed Swagger | Absent |
| Test account registration | HTTP 200 |
| Test account login | HTTP 200; bearer token received |
| Authenticated category reads | 10/10 HTTP 200 |
| Request concurrency | 1 sequential client |
| Average latency | 312.5 ms |
| Median latency | 316 ms |
| Minimum / maximum latency | 217 ms / 383 ms |
| Observed throughput | 3.20 requests/second |

**Outcome:** Pass for the single-client baseline.

**Data impact:** A synthetic test account and authentication session were created. The test did not create or modify product, category, invoice, stock, or payment data.

**Limits:** This baseline does not establish multi-user capacity. Host CPU and memory readings were not captured during this run, so these measurements alone should not be used to estimate capacity for 1,000 users.

## Next test

Use the MonsterASP resource usage view during the next, higher-concurrency stage. Record the screenshot readings, start and end times, request count, status codes, latency, throughput, and any host errors in a separate report before continuing to a larger stage.
