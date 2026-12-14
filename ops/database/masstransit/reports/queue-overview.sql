-- Run against the RLS database. Counts are a snapshot, not a message history.
SELECT
    queue_name,    -- Name shared by the normal, error, and dead-letter queues.
    ready,         -- Normal-queue deliveries whose enqueue time has passed.
    scheduled,     -- Unlocked normal-queue deliveries with a future enqueue time.
    locked,        -- Normal-queue deliveries with an unexpired transport lock.
    errored,       -- Deliveries currently in the error queue.
    dead_lettered  -- Deliveries currently in the dead-letter queue.
FROM transport.queues
ORDER BY errored DESC, dead_lettered DESC, ready DESC, queue_name;
