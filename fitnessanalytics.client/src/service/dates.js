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

const shortDate = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' });
const utcDay = date => new Date(date + 'T00:00:00Z');

export const shortDayLabel = date => shortDate.format(utcDay(date));
export const shortWeekday = date => weekday.format(utcDay(date)).replace(/\.$/, '');

export function calendarWeek(now = new Date()) {
    const today = workoutDateFormat.format(now);
    const start = utcDay(today);
    start.setUTCDate(start.getUTCDate() - (start.getUTCDay() + 6) % 7);
    const days = Array.from({ length: 7 }, (_, index) => {
        const day = new Date(start);
        day.setUTCDate(day.getUTCDate() + index);
        const date = day.toISOString().slice(0, 10);
        return { date, label: shortDayLabel(date), weekday: shortWeekday(date), isToday: date === today, isFuture: date > today };
    });
    return { today, days };
}
