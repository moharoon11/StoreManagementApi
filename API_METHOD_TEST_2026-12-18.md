# API Method Coverage Test

## Test case

**ID:** API-METHODS-004  
**Purpose:** Exercise the deployed API’s authenticated GET, POST, PUT, DELETE, and PATCH operations using only a synthetic test account.  
**Environment:** `http://superbill.flyasp.net`  
**Execution date:** 2026-12-18

### Safety and setup

- Confirm the deployed OpenAPI document has no `/api/subscription` paths.
- Register and log in as a uniquely named test user; keep its password and tokens out of this report.
- Prefix created categories and products with a unique `LT-` test marker.
- Create data through the API under this account only; do not use customer accounts.
- Do not invoke valid image upload or bill extraction payloads because those call Cloudinary or Gemini. Exercise their missing-file validation paths only.
- Use a mismatched account/email for forgot-password so no real email can be queued.

### Planned cases

| Case | Method / route group | Operation |
|---|---|---|
| A01 | POST `/api/auth/register`, `/login`, `/refresh`, `/logout` | Create test account, authenticate, rotate and revoke refresh token |
| A02 | POST password-reset routes | Generic forgot-password response and invalid OTP/reset-token handling |
| A03 | GET/POST/PUT/DELETE `/api/categories` | List, create, read, update, and delete a test category |
| A04 | GET/POST/PUT/PATCH/DELETE `/api/products` | Create/read/update stock/delete test products |
| A05 | GET/POST/DELETE `/api/favourites` | Add and remove a test product favourite |
| A06 | POST `/api/billing/checkout`, `/manual-checkout` | Create synthetic product and manual sales |
| A07 | GET/PUT/DELETE `/api/invoices` | Read, update, and delete a synthetic invoice; request its PDF |
| A08 | GET/POST/PUT `/api/customer-credit-invoices` | Create credit records, add a transaction, record and settle payments |
| A09 | GET/POST `/api/stock` | Read stock movements and adjust stock |
| A10 | GET/POST/PUT `/api/store/profile` | Read, create, and update test store profile |
| A11 | POST `/api/inventory/process-bill` | Process one synthetic confirmed bill into test inventory |
| A12 | POST upload/extract endpoints | Missing-file validation only; no external upload or AI request |
| A13 | GET dashboard, reports, lists, and detail endpoints | Confirm test data is returned for the test account |

### Data plan

Create 5 categories, 50 products with opening stock, 5 product checkout invoices, 1 manual invoice, and 2 customer-credit records. Delete only the disposable category, product, favourite, and manual invoice used for delete cases. Other rows remain under the synthetic test user and are documented by prefix/count.

### Results

**Status:** Pending execution.

Record each case’s status code and pass/fail result below. Record any external-service validation-only cases separately from fully exercised cases.

| Case | Result / status | Notes |
|---|---|---|
| A01–A13 | — | — |

## Conclusion

Pending execution. This functional method coverage is separate from the concurrent read load stages in `LOAD_TEST_2026-12-18_READ_ONLY_RAMP.md`.
