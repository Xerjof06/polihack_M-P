export function formatEurAmount(amount: number): string {
  if (!Number.isFinite(amount)) {
    return '0';
  }

  const rounded = Math.round(amount);
  const sign = rounded < 0 ? '-' : '';
  const digits = String(Math.abs(rounded));

  return `${sign}${digits.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}`;
}
