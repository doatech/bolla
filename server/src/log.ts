let errors = 0;

// Of the running service, since its start.
export const errorCount = () => errors;

export function logError(error: unknown) {
  errors++;
  console.error(error);
}
