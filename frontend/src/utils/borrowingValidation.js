export const MAX_DURATION = 2147483647;

export function validateDuration(value) {
  if (value.trim() === "") {
    return "Please enter a borrowing duration.";
  }

  const days = Number(value);

  if (!Number.isInteger(days) || days < 1) {
    return "Please enter a positive whole number of days.";
  }

  if (days > MAX_DURATION) {
    return "The borrowing duration is too large.";
  }

  return "";
}
