-- Execute com psql em uma restauração isolada. Informe conta_id e conta_criada_em.
-- A ordem de remoção acompanha AccountDataService.DeleteAsync da v2.
\set ON_ERROR_STOP on
BEGIN;

CREATE TEMP TABLE exclusao_alvo ON COMMIT DROP AS
SELECT id, created_at = :'conta_criada_em'::timestamptz AS identidade_confirmada
FROM public.users
WHERE id = :'conta_id'::integer
FOR UPDATE;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM exclusao_alvo WHERE identidade_confirmada IS DISTINCT FROM true) THEN
        RAISE EXCEPTION 'A data de criação da conta restaurada diverge do registro de exclusões.';
    END IF;
END $$;

CREATE TEMP TABLE exclusao_exercicios_legados ON COMMIT DROP AS
SELECT e.exercise_id FROM public.workout_exercises e
JOIN public.workouts w ON w.id = e.workout_id
JOIN exclusao_alvo a ON a.id = w.user_id
UNION
SELECT e.exercise_id FROM public.workout_version_exercises e
JOIN public.workout_versions v ON v.id = e.workout_version_id
JOIN public.workouts w ON w.id = v.workout_id
JOIN exclusao_alvo a ON a.id = w.user_id
UNION
SELECT e.exercise_id FROM public.set_logs e
JOIN public.workout_sessions s ON s.id = e.session_id
JOIN exclusao_alvo a ON a.id = s.user_id;

DELETE FROM public.workout_sessions WHERE user_id IN (SELECT id FROM exclusao_alvo);
DELETE FROM public.workouts WHERE user_id IN (SELECT id FROM exclusao_alvo);
DELETE FROM public.exercises e
WHERE e.owner_id IN (SELECT id FROM exclusao_alvo)
   OR (e.owner_id IS NULL
       AND e.id IN (SELECT exercise_id FROM exclusao_exercicios_legados)
       AND NOT EXISTS (SELECT 1 FROM public.workout_exercises w WHERE w.exercise_id = e.id)
       AND NOT EXISTS (SELECT 1 FROM public.workout_version_exercises w WHERE w.exercise_id = e.id)
       AND NOT EXISTS (SELECT 1 FROM public.set_logs s WHERE s.exercise_id = e.id));
DELETE FROM public.users WHERE id IN (SELECT id FROM exclusao_alvo);

COMMIT;
