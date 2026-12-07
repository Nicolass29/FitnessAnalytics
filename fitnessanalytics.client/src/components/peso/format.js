const numberFormat = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 });

export function formatMeasurement(value, unit) {
    if (value == null) return '—';
    const formatted = numberFormat.format(value);
    return unit === '%' ? `${formatted}%` : [formatted, unit].filter(Boolean).join(' ');
}

export function formatEvaluationDate(date) {
    return date ? date.split('-').reverse().join('/') : '—';
}
