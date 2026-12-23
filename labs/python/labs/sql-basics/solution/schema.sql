CREATE TABLE station (id INTEGER PRIMARY KEY, name TEXT NOT NULL, city TEXT NOT NULL);
CREATE TABLE bike (id INTEGER PRIMARY KEY, model TEXT NOT NULL, station_id INTEGER REFERENCES station(id));  -- NULL while it is in use
CREATE TABLE customer (id INTEGER PRIMARY KEY, name TEXT NOT NULL, city TEXT);  -- the city may be unknown
CREATE TABLE ride (
  id INTEGER PRIMARY KEY,
  customer_id INTEGER NOT NULL REFERENCES customer(id),
  bike_id INTEGER NOT NULL REFERENCES bike(id),
  start_station_id INTEGER NOT NULL REFERENCES station(id),
  started TEXT NOT NULL,      -- 2026-03-01 08:15
  minutes INTEGER NOT NULL,
  cents INTEGER NOT NULL
);
