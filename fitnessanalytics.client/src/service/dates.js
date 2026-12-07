export function toLocalDate(date = new Date()) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

const workoutDateFormat = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Sao_Paulo',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
});

export function workoutDates(days, now = new Date()) {
    const today = new Date(`${workoutDateFormat.format(now)}T00:00:00Z`);
    return Array.from({ length: days }, (_, index) => {
        const day = new Date(today);
        day.setUTCDate(today.getUTCDate() - days + 1 + index);
        return day;
    });
}
