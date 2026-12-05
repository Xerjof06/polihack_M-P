CREATE TABLE IF NOT EXISTS neighborhoods (
    id TEXT PRIMARY KEY,
    name TEXT NOT NULL,
    city TEXT NOT NULL,
    avg_rent_per_sqm NUMERIC(10, 2) NOT NULL,
    avg_buy_per_sqm NUMERIC(10, 2) NOT NULL,
    development_potential_score INTEGER NOT NULL CHECK (development_potential_score BETWEEN 1 AND 10),
    quietness_score INTEGER NOT NULL CHECK (quietness_score BETWEEN 1 AND 10),
    transit_score INTEGER NOT NULL CHECK (transit_score BETWEEN 1 AND 10),
    upcoming_projects JSONB NOT NULL DEFAULT '[]'::jsonb
);

CREATE TABLE IF NOT EXISTS properties (
    id TEXT PRIMARY KEY,
    title TEXT NOT NULL,
    mode TEXT NOT NULL CHECK (mode IN ('rent', 'buy')),
    price NUMERIC(12, 2) NOT NULL,
    sqm INTEGER NOT NULL CHECK (sqm > 0),
    rooms INTEGER NOT NULL CHECK (rooms > 0),
    floor INTEGER NOT NULL,
    total_floors INTEGER NOT NULL CHECK (total_floors >= 1),
    has_elevator BOOLEAN NOT NULL,
    build_year INTEGER NOT NULL,
    neighborhood_id TEXT NOT NULL REFERENCES neighborhoods(id) ON DELETE RESTRICT,
    address TEXT NOT NULL,
    lat DOUBLE PRECISION NOT NULL,
    lng DOUBLE PRECISION NOT NULL,
    heating_type TEXT NOT NULL CHECK (heating_type IN ('central_own', 'district', 'electric')),
    insulated BOOLEAN NOT NULL,
    pet_friendly BOOLEAN NOT NULL,
    work_from_home_ready BOOLEAN NOT NULL,
    natural_light_score INTEGER NOT NULL CHECK (natural_light_score BETWEEN 1 AND 10),
    cozy_score INTEGER NOT NULL CHECK (cozy_score BETWEEN 1 AND 10),
    vibe_tags JSONB NOT NULL DEFAULT '[]'::jsonb,
    images JSONB NOT NULL DEFAULT '[]'::jsonb,
    description TEXT NOT NULL,
    red_flags JSONB NOT NULL DEFAULT '[]'::jsonb,
    owner_contact TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS viewing_requests (
    id UUID PRIMARY KEY,
    property_id TEXT NOT NULL REFERENCES properties(id) ON DELETE CASCADE,
    user_id TEXT NOT NULL,
    proposed_date_time TIMESTAMPTZ NOT NULL,
    proposed_price NUMERIC(12, 2),
    message_to_owner TEXT NOT NULL,
    status TEXT NOT NULL CHECK (status IN ('pending_approval', 'confirmed', 'cancelled')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_properties_mode_neighborhood ON properties (mode, neighborhood_id);
CREATE INDEX IF NOT EXISTS ix_viewing_requests_property_id ON viewing_requests (property_id);
