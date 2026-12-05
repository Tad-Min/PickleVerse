-- The old and new OTP formats use different signing inputs. Keep the legacy
-- records for reference, but require a newly issued code after this upgrade.
DO $email_otp$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'verificationemail' AND column_name = 'purpose'
    ) THEN
        -- Some databases were created directly from the newer installation script.
        RETURN;
    END IF;

    ALTER TABLE public.users ADD COLUMN IF NOT EXISTS isverified BOOLEAN NOT NULL DEFAULT FALSE;
    LOCK TABLE public.verificationemail IN ACCESS EXCLUSIVE MODE;
    UPDATE public.users AS account
    SET isverified = TRUE
    FROM (
        SELECT DISTINCT ON (userid) userid, email, isverified
        FROM public.verificationemail
        ORDER BY userid, createdat DESC, verificationemailid DESC
    ) AS latest
    WHERE account.userid = latest.userid AND account.email = latest.email AND latest.isverified;

    ALTER TABLE public.verificationemail RENAME TO verificationemail_legacy;
    CREATE TABLE public.verificationemail (
        userid UUID NOT NULL REFERENCES public.users(userid) ON DELETE CASCADE,
        purpose VARCHAR(16) NOT NULL CHECK (purpose IN ('VERIFY_EMAIL', 'RESET_PASSWORD')),
        challengeid UUID NOT NULL,
        tokenhash VARCHAR(64) NOT NULL,
        createdat TIMESTAMPTZ NOT NULL,
        expiresat TIMESTAMPTZ NOT NULL,
        failedattempts INT NOT NULL DEFAULT 0 CHECK (failedattempts >= 0),
        consumed BOOLEAN NOT NULL DEFAULT FALSE,
        PRIMARY KEY (userid, purpose)
    );
END;
$email_otp$;
