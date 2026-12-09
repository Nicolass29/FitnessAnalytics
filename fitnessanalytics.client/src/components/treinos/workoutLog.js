export const strengthFields = [
    { name: 'weightKg', label: 'Carga (kg)', limit: 9999.99 },
    { name: 'reps', label: 'Repetições', positiveInteger: true },
];

export const cardioFields = [
    { name: 'durationSeconds', label: 'Duração (s)', positiveInteger: true },
    { name: 'distanceKm', label: 'Distância (km)', optional: true },
    { name: 'averageSpeedKmh', label: 'Velocidade média (km/h)', optional: true },
    { name: 'inclinePercent', label: 'Inclinação (%)', optional: true },
];

export function isCardio(exercise) {
    return exercise.type?.toLowerCase() === 'cardio';
}

export function initialLogs(exercises, savedSets) {
    return Object.fromEntries(exercises.map((exercise) => {
        const cardio = isCardio(exercise);
        const fields = cardio ? cardioFields : strengthFields;
        const rows = Array.from({ length: cardio ? 1 : Math.max(1, exercise.targetSets) }, () => ({ done: false }));
        for (const set of savedSets.filter((entry) => entry.exerciseId === exercise.exerciseId)) {
            if (cardio !== (set.setNumber == null)) continue;
            const row = { done: true };
            for (const { name } of fields) {
                if (set[name] != null) row[name] = String(set[name]);
            }
            const index = cardio ? 0 : set.setNumber - 1;
            rows[Math.min(index, rows.length)] = row;
        }
        return [exercise.id, rows];
    }));
}

export function readActivity(exercise, row, index) {
    const cardio = isCardio(exercise);
    const data = { exerciseId: exercise.exerciseId };

    for (const field of cardio ? cardioFields : strengthFields) {
        const raw = row[field.name]?.trim() ?? '';
        if (!raw && field.optional) continue;

        const value = Number(raw.replace(',', '.'));
        const numberPattern = field.positiveInteger ? /^\d+$/ : /^(?:\d+(?:[.,]\d+)?|[.,]\d+)$/;
        const validRange = field.positiveInteger
            ? value > 0 && value <= 2147483647
            : Number.isFinite(value) && value <= (field.limit ?? Infinity);
        if (!numberPattern.test(raw) || !validRange) {
            throw new Error(`Informe um valor válido para ${field.label.toLowerCase()}.`);
        }
        if (field.name === 'weightKg' && (raw.split(/[,.]/)[1]?.length ?? 0) > 2) {
            throw new Error('Informe uma carga com até duas casas decimais.');
        }

        data[field.name] = value;
    }

    if (!cardio) data.setNumber = index + 1;
    return data;
}
