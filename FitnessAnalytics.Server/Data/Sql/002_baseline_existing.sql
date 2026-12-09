BEGIN;

-- Use apenas em um banco inicializado antes da adoção das migrations do EF.
DO $$
DECLARE
    table_name text;
BEGIN
    FOREACH table_name IN ARRAY ARRAY[
        'users', 'user_identities', 'exercises', 'body_evaluations', 'diets', 'workouts',
        'meals', 'workout_exercises', 'workout_versions', 'meal_foods', 'meal_logs',
        'workout_sessions', 'workout_version_exercises', 'set_logs'
    ]
    LOOP
        IF to_regclass(format('public.%I', table_name)) IS NULL THEN
            RAISE EXCEPTION 'A tabela public.% está ausente do esquema existente.', table_name;
        END IF;
    END LOOP;
END $$;

CREATE TABLE IF NOT EXISTS public."__EFMigrationsHistory" (
    migration_id varchar(150) NOT NULL PRIMARY KEY,
    product_version varchar(32) NOT NULL
);

INSERT INTO public."__EFMigrationsHistory" (migration_id, product_version)
VALUES ('20261209164054_InitialFitnessSchema', '10.0.12')
ON CONFLICT (migration_id) DO NOTHING;

COMMIT;
