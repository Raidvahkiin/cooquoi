import { HttpResponse, http } from 'msw';
import { API_BASE_URL } from '../../fixtures/household';

const PANTRY_ID = '0198f0a0-0000-7000-8000-0000000000c1';

export const foodventoryHandlers = [
  http.get(`${API_BASE_URL}/v1/pantries`, () =>
    HttpResponse.json({
      pantries: [{ id: PANTRY_ID, name: 'Fridge', itemCount: 0, version: 1 }],
      toPutAwayCount: 1,
    }),
  ),
  http.get(`${API_BASE_URL}/v1/stock-items`, () =>
    HttpResponse.json({
      items: [
        {
          id: '0198f0a0-0000-7000-8000-0000000000d1',
          ingredientId: '0198f0a0-0000-7000-8000-0000000000e1',
          ingredientName: 'Milk',
          entered: { amount: 1, unit: 'l' },
          remaining: { amount: 1, unit: 'l' },
          expiryKind: 'printed',
          expiryMissing: true,
          expiryUnusual: false,
          ingredientRetired: false,
          addedOn: '2026-12-18',
          suggestedPantryId: PANTRY_ID,
          stockVersion: 1,
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
    }),
  ),
];
