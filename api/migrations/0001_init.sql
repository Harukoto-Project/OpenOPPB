CREATE TABLE IF NOT EXISTS reports (
  id TEXT PRIMARY KEY,
  avatar_id TEXT NOT NULL,
  avatar_name TEXT NOT NULL,
  identity_hash TEXT NOT NULL,
  payload TEXT NOT NULL,
  created_at INTEGER NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_reports_avatar_id ON reports (avatar_id);

CREATE TABLE IF NOT EXISTS presets (
  avatar_id TEXT PRIMARY KEY,
  avatar_name TEXT NOT NULL,
  payload TEXT NOT NULL,
  report_count INTEGER NOT NULL,
  updated_at INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS rate_limits (
  ip_hash TEXT NOT NULL,
  window_id INTEGER NOT NULL,
  count INTEGER NOT NULL,
  PRIMARY KEY (ip_hash, window_id)
);
