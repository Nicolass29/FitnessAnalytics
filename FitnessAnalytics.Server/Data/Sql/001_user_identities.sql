BEGIN;
CREATE TABLE IF NOT EXISTS public.user_identities (
    issuer text NOT NULL,
    subject text NOT NULL,
    user_id integer NOT NULL REFERENCES public.users(id) ON DELETE CASCADE,
    PRIMARY KEY (issuer, subject)
);
CREATE INDEX IF NOT EXISTS ix_user_identities_user_id ON public.user_identities(user_id);
COMMIT;
