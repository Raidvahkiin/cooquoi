import type { MarketResolveProducts } from '@cooquoi/api-client';
import { HttpResponse, http } from 'msw';
import { API_BASE_URL } from '../../fixtures/household';
import { productHistoryFixture, resolvedLine } from '../../fixtures/market';

export const marketHandlers = [
  // `\\:` escapes the colon, which MSW would read as a path parameter.
  http.post(`${API_BASE_URL}/v1/products\\:resolve`, async ({ request }) => {
    const body = (await request.json()) as MarketResolveProducts;
    return HttpResponse.json({
      lines: body.lines.map((l) => resolvedLine(l.text)),
    });
  }),
  http.get(`${API_BASE_URL}/v1/products/history`, () =>
    HttpResponse.json({
      items: productHistoryFixture,
      page: 1,
      pageSize: 20,
      totalCount: productHistoryFixture.length,
    }),
  ),
];
