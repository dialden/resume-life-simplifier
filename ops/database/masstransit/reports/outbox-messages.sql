-- Run against the RLS database. These are currently retained outbox messages.
SELECT
    "SequenceNumber",    -- Outbox ordering identifier.
    "MessageId",         -- MassTransit message identifier.
    "MessageType",       -- Message type information recorded in the outbox.
    "SentTime",          -- Time the message was sent into the outbox.
    "EnqueueTime",       -- Scheduled enqueue time, if one was specified.
    "DestinationAddress" -- Address to which the message will be sent, if specified.
FROM messaging."OutboxMessage"
ORDER BY "SequenceNumber" DESC
LIMIT 200;
