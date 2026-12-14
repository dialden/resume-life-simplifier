-- Run against the RLS database. Error details may be in transport_headers.
-- Add m.body to inspect the payload, which may contain sensitive data.
SELECT
    -- The logical queue name; a message may have a delivery in multiple queues.
    q.name AS queue,
    -- Normal delivery, error queue, or dead-letter queue.
    CASE q.type
        WHEN 1 THEN 'normal'
        WHEN 2 THEN 'error'
        WHEN 3 THEN 'dead-letter'
    END AS queue_type,
    -- Normal-queue timing/lock status; NULL for error and dead-letter queues.
    -- "ready" means the enqueue time has passed, not necessarily that delivery is possible.
    CASE
        WHEN q.type <> 1 THEN NULL
        WHEN d.lock_id IS NOT NULL AND d.enqueue_time > now() THEN 'locked'
        WHEN d.enqueue_time > now() THEN 'scheduled'
        ELSE 'ready'
    END AS delivery_status,
    -- MassTransit message identifier, shared across deliveries of the message.
    m.message_id,
    -- Message type recorded by the transport.
    m.message_type,
    -- Time the transport recorded the message as sent.
    m.sent_time,
    -- Next available time; while locked, this is the lock's expiry time.
    d.enqueue_time,
    -- Most recent time this delivery was fetched by a consumer, if any.
    d.last_delivered,
    -- Number of transport delivery attempts, not necessarily in-memory retries.
    d.delivery_count,
    -- Maximum transport delivery attempts allowed for this delivery.
    d.max_delivery_count,
    -- Delivery-specific metadata; error details may appear here.
    d.transport_headers
FROM transport.message_delivery d
JOIN transport.queue q ON q.id = d.queue_id
JOIN transport.message m ON m.transport_message_id = d.transport_message_id
ORDER BY m.sent_time DESC
LIMIT 200;
