# Load Test Report: Authenticated Read API Ramp

## Test case

**ID:** LT-READ-002  
**Purpose:** Measure the subscription-free deployment under increasing concurrent authenticated reads across common API areas.  
**Environment:** `http://superbill.flyasp.net` (test deployment)  
**Execution date:** 2026-12-18

### Preconditions and setup

1. Fetch `/swagger/v1/swagger.json`; stop if subscription routes are present.
2. Register one unique synthetic account and log in to obtain a bearer token.
3. Keep the token and credentials only in process memory; do not record either in this report.
4. Use the synthetic account for every authenticated request.

### Read-only request set

- `GET /api/categories`
- `GET /api/products`
- `GET /api/dashboard`
- `GET /api/invoices`
- `GET /api/invoices/summary`
- `GET /api/customer-credit-invoices`
- `GET /api/stock/movements`
- `GET /api/reports/sales`
- `GET /api/favourites`

No invoice, product, category, stock, payment, or customer-credit write endpoints are part of this test.

### Load stages and stop rules

Run five concurrent request waves at each stage, with the read-only routes distributed across each wave:

| Stage | Concurrent requests per wave | Planned requests |
|---|---:|---:|
| 1 | 1 | 5 |
| 2 | 5 | 25 |
| 3 | 10 | 50 |
| 4 | 20 | 100 |
| 5 | 40 | 200 |
| 6 | 75 | 375 |

Stop the ramp if a stage returns a server error, repeated timeout, HTTP 429, or HTTP 503, or if the host becomes unavailable. Record statuses and request timing for each stage. This is a burst ramp, not a sustained 1,000-user test.

## Results

**Status:** Completed. Registration and login succeeded, and the deployed Swagger contained no subscription routes.

| Concurrency | Requests | HTTP 2xx | HTTP 4xx | HTTP 5xx / timeout | Median batch time | Max batch time | Throughput |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 5 | 5 | 0 | 0 | 268 ms | 420 ms | 3.45 req/s |
| 5 | 25 | 25 | 0 | 0 | 259 ms | 3,969 ms | 4.97 req/s |
| 10 | 50 | 50 | 0 | 0 | 232 ms | 617 ms | 31.06 req/s |
| 20 | 100 | 100 | 0 | 0 | 424 ms | 1,526 ms | 27.91 req/s |
| 40 | 200 | 200 | 0 | 0 | 225 ms | 523 ms | 139.28 req/s |
| 75 | 375 | 375 | 0 | 0 | 292 ms | 543 ms | 223.48 req/s |

Each stage used five waves. All nine read-only routes returned HTTP 200 across the test. Registration and login returned HTTP 200. The 5-concurrent stage had one slow wave at 3,969 ms; the 20-concurrent stage peaked at 1,526 ms. Throughput varied between stages, so the results should be treated as a short burst test rather than a stable capacity curve.

**Data impact:** One additional synthetic account and authentication session were created for this run. No business data was created or modified. No application code was changed.

### Resource readings

**Source:** User-provided MonsterASP Resource screenshots, period shown 2026-12-17 to 2026-12-18.

| MonsterASP metric | Observed |
|---|---:|
| Website RAM limit | 256 MB |
| Peak RAM | 173 MB (68% of limit) |
| CPU time, displayed period | 0.5 min |
| Disk read + write, displayed period | 43 MB |
| GET requests, displayed period | 784 |
| POST requests, displayed period | 155 |
| HTTP 404 errors | 0 |
| AppPool restarts | 2 |
| AppPool recycles | 0 |
| Crashes since the displayed worker start | 3 |

The portal aggregates these values over days, so they cannot be matched to individual load-test waves. The 155 POSTs include 151 earlier rejected-login probe requests and the four registration/login setup requests from the documented test runs.

**Log review from screenshots:** MonsterASP showed 0 resource-limit events and 0 application errors. Event entries attribute the 18 Dec 15:17 AppPool restarts to File Manager actions, including a manual restart and extraction of `loadTestingCode.zip` that placed `app_offline.htm`; the 17 Dec restart was also tied to a File Manager restart action. A separate 17 Dec worker shutdown was due to the configured 30-minute inactivity timeout. These entries do not show a crash caused by the load test. Today’s access log showed 778 requests, 0 4xx, 0 5xx, and 2 client IPs; the visible API GET entries returned 200 in 184–405 ms.

The resource chart is aggregated by day, so it cannot correlate exact memory or CPU use with individual waves. No database-specific metrics were visible in the screenshots.

### Final assessment

**Outcome:** The API completed all tested read-only requests through 75 concurrent requests per wave with no HTTP errors or timeouts. MonsterASP logs show no resource-limit event or application error, and the displayed restarts were associated with manual File Manager actions. Peak RAM was 68% of the plan limit. This does not establish capacity for 1,000 concurrent users; the next data-backed test should start at lower concurrency and be checked against updated resource readings.
