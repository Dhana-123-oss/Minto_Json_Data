export function date(value: unknown) {
  return value ? new Date(String(value)).toLocaleString() : '—';
}
