import { unstable_rethrow } from 'next/navigation';
import type { z } from 'zod';
import { type ApiError, toApiError } from '@/shared/api';

export type ActionResult<T = void> =
  | { ok: true; data: T }
  | { ok: false; error: ApiError };

function toValidationError(error: z.ZodError): ApiError {
  const fieldErrors: NonNullable<ApiError['fieldErrors']> = {};
  for (const issue of error.issues) {
    const field = issue.path.join('.');
    fieldErrors[field] = [
      ...(fieldErrors[field] ?? []),
      { code: 'validation.invalid' },
    ];
  }
  return { code: 'common.validation', fieldErrors };
}

/**
 * Builds a Server Action: validates the input, runs the handler, never throws for expected errors.
 * The handler calls the API with `throwOnError: true`: a problem body thrown here becomes the `ApiError`.
 */
export function defineAction<S extends z.ZodType, T = void>(
  schema: S,
  handler: (input: z.output<S>) => Promise<T>,
) {
  return async (input: z.input<S>): Promise<ActionResult<T>> => {
    const parsed = schema.safeParse(input);
    if (!parsed.success) {
      return { ok: false, error: toValidationError(parsed.error) };
    }
    try {
      return { ok: true, data: await handler(parsed.data) };
    } catch (error) {
      // A redirect to login (expired session) must reach Next.
      unstable_rethrow(error);
      return { ok: false, error: toApiError(error) };
    }
  };
}
