ALTER TABLE reports ADD COLUMN sender_hash TEXT NOT NULL DEFAULT '';

UPDATE reports SET sender_hash = id WHERE sender_hash = '';

CREATE UNIQUE INDEX IF NOT EXISTS idx_reports_avatar_sender ON reports (avatar_id, sender_hash);

ALTER TABLE presets ADD COLUMN revision INTEGER NOT NULL DEFAULT 0;

ALTER TABLE presets ADD COLUMN published INTEGER NOT NULL DEFAULT 0;

CREATE INDEX IF NOT EXISTS idx_rate_limits_window_id ON rate_limits (window_id);

CREATE INDEX IF NOT EXISTS idx_presets_published_updated ON presets (published, updated_at);
