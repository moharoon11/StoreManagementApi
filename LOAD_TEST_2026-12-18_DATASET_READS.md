# Load Test Report: Synthetic Catalog and Sales Data

## Test case

**ID:** LT-DATA-003  
**Purpose:** Measure common authenticated reads when the test account has catalog, stock, and invoice rows rather than empty lists.  
**Environment:** `http://superbill.flyasp.net` (test deployment)  
**Execution date:** 2026-12-18

### Preconditions

- Confirm the deployed Swagger has no `/api/subscription` routes.
- Register a new synthetic account and use its bearer token for all requests.
- Keep all created records scoped to that test account; do not use client accounts.
- MonsterASP screenshots showed a 256 MB RAM limit, 173 MB peak, no resource-limit events, and no application errors. The displayed AppPool restarts were tied to File Manager actions.

### Synthetic data setup

Create through authenticated API endpoints:

- 5 uniquely prefixed categories.
- 50 uniquely prefixed products, 10 per category, with initial stock.
- 5 paid test invoices through the normal product checkout endpoint, using test customer details and existing synthetic products.

Keep the unique prefix and item counts in this report so test rows are identifiable. Do not record account passwords or bearer tokens. These rows remain in the test account after the run unless a separate cleanup is documented.

### Read workload

Rotate authenticated GET requests across:

- `/api/categories`
- `/api/products?pageNumber=1&pageSize=100`
- `/api/dashboard`
- `/api/invoices?pageNumber=1&pageSize=20`
- `/api/invoices/summary`
- `/api/customer-credit-invoices`
- `/api/stock/movements?limit=200`
- `/api/reports/sales`
- `/api/favourites`

Run five waves at each concurrency level: 1, 5, 10, and 20. Stop on transport errors, timeouts, HTTP 429, HTTP 5xx, or any repeated non-2xx response. Record stage timings and outcomes.

## Execution results

**Status:** Pending.

| Concurrency | Requests | HTTP 2xx | HTTP 4xx | HTTP 5xx / timeout | Median batch time | Max batch time | Throughput |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 5 | — | — | — | — | — | — |
| 5 | 25 | — | — | — | — | — | — |
| 10 | 50 | — | — | — | — | — | — |
| 20 | 100 | — | — | — | — | — | — |

### Host resources and data impact

Record updated MonsterASP resource readings after the run. Synthetic account and data counts: pending.

### Final assessment

Pending execution and updated resource readings. This test covers a small synthetic dataset and does not establish capacity for 1,000 users.
