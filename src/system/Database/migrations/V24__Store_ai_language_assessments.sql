ALTER TABLE application_language_assessments
    ADD COLUMN confidence double precision NOT NULL DEFAULT 0 CHECK (confidence BETWEEN 0 AND 1),
    ADD COLUMN evidence text NULL;

WITH pending AS (
    UPDATE applications AS application SET status = 'AwaitingComparison'
    WHERE application.status = 'Ready'
        AND EXISTS (SELECT 1 FROM posting_language_requirements requirement
                    WHERE requirement.posting_id = application.posting_id)
    RETURNING application.id AS application_id, application.posting_id
), messages AS (
    SELECT application_id, posting_id, gen_random_uuid() AS outbox_id, gen_random_uuid() AS message_id
    FROM pending
), states AS (
    INSERT INTO messaging."OutboxState" ("OutboxId", "LockId", "Created")
    SELECT outbox_id, gen_random_uuid(), now() FROM messages
    RETURNING "OutboxId"
)
INSERT INTO messaging."OutboxMessage" (
    "OutboxId", "MessageId", "SentTime", "ContentType", "MessageType", "Body", "DestinationAddress"
)
SELECT messages.outbox_id, messages.message_id, now(), 'application/json',
       'urn:message:DialDen.RLS.Messaging.Contracts:CompareApplication',
       jsonb_build_object('postingId', messages.posting_id, 'applicationId', messages.application_id)::text,
       'queue:rls-application-comparison'
FROM messages JOIN states ON states."OutboxId" = messages.outbox_id;