import "@typespec/http";

using Http;

namespace Cooquoi.Common;

/** Stable error codes shared by every context (ADR 0014 §9). */
union CommonErrorCode {
  validation: "common.validation",
  invalidSort: "common.invalidSort",
  notFound: "common.notFound",
  unauthorized: "common.unauthorized",
  forbidden: "common.forbidden",
  concurrencyConflict: "common.concurrencyConflict",
  versionMismatch: "common.versionMismatch",
  ifMatchRequired: "common.ifMatchRequired",
  idempotencyKeyRequired: "common.idempotencyKeyRequired",
  idempotencyKeyReused: "common.idempotencyKeyReused",
  requestInProgress: "common.requestInProgress",
  requestAlreadyProcessed: "common.requestAlreadyProcessed",
  alreadyExists: "common.alreadyExists",
  unexpected: "common.unexpected",
}

/** Stable codes of field errors (`errors[].code`), shared by every validator. */
union ValidationCode {
  required: "validation.required",
  maxLength: "validation.maxLength",
  minLength: "validation.minLength",
  min: "validation.min",
  max: "validation.max",
  range: "validation.range",
  pattern: "validation.pattern",
  invalid: "validation.invalid",
  oneOf: "validation.oneOf",
}

/** One field error of a validation problem, translatable by code. */
model FieldError {
  /** JSON path of the field in the request, e.g. `names[1].primary`. */
  field: string;

  /** Stable code clients translate. */
  code: ValidationCode;

  /** Values for the translated message, e.g. `{ "max": 100 }`. */
  params?: Record<unknown>;
}

/** Standard category of a problem, one per HTTP status (ADR 0021: the one SCREAMING_CASE value, for logs). */
union ProblemKind {
  validation: "ERR_VALIDATION",
  unauthorized: "ERR_UNAUTHORIZED",
  forbidden: "ERR_FORBIDDEN",
  notFound: "ERR_NOT_FOUND",
  conflict: "ERR_CONFLICT",
  preconditionFailed: "ERR_PRECONDITION_FAILED",
  businessRule: "ERR_BUSINESS_RULE",
  preconditionRequired: "ERR_PRECONDITION_REQUIRED",
  unexpected: "ERR_UNEXPECTED",
}

/** RFC 9457 problem details with Cooquoi extensions (ADR 0014 §10). */
@error
model ProblemDetails {
  type: url;
  title: string;
  status: int32;
  detail?: string;
  instance?: string;

  /** Standard category of the problem, one per status (`ERR_*`, easy to spot in logs). */
  kind: ProblemKind;

  /** Stable machine code clients translate (`<context>.<error>`). */
  code: string;

  /** Values for the translated message. */
  params?: Record<unknown>;

  /** Field errors, present on validation problems. */
  errors?: FieldError[];

  /** W3C trace id, to correlate with logs. */
  traceId?: string;
}

/** A problem response with its status code, served as `application/problem+json`. */
@error
model Problem<TStatus extends int32> {
  @statusCode _: TStatus;
  @header contentType: "application/problem+json";
  @body body: ProblemDetails;
}

/** 400 — invalid request: field errors, bad sort, missing `Idempotency-Key`. */
model BadRequestProblem is Problem<400>;

/** 401 — missing or invalid access token. */
model UnauthorizedProblem is Problem<401>;

/** 403 — the caller may not do this. */
model ForbiddenProblem is Problem<403>;

/** 404 — the resource does not exist or is not visible to the caller. */
model NotFoundProblem is Problem<404>;

/** 409 — conflicting state: duplicate, lost concurrency race, request still running or already processed. */
model ConflictProblem is Problem<409>;

/** 412 — `If-Match` does not match the current version. */
model PreconditionFailedProblem is Problem<412>;

/** 422 — a business rule rejects the request, or the `Idempotency-Key` was reused. */
model UnprocessableProblem is Problem<422>;

/** 428 — `If-Match` is required. */
model PreconditionRequiredProblem is Problem<428>;
